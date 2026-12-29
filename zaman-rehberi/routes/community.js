// Topluluk: gönderi akışı, yorum, beğeni, anket, bildirim, sıralama, üyeler.
import { GET, POST, saveImage, dropImage } from '../lib/http.js';
import { all, get, run, set, val, tx } from '../lib/db.js';
import { h, raw, HttpError, num, ago, fmt, clip, fold, mins, MIN, HOUR, DAY } from '../lib/core.js';
import { mdLite, mdText, mentions, ytInText } from '../lib/md.js';
import { limit } from '../lib/auth.js';
import { oyunOf, oyunText } from '../lib/oyun.js';
import * as ui from '../lib/ui.js';

const { layout, icon } = ui;
const gate = (ctx) => { if (set('community') === 'uye') ctx.need(); };

export function notify(userId, actorId, text, url) {
  if (!userId || userId === actorId) return;
  // Aynı bildirim okunmadan tekrarlanmaz (ör. beğen/geri al/beğen).
  if (get('SELECT 1 FROM notifs WHERE user_id=? AND actor_id IS ? AND text=? AND url=? AND seen=0', userId, actorId, text, url)) return;
  run('INSERT INTO notifs(user_id,actor_id,text,url,created) VALUES(?,?,?,?,?)', userId, actorId, text, url, Date.now());
}

/** Beğeni/yorum/kaydetme hedefini bulur; görünür değilse 404 verir. */
export function target(ctx, kind, id) {
  const live = "status='yayinda' AND published_at<=?";
  let t;
  if (kind === 'video') t = get(`SELECT id,title,slug,homework FROM videos WHERE id=? AND ${live}`, id, Date.now());
  else if (kind === 'yazi') t = get(`SELECT id,title,slug,author_id owner FROM articles WHERE id=? AND ${live}`, id, Date.now());
  else if (kind === 'gonderi') t = get('SELECT id,title,user_id owner,locked FROM posts WHERE id=? AND (hidden=0 OR ?)', id, ctx.user?.staff ? 1 : 0);
  else if (kind === 'yorum') {
    const c = get('SELECT * FROM comments WHERE id=? AND (hidden=0 OR ?)', id, ctx.user?.staff ? 1 : 0);
    if (c) { const p = target(ctx, c.kind, c.ref_id); return { ...c, owner: c.user_id, title: clip(mdText(c.body), 60), url: `${p.url}#yorum-${c.id}` }; }
  }
  if (!t) throw new HttpError(404, 'Bu içerik artık yok.');
  return { ...t, url: kind === 'gonderi' ? `/topluluk/${t.id}` : `/${kind}/${t.slug}` };
}

function wipe(kind, id) {
  for (const t of ['likes', 'saves']) run(`DELETE FROM ${t} WHERE kind=? AND ref_id=?`, kind, id);
  run('DELETE FROM points WHERE key LIKE ?', `like:${kind}:${id}:%`);
  run('UPDATE reports SET done=1 WHERE kind=? AND ref_id=?', kind, id);
}
export function deleteComment(c) {
  for (const k of all('SELECT * FROM comments WHERE parent_id=?', c.id)) deleteComment(k);
  wipe('yorum', c.id);
  run('DELETE FROM comments WHERE id=?', c.id);
  if (c.kind === 'video' && !get("SELECT 1 FROM comments WHERE kind='video' AND ref_id=? AND user_id=? AND parent_id IS NULL", c.ref_id, c.user_id)) run('DELETE FROM points WHERE key=?', `odev:${c.ref_id}:${c.user_id}`);
}
export function deleteThread(kind, id) {
  for (const c of all('SELECT * FROM comments WHERE kind=? AND ref_id=? AND parent_id IS NULL', kind, id)) deleteComment(c);
  wipe(kind, id);
  if (kind === 'gonderi') { dropImage(val('SELECT image FROM posts WHERE id=?', id)); run('DELETE FROM posts WHERE id=?', id); }
}

const cats = () => all('SELECT * FROM cats ORDER BY pos');
const sideBox = (ctx) => {
  const now = Date.now();
  const top = all(`SELECT u.id,u.name,u.username,u.avatar,SUM(p.amount) s FROM points p JOIN users u ON u.id=p.user_id WHERE p.created>? AND u.status='aktif' GROUP BY u.id HAVING s>0 ORDER BY s DESC LIMIT 5`, now - 7 * DAY);
  const n = val("SELECT COUNT(*) FROM users WHERE status='aktif'"), on = val("SELECT COUNT(*) FROM users WHERE status='aktif' AND last_seen>?", now - 5 * MIN);
  return h`<aside class="side"><div class="box box-v"><h3>${set('site_name')} topluluğu</h3><p>Videodaki ödevi dene, sonucunu yaz, başkalarınınkini oku.</p><dl class="nums"><div><dt>Üye</dt><dd>${num(n)}</dd></div><div><dt>Çevrimiçi</dt><dd>${num(on)}</dd></div></dl>${ctx.user ? h`<a class="btn btn-y" href="/topluluk/yeni">Yeni gönderi</a>` : h`<a class="btn btn-y" href="/kayit">Topluluğa katıl</a>`}<p><a href="/sayfa/kurallar">Topluluk kuralları</a></p></div>
<div class="box"><h3>Son 7 günün öncüleri</h3>${top.length ? h`<ol class="lead5">${top.map((u) => h`<li>${ui.avatar(u, 'av-s')}<a href="/uye/${u.username}">${u.name}</a><b>+${num(u.s)}</b></li>`)}</ol>` : h`<p class="quiet">Bu hafta henüz puan alan yok. Ödevini yaz, ilk sıraya geç.</p>`}<p><a class="more" href="/siralama">Sıralama ${icon('arrow')}</a></p></div>${ui.quote('topluluk', 'box')}</aside>`;
};

GET('/topluluk', (ctx) => {
  gate(ctx);
  const per = 20, c = get('SELECT * FROM cats WHERE slug=?', ctx.q.get('kategori') || ''), sort = ['yeni', 'populer'].includes(ctx.q.get('sirala')) ? ctx.q.get('sirala') : 'aktif';
  const w = `p.hidden=0${c ? ' AND p.cat_id=?' : ''}`, a = c ? [c.id] : [];
  const order = { aktif: 'p.pinned DESC, p.active DESC', yeni: 'p.created DESC', populer: '(likes*2+replies) DESC, p.created DESC' }[sort];
  const total = val(`SELECT COUNT(*) FROM posts p WHERE ${w}`, ...a);
  const list = all(`${ui.POST_SQL} WHERE ${w} ORDER BY ${order} LIMIT ${per} OFFSET ?`, ...a, (ctx.pageNo() - 1) * per);
  const url = (o) => { const q = new URLSearchParams(); const k = 'kategori' in o ? o.kategori : c?.slug, s = o.sirala || sort; if (k) q.set('kategori', k); if (s !== 'aktif') q.set('sirala', s); const t = q.toString(); return '/topluluk' + (t ? '?' + t : ''); };
  ctx.html(layout(ctx, { title: 'Topluluk', desc: 'Haftanın ödevi, deneyimler, sorular: zamanının nereye gittiğini birlikte bulanların yeri.' }, h`<div class="wrap page two"><div><h1>Topluluk</h1>
${ctx.user ? h`<a class="ask" href="/topluluk/yeni${c && !c.staff_only ? `?kategori=${c.slug}` : ''}">${ui.avatar(ctx.user)}<span>Bugün zamanın nereye gitti?</span>${icon('image')}${icon('poll')}</a>` : ''}
<nav class="chips" aria-label="Kategoriler"><a href="${url({ kategori: '' })}"${c ? '' : raw(' aria-current="true"')}>Hepsi</a>${cats().map((x) => h`<a href="${url({ kategori: x.slug })}"${c?.id === x.id ? raw(' aria-current="true"') : ''}>${x.name}</a>`)}</nav>
<nav class="sort" aria-label="Sıralama">${[['aktif', 'Son hareket'], ['yeni', 'En yeni'], ['populer', 'En sevilen']].map(([k, t]) => h`<a href="${url({ sirala: k })}"${k === sort ? raw(' aria-current="true"') : ''}>${t}</a>`)}</nav>
${list.length ? h`<div class="feed">${list.map(ui.postRow)}</div>${ui.pager(ctx, total, per)}` : ui.empty('Burada henüz gönderi yok', 'Bir soru sor ya da bu hafta denediğin bir şeyi anlat.', h`<a class="btn btn-y" href="${ctx.user ? '/topluluk/yeni' : '/kayit'}">${ctx.user ? 'İlk gönderiyi yaz' : 'Topluluğa katıl'}</a>`)}</div>${sideBox(ctx)}</div>`));
});

const editor = (ctx, p, error) => {
  const list = cats().filter((c) => !c.staff_only || ctx.user.staff);
  return layout(ctx, { title: p.id ? 'Gönderiyi düzenle' : 'Yeni gönderi', active: '/topluluk', noindex: true }, h`<div class="wrap page narrow"><h1>${p.id ? 'Gönderiyi düzenle' : 'Yeni gönderi'}</h1>${ui.errorBox(error)}
<form class="form" method="post" action="${p.id ? `/topluluk/${p.id}/duzenle` : '/topluluk/yeni'}" enctype="multipart/form-data">${ui.field('Başlık', 'title', p.title, { required: true, max: 140, ph: 'Tek cümlede ne anlatıyorsun?' })}${ui.field('Kategori', 'cat', p.cat_id, { options: list.map((c) => [c.id, c.name]) })}
${ui.field('Metin', 'body', p.body, { rows: 10, max: 10000, md: true, ph: 'Ne denedin, ne oldu, nerede takıldın?', hint: 'Bir YouTube bağlantısı yapıştırırsan video olarak görünür. @kullaniciadi yazarak birini çağırabilirsin.' })}
${ui.field('Görsel', 'image', '', { type: 'file', accept: 'image/jpeg,image/png,image/webp,image/gif', hint: 'İsteğe bağlı. En fazla 8 MB.' })}${p.image ? h`<label class="ck"><input type="checkbox" name="drop" value="1"> Mevcut görseli kaldır</label>` : ''}
${p.id ? '' : h`<details class="poll-new"><summary>${icon('poll')} Anket ekle</summary>${[1, 2, 3, 4].map((i) => ui.field(`Seçenek ${i}`, `opt${i}`, p[`opt${i}`] || '', { max: 80 }))}</details>`}<p class="cta"><button class="btn btn-y">${p.id ? 'Değişiklikleri kaydet' : 'Paylaş'}</button><a class="lnk" href="${p.id ? `/topluluk/${p.id}` : '/topluluk'}">Vazgeç</a></p></form></div>`);
};
const readPost = (ctx) => {
  const c = get('SELECT * FROM cats WHERE id=?', ctx.n('cat'));
  const p = { title: ctx.s('title', 140), body: ctx.s('body', 10000), cat_id: c && (!c.staff_only || ctx.user.staff) ? c.id : null };
  p.yt = ytInText(p.body);
  p.error = p.title.length < 3 ? 'Başlık en az 3 karakter olmalı.' : '';
  return p;
};
GET('/topluluk/yeni', (ctx) => { ctx.need(); ctx.html(editor(ctx, { title: (ctx.q.get('baslik') || '').slice(0, 140), cat_id: val('SELECT id FROM cats WHERE slug=?', ctx.q.get('kategori') || 'deneyim') })); });
POST('/topluluk/yeni', async (ctx) => {
  const u = ctx.need(), p = readPost(ctx);
  const opts = [1, 2, 3, 4].map((i) => ctx.s(`opt${i}`, 80)).filter(Boolean);
  if (!p.error && opts.length === 1) p.error = 'Anket için en az iki seçenek yaz.';
  if (p.error) return ctx.html(editor(ctx, { ...p, ...Object.fromEntries(opts.map((o, i) => [`opt${i + 1}`, o])) }, p.error), 422);
  if (!u.staff) limit(`post:${u.id}`, 8, HOUR);
  const image = await saveImage(ctx.body.get('image')), now = Date.now();
  const id = tx(() => {
    const id = Number(run('INSERT INTO posts(user_id,cat_id,title,body,image,yt,created,active) VALUES(?,?,?,?,?,?,?,?)', u.id, p.cat_id, p.title, p.body, image, p.yt, now, now).lastInsertRowid);
    opts.forEach((o) => run('INSERT INTO poll_opts(post_id,text) VALUES(?,?)', id, o));
    for (const m of mentions(p.body)) notify(val("SELECT id FROM users WHERE username=? AND status='aktif'", m), u.id, 'bir gönderide senden söz etti', `/topluluk/${id}`);
    return id;
  });
  ctx.saved(); ctx.go(`/topluluk/${id}`, 'Gönderin yayında.');
});

const own = (ctx) => {
  const u = ctx.need(), p = get('SELECT * FROM posts WHERE id=?', ctx.id());
  if (!p) throw new HttpError(404, 'Gönderi bulunamadı.');
  if (p.user_id !== u.id && !u.staff) throw new HttpError(403, 'Yalnızca kendi gönderini değiştirebilirsin.');
  return p;
};
GET('/topluluk/:id/duzenle', (ctx) => { const p = own(ctx); if (p.user_id !== ctx.user.id) throw new HttpError(403, 'Başkasının sözünü düzenleyemezsin; gizleyebilir ya da silebilirsin.'); ctx.html(editor(ctx, p)); });
POST('/topluluk/:id/duzenle', async (ctx) => {
  const old = own(ctx);
  if (old.user_id !== ctx.user.id) throw new HttpError(403, 'Başkasının sözünü düzenleyemezsin.');
  const p = readPost(ctx);
  if (p.error) return ctx.html(editor(ctx, { ...old, ...p }, p.error), 422);
  const img = await saveImage(ctx.body.get('image'));
  const image = img || (ctx.s('drop') ? '' : old.image);
  if (image !== old.image) dropImage(old.image);
  run('UPDATE posts SET title=?,body=?,cat_id=?,yt=?,image=?,edited=? WHERE id=?', p.title, p.body, p.cat_id, p.yt, image, Date.now(), old.id);
  ctx.saved(); ctx.go(`/topluluk/${old.id}`, 'Değişiklikler kaydedildi.');
});
POST('/topluluk/:id/sil', (ctx) => { const p = own(ctx); tx(() => deleteThread('gonderi', p.id)); ctx.go('/topluluk', 'Gönderi silindi.'); });
POST('/topluluk/:id/yonet', (ctx) => {
  ctx.staff();
  const col = { sabit: 'pinned', kilit: 'locked', gizli: 'hidden' }[ctx.s('ne')];
  if (!col) throw new HttpError(400, 'Bilinmeyen işlem.');
  run(`UPDATE posts SET ${col}=1-${col} WHERE id=?`, ctx.id());
  ctx.go(`/topluluk/${ctx.id()}`, 'Güncellendi.');
});

GET('/topluluk/:id', (ctx) => {
  gate(ctx);
  const me = ctx.user, p = get(`${ui.POST_SQL} WHERE p.id=?`, ctx.id());
  if (!p || (p.hidden && !me?.staff && p.user_id !== me?.id)) throw new HttpError(404, 'Bu gönderi silinmiş ya da gizlenmiş.');
  const mine = me && !!get("SELECT 1 FROM likes WHERE kind='gonderi' AND ref_id=? AND user_id=?", p.id, me.id);
  let poll = '';
  if (p.poll) {
    const o = all('SELECT o.*,(SELECT COUNT(*) FROM poll_votes WHERE opt_id=o.id) n FROM poll_opts o WHERE post_id=? ORDER BY id', p.id);
    const sum = o.reduce((s, x) => s + x.n, 0), voted = me ? val('SELECT opt_id FROM poll_votes WHERE post_id=? AND user_id=?', p.id, me.id) : 0;
    poll = h`<form class="poll" method="post" action="/topluluk/${p.id}/oy">${o.map((x) => { const pc = sum ? Math.round((x.n / sum) * 100) : 0; return voted || p.locked ? h`<div class="opt${x.id === voted ? ' opt-m' : ''}"><i style="width:${pc}%"></i><span>${x.text}</span><b>%${pc}</b></div>` : h`<button class="opt" name="opt" value="${x.id}"><span>${x.text}</span></button>`; })}<p class="meta">${num(sum)} oy${voted || p.locked ? '' : ' · Sonuçları görmek için oy ver'}</p></form>`;
  }
  const mod = (ne, on, a, b) => h`<form method="post" action="/topluluk/${p.id}/yonet"><input type="hidden" name="ne" value="${ne}"><button class="act">${on ? b : a}</button></form>`;
  ctx.html(layout(ctx, { title: p.title, desc: mdText(p.body), active: '/topluluk', image: p.yt ? ui.thumb(p.yt, true) : p.image, type: 'article' }, h`<div class="wrap page two"><div><p class="crumb"><a href="/topluluk">Topluluk</a>${p.cat ? h` / <a href="/topluluk?kategori=${p.cat_slug}">${p.cat}</a>` : ''}</p>
<article class="full"><header>${ui.avatar({ ...p, id: p.user_id })}<p class="meta">${ui.byline(p, p.created, p.edited)}</p></header>${p.hidden ? h`<p class="err">Bu gönderi gizli. Yalnızca yazarı ve yöneticiler görüyor.</p>` : ''}<h1>${p.title}</h1><div class="md prose">${mdLite(p.body)}</div>${p.image ? h`<a href="${p.image}"><img class="shot" src="${p.image}" alt="Gönderiye eklenen görsel"></a>` : ''}${p.yt ? ui.player(p.yt, p.title) : ''}${poll}
<div class="acts-row">${ui.likeBtn(ctx, 'gonderi', p.id, p.likes, mine)}${ui.saveBtn(ctx, 'gonderi', p.id)}${ui.shareBtn(p.title)}${me?.id === p.user_id ? h`<a class="act" href="/topluluk/${p.id}/duzenle">Düzenle</a>` : ''}${me && (me.id === p.user_id || me.staff) ? h`<form method="post" action="/topluluk/${p.id}/sil" data-confirm="Gönderi ve altındaki yorumlar kalıcı olarak silinsin mi?"><button class="act">Sil</button></form>` : ''}${me && me.id !== p.user_id ? ui.reportBox(ctx, 'gonderi', p.id) : ''}</div>
${me?.staff ? h`<div class="acts-row modbar">${mod('sabit', p.pinned, 'Sabitle', 'Sabitlemeyi kaldır')}${mod('kilit', p.locked, 'Yanıtlara kapat', 'Yanıtlara aç')}${mod('gizli', p.hidden, 'Gizle', 'Yeniden göster')}</div>` : ''}</article>
${ui.comments(ctx, 'gonderi', p.id, { locked: p.locked, title: 'Yanıtlar', cta: 'Yanıtla', ph: 'Deneyimini ya da önerini yaz…', gate: 'Yanıt yazmak için üye ol.', empty: 'Henüz yanıt yok. İlk yanıtı sen yaz.' })}</div>${sideBox(ctx)}</div>`));
});
POST('/topluluk/:id/oy', (ctx) => {
  const u = ctx.need(), t = target(ctx, 'gonderi', ctx.id()), o = ctx.n('opt');
  if (t.locked) throw new HttpError(403, 'Bu anket kapandı.');
  if (!get('SELECT 1 FROM poll_opts WHERE id=? AND post_id=?', o, t.id)) throw new HttpError(400, 'Bu seçenek ankette yok.');
  run('INSERT OR IGNORE INTO poll_votes VALUES(?,?,?)', t.id, u.id, o);
  ctx.go(t.url);
});

// ---- referanslar: üye kendi cümlesini yazar, yönetici onaylar ----
const refForm = (ctx, r, error) => layout(ctx, { title: 'Deneyimini yaz', noindex: true }, h`<div class="wrap page narrow"><h1>Zaman Rehberi sende neyi değiştirdi?</h1><p class="lead">Tek bir somut değişiklik yeter: neyi farklı yapıyorsun, sonucunda ne oldu?</p>${ui.errorBox(error)}${r.status ? h`<p class="meta">${r.status === 'yayinda' ? 'Cümlen yayında. Değiştirirsen yeniden onaya gider.' : 'Cümlen onay bekliyor.'}</p>` : ''}
<form class="form" method="post" action="/referans">${ui.field('Cümlelerin', 'body', r.body, { rows: 5, max: 400, required: true, ph: 'Eskiden… Şimdi…', hint: 'En fazla 400 karakter.' })}${ui.field('Kendini nasıl tanıtalım?', 'detail', r.detail, { max: 60, ph: 'Öğretmen, Ankara', hint: 'İsteğe bağlı.' })}<label class="ck"><input type="checkbox" name="izin" value="1" required> Bu cümlelerin adımla birlikte ana sayfada yayınlanmasına izin veriyorum.</label><p class="cta"><button class="btn btn-y">Onaya gönder</button></p></form>${r.status ? h`<form class="danger" method="post" action="/referans/sil" data-confirm="Cümlen siteden kaldırılsın mı?"><button class="act">Cümlemi kaldır</button></form>` : ''}</div>`);
GET('/referans', (ctx) => { const u = ctx.need(); ctx.html(refForm(ctx, get('SELECT * FROM refs WHERE user_id=?', u.id) || {})); });
POST('/referans', (ctx) => {
  const u = ctx.need(), r = { body: ctx.s('body', 400), detail: ctx.s('detail', 60) };
  if (r.body.length < 15 || !ctx.s('izin')) return ctx.html(refForm(ctx, r, r.body.length < 15 ? 'Biraz daha ayrıntı yaz; en az 15 karakter.' : 'Yayınlayabilmemiz için izin kutusunu işaretle.'), 422);
  limit(`ref:${u.id}`, 10, DAY);
  run("INSERT INTO refs(user_id,name,detail,body,created) VALUES(?,?,?,?,?) ON CONFLICT(user_id) DO UPDATE SET name=excluded.name,detail=excluded.detail,body=excluded.body,status='bekliyor',created=excluded.created", u.id, u.name, r.detail, r.body, Date.now());
  for (const a of all("SELECT id FROM users WHERE role IN('admin','mod')")) notify(a.id, u.id, 'bir referans cümlesi gönderdi', '/panel/referanslar');
  ctx.go('/referans', 'Teşekkürler. Onaylanınca ana sayfada görünecek.');
});
POST('/referans/sil', (ctx) => { run('DELETE FROM refs WHERE user_id=?', ctx.need().id); ctx.go('/referans', 'Cümlen kaldırıldı.'); });

// ---- yorum, beğeni, kaydetme, bildirme ----
POST('/yorum', (ctx) => {
  const u = ctx.need(), kind = ctx.s('kind'), id = ctx.n('id'), body = ctx.s('body', 5000);
  if (!['video', 'yazi', 'gonderi'].includes(kind)) throw new HttpError(400, 'Geçersiz istek.');
  const t = target(ctx, kind, id);
  if (t.locked) throw new HttpError(403, 'Bu gönderi yeni yanıtlara kapatıldı.');
  if (!body) throw new HttpError(422, 'Boş yorum gönderilemez.');
  let parent = ctx.n('parent') ? get('SELECT * FROM comments WHERE id=? AND kind=? AND ref_id=?', ctx.n('parent'), kind, id) : null;
  if (parent?.parent_id) parent = get('SELECT * FROM comments WHERE id=?', parent.parent_id);
  if (!u.staff) limit(`yorum:${u.id}`, 20, 10 * MIN);
  const now = Date.now();
  const cid = tx(() => {
    const cid = Number(run('INSERT INTO comments(kind,ref_id,parent_id,user_id,body,created) VALUES(?,?,?,?,?,?)', kind, id, parent?.id ?? null, u.id, body, now).lastInsertRowid);
    const url = `${t.url}#yorum-${cid}`, told = new Set();
    if (kind === 'gonderi') run('UPDATE posts SET active=? WHERE id=?', now, id);
    if (kind === 'video' && t.homework && !parent) run('INSERT OR IGNORE INTO points VALUES(?,?,?,?)', `odev:${id}:${u.id}`, u.id, 3, now);
    if (parent) { notify(parent.user_id, u.id, 'yorumuna yanıt verdi', url); told.add(parent.user_id); }
    if (t.owner && !told.has(t.owner)) { notify(t.owner, u.id, `“${clip(t.title, 50)}” başlığına yazdı`, url); told.add(t.owner); }
    for (const m of mentions(body)) { const x = val("SELECT id FROM users WHERE username=? AND status='aktif'", m); if (x && !told.has(x)) { notify(x, u.id, 'bir yorumda senden söz etti', url); told.add(x); } }
    return cid;
  });
  ctx.saved(); ctx.go(`${t.url}#yorum-${cid}`, 'Yorumun eklendi.');
});
const ownComment = (ctx) => {
  const u = ctx.need(), c = get('SELECT * FROM comments WHERE id=?', ctx.id());
  if (!c) throw new HttpError(404, 'Yorum bulunamadı.');
  if (c.user_id !== u.id && !u.staff) throw new HttpError(403, 'Yalnızca kendi yorumunu değiştirebilirsin.');
  return c;
};
const urlOf = (c) => (c.kind === 'gonderi' ? `/topluluk/${c.ref_id}` : `/${c.kind}/${val(`SELECT slug FROM ${c.kind === 'video' ? 'videos' : 'articles'} WHERE id=?`, c.ref_id)}`);
POST('/yorum/:id/duzenle', (ctx) => {
  const c = ownComment(ctx), body = ctx.s('body', 5000);
  if (c.user_id !== ctx.user.id) throw new HttpError(403, 'Başkasının sözünü düzenleyemezsin.');
  if (!body) throw new HttpError(422, 'Boş yorum kaydedilemez.');
  run('UPDATE comments SET body=?,edited=? WHERE id=?', body, Date.now(), c.id);
  ctx.saved(); ctx.go(`${urlOf(c)}#yorum-${c.id}`, 'Yorum güncellendi.');
});
POST('/yorum/:id/sil', (ctx) => { const c = ownComment(ctx), url = urlOf(c); tx(() => deleteComment(c)); ctx.go(`${url}#yorumlar`, 'Yorum silindi.'); });
POST('/yorum/:id/gizle', (ctx) => { ctx.staff(); const c = ownComment(ctx); run('UPDATE comments SET hidden=1-hidden WHERE id=?', c.id); ctx.go(`${urlOf(c)}#yorum-${c.id}`, 'Güncellendi.'); });

POST('/begen', (ctx) => {
  const u = ctx.need(), kind = ctx.s('kind'), id = ctx.n('id'), t = target(ctx, kind, id), key = `like:${kind}:${id}:${u.id}`;
  limit(`begen:${u.id}`, 120, 10 * MIN);
  const on = tx(() => {
    if (run('DELETE FROM likes WHERE kind=? AND ref_id=? AND user_id=?', kind, id, u.id).changes) { run('DELETE FROM points WHERE key=?', key); return false; }
    run('INSERT INTO likes VALUES(?,?,?,?)', kind, id, u.id, Date.now());
    if (t.owner && t.owner !== u.id) {
      run('INSERT OR IGNORE INTO points VALUES(?,?,?,?)', key, t.owner, 1, Date.now());
      notify(t.owner, u.id, `“${clip(t.title, 50)}” paylaşımını beğendi`, t.url);
    }
    return true;
  });
  const n = val('SELECT COUNT(*) FROM likes WHERE kind=? AND ref_id=?', kind, id);
  return ctx.json ? ctx.ok({ on, n }) : ctx.go(ctx.back(t.url));
});
POST('/kaydet', (ctx) => {
  const u = ctx.need(), kind = ctx.s('kind'), id = ctx.n('id');
  if (kind === 'yorum') throw new HttpError(400, 'Geçersiz istek.');
  const t = target(ctx, kind, id);
  const on = !run('DELETE FROM saves WHERE kind=? AND ref_id=? AND user_id=?', kind, id, u.id).changes;
  if (on) run('INSERT INTO saves VALUES(?,?,?,?)', kind, id, u.id, Date.now());
  return ctx.json ? ctx.ok({ on }) : ctx.go(ctx.back(t.url));
});
POST('/izledim', (ctx) => {
  const u = ctx.need(), t = target(ctx, 'video', ctx.n('id'));
  const on = !run('DELETE FROM watched WHERE user_id=? AND video_id=?', u.id, t.id).changes;
  if (on) run('INSERT INTO watched VALUES(?,?,?)', u.id, t.id, Date.now());
  return ctx.json ? ctx.ok({ on }) : ctx.go(t.url);
});
POST('/bildir', (ctx) => {
  const u = ctx.need(), kind = ctx.s('kind'), id = ctx.n('id');
  if (!['gonderi', 'yorum'].includes(kind)) throw new HttpError(400, 'Geçersiz istek.');
  const t = target(ctx, kind, id);
  limit(`bildir:${u.id}`, 10, HOUR);
  if (!get('SELECT 1 FROM reports WHERE user_id=? AND kind=? AND ref_id=? AND done=0', u.id, kind, id)) {
    run('INSERT INTO reports(user_id,kind,ref_id,reason,created) VALUES(?,?,?,?,?)', u.id, kind, id, ctx.s('reason', 100), Date.now());
    for (const a of all("SELECT id FROM users WHERE role<>'uye' AND status='aktif'")) notify(a.id, null, 'Yeni bir şikâyet var', '/panel/bildirimler');
  }
  ctx.go(t.url, 'Teşekkürler. Yöneticiler inceleyecek.');
});

// ---- bildirimler, kaydedilenler ----
GET('/bildirimler', (ctx) => {
  const u = ctx.need();
  const list = all('SELECT n.*,a.name,a.avatar,a.id aid FROM notifs n LEFT JOIN users a ON a.id=n.actor_id WHERE n.user_id=? ORDER BY n.created DESC LIMIT 100', u.id);
  const html = layout(ctx, { title: 'Bildirimler', noindex: true }, h`<div class="wrap page narrow"><h1>Bildirimler</h1>${list.length ? h`<ul class="notifs">${list.map((n) => h`<li${n.seen ? '' : raw(' class="new"')}><a href="${n.url}">${n.aid ? ui.avatar({ ...n, id: n.aid }, 'av-s') : h`<span class="av av-s">${icon('bell')}</span>`}<span>${n.aid ? h`<b>${n.name}</b> ` : ''}${n.text}<small>${ago(n.created)}</small></span></a></li>`)}</ul>` : ui.empty('Bildirim yok', 'Yanıtlar, beğeniler ve yeni yayınlar burada görünecek.')}</div>`);
  run('UPDATE notifs SET seen=1 WHERE user_id=? AND seen=0', u.id);
  ctx.html(html);
});
GET('/kaydettiklerim', (ctx) => {
  const u = ctx.need(), now = Date.now();
  const v = all("SELECT v.* FROM saves s JOIN videos v ON v.id=s.ref_id WHERE s.kind='video' AND s.user_id=? AND v.status='yayinda' AND v.published_at<=? ORDER BY s.created DESC", u.id, now);
  const a = all("SELECT a.* FROM saves s JOIN articles a ON a.id=s.ref_id WHERE s.kind='yazi' AND s.user_id=? AND a.status='yayinda' AND a.published_at<=? ORDER BY s.created DESC", u.id, now);
  const p = all(`${ui.POST_SQL} JOIN saves s ON s.kind='gonderi' AND s.ref_id=p.id WHERE s.user_id=? AND p.hidden=0 ORDER BY s.created DESC`, u.id);
  ctx.html(layout(ctx, { title: 'Kaydettiklerim', noindex: true }, h`<div class="wrap page results"><h1>Kaydettiklerim</h1>${v.length + a.length + p.length ? h`${a.length ? h`<section><h2>Yazılar</h2><div class="agrid">${a.map((x) => ui.articleCard(x))}</div></section>` : ''}${v.length ? h`<section><h2>Videolar</h2><div class="vgrid">${v.map(ui.videoCard)}</div></section>` : ''}${p.length ? h`<section><h2>Gönderiler</h2><div class="feed">${p.map(ui.postRow)}</div></section>` : ''}` : ui.empty('Henüz bir şey kaydetmedin', 'Sonra dönmek istediğin video, yazı ya da gönderide “Kaydet”e bas.', h`<a class="btn" href="/yazilar">Yazılara göz at</a>`)}</div>`));
});

// ---- sıralama, üyeler, profil ----
GET('/siralama', (ctx) => {
  const k = ['7', '30', 'hep'].includes(ctx.q.get('sure')) ? ctx.q.get('sure') : '7';
  const list = all(`SELECT u.id,u.name,u.username,u.avatar,SUM(p.amount) s,${ui.PTS} FROM points p JOIN users u ON u.id=p.user_id WHERE p.created>? AND u.status='aktif' GROUP BY u.id HAVING s>0 ORDER BY s DESC, u.created LIMIT 50`, k === 'hep' ? 0 : Date.now() - Number(k) * DAY);
  const pts = ctx.user ? ui.pointsOf(ctx.user.id) : 0, l = ui.levelOf(pts);
  ctx.html(layout(ctx, { title: 'Sıralama', desc: 'Topluluğun en çok katkı veren üyeleri ve seviyeler.' }, h`<div class="wrap page two"><div><h1>Sıralama</h1><nav class="chips" aria-label="Dönem">${[['7', 'Son 7 gün'], ['30', 'Son 30 gün'], ['hep', 'Tüm zamanlar']].map(([v, t]) => h`<a href="/siralama?sure=${v}"${v === k ? raw(' aria-current="true"') : ''}>${t}</a>`)}</nav>
${list.length ? h`<ol class="rank">${list.map((u, i) => h`<li${u.id === ctx.user?.id ? raw(' class="me"') : ''}><b>${i + 1}</b>${ui.avatar(u)}<span><a href="/uye/${u.username}">${u.name}</a><small>${ui.levelOf(u.pts).name}</small></span><strong>${num(u.s)}</strong></li>`)}</ol>` : ui.empty('Bu dönemde puan alan yok', 'Bir videonun ödevini yazan ilk kişi listenin başına geçer.', h`<a class="btn btn-y" href="/videolar">Ödevlere bak</a>`)}</div>
<aside class="side">${ctx.user ? h`<div class="box box-v"><h3>Seviye ${l.n}</h3><p class="big">${l.name}</p><progress max="${l.next ? l.next.min - l.min : 1}" value="${l.next ? pts - l.min : 1}"></progress><p>${l.next ? `${l.next.name} olmak için ${num(l.next.min - pts)} puan daha` : 'En üst seviyedesin'}</p></div>` : ''}<div class="box"><h3>Puan nasıl kazanılır?</h3><p>Bir videonun ödevini yazdığında <b>3 puan</b>, paylaşımın beğenildiğinde <b>1 puan</b>. Çok yazmak değil, işe yarayanı yazmak kazandırır.</p><ol class="lvls">${ui.LEVELS.map((x) => h`<li${ctx.user && x.n === l.n ? raw(' class="on"') : ''}><span>${x.name}</span><b>${num(x.min)}</b></li>`)}</ol></div></aside></div>`));
});
GET('/uyeler', (ctx) => {
  gate(ctx);
  const per = 48, q = (ctx.q.get('q') || '').trim().slice(0, 40), like = `%${fold(q).replace(/[%_\\]/g, '\\$&')}%`;
  const w = "status='aktif' AND (fold(name) LIKE ? ESCAPE '\\' OR username LIKE ? ESCAPE '\\')";
  const total = val(`SELECT COUNT(*) FROM users WHERE ${w}`, like, like);
  const list = all(`SELECT u.*,${ui.PTS} FROM users u WHERE ${w} ORDER BY role='admin' DESC, role='mod' DESC, pts DESC, created LIMIT ${per} OFFSET ?`, like, like, (ctx.pageNo() - 1) * per);
  ctx.html(layout(ctx, { title: 'Üyeler', noindex: true }, h`<div class="wrap page"><h1>Üyeler</h1><form class="find" action="/uyeler"><label class="sr" for="uq">Üye ara</label><input id="uq" name="q" type="search" value="${q}" placeholder="İsim ya da kullanıcı adı"><button class="btn">Ara</button></form>
${list.length ? h`<ul class="people">${list.map((u) => h`<li>${ui.avatar(u)}<div><a href="/uye/${u.username}">${u.name}</a> ${ui.roleTag(u.role)}<small>${ui.levelOf(u.pts).name}</small>${u.bio ? h`<p>${clip(u.bio, 90)}</p>` : ''}</div></li>`)}</ul>${ui.pager(ctx, total, per)}` : ui.empty(q ? 'Eşleşen üye yok' : 'Henüz üye yok', q ? 'Başka bir isim dene.' : 'İlk üye sen ol.')}</div>`));
});
GET('/uye/:username', (ctx) => {
  gate(ctx);
  const u = get(`SELECT u.*,${ui.PTS} FROM users u WHERE username=?`, ctx.params.username);
  if (!u || (u.status !== 'aktif' && !ctx.user?.staff)) throw new HttpError(404, 'Bu üye bulunamadı.');
  const posts = all(`${ui.POST_SQL} WHERE p.user_id=? AND p.hidden=0 ORDER BY p.created DESC LIMIT 20`, u.id);
  const cm = all('SELECT * FROM comments WHERE user_id=? AND hidden=0 ORDER BY created DESC LIMIT 10', u.id).map((c) => { try { return { ...c, t: target(ctx, c.kind, c.ref_id) }; } catch { return null; } }).filter(Boolean);
  const l = ui.levelOf(u.pts), self = ctx.user?.id === u.id;
  const f = self ? val('SELECT COALESCE(SUM(minutes),0) FROM focus WHERE user_id=?', u.id) : 0;
  const oy = self || ctx.user?.staff ? oyunOf(u.id) : null; // oyunda kaldığı adımı üyenin kendisi ve yöneticiler görür
  ctx.html(layout(ctx, { title: u.name, desc: u.bio, noindex: true }, h`<header class="prof"><div class="wrap">${ui.avatar(u, 'av-l')}<div><h1>${u.name}</h1><p>@${u.username} ${ui.roleTag(u.role)} ${u.status !== 'aktif' ? h`<span class="tag">${u.status}</span>` : ''} · ${fmt('month', u.created)} tarihinden beri üye</p>${u.bio ? h`<p class="lead">${u.bio}</p>` : ''}${u.link ? h`<p><a href="${u.link}" target="_blank" rel="noopener nofollow ugc">${u.link.replace(/^https?:\/\//, '')}</a></p>` : ''}</div>
<dl class="nums"><div><dt>Seviye ${l.n}</dt><dd>${l.name}</dd></div><div><dt>Puan</dt><dd>${num(u.pts)}</dd></div>${self ? h`<div><dt>Odak (yalnız sen görürsün)</dt><dd>${mins(f)}</dd></div>` : ''}${oy ? h`<div><dt>Bekle ve Gör${self ? ' (yalnız sen görürsün)' : ''}</dt><dd>${oyunText(oy)}</dd></div>` : ''}</dl>${self ? h`<a class="btn btn-w" href="/ayarlar">Profili düzenle</a>` : ''}</div></header>
<div class="wrap page prof-b"><section><h2>Gönderiler</h2>${posts.length ? h`<div class="feed">${posts.map(ui.postRow)}</div>` : h`<p class="quiet">Henüz gönderi yok.</p>`}</section><section><h2>Son yorumlar</h2>${cm.length ? h`<ul class="cmini">${cm.map((c) => h`<li><p>${clip(mdText(c.body), 160)}</p><small><a href="${c.t.url}#yorum-${c.id}">${c.t.title}</a> · ${ago(c.created)}</small></li>`)}</ul>` : h`<p class="quiet">Henüz yorum yok.</p>`}</section></div>`));
});
