// Yönetim paneli.
import { readFileSync, rmSync } from 'node:fs';
import { GET, POST, saveImage } from '../lib/http.js';
import { all, get, run, set, saveSetting, SETTING_KEYS, uniqueSlug, val, tx, backup } from '../lib/db.js';
import { h, raw, HttpError, fmt, num, ago, clip, clock, slugify, fold, toLocalInput, fromLocalInput, httpUrl, dayKey, DAY } from '../lib/core.js';
import { mdRich, ytId, mdText } from '../lib/md.js';
import { createReset, endAllSessions, limit } from '../lib/auth.js';
import { videoTitle, syncChannel } from '../lib/youtube.js';
import { mailReady } from '../lib/mail.js';
import { target, deleteThread } from './community.js';
import { removeUser } from './account.js';
import { oyunText } from '../lib/oyun.js';
import * as ui from '../lib/ui.js';

const { layout, field, errorBox } = ui;
const page = (ctx, title, body) => ctx.html(layout(ctx, { title, noindex: true }, h`<div class="wrap page panel">${body}</div>`));
const head = (t, a) => h`<div class="sec-h"><h1>${t}</h1>${a || ''}</div>`;
const table = (cols, rows) => h`<div class="scroll"><table><thead><tr>${cols.map((c) => h`<th>${c}</th>`)}</tr></thead><tbody>${rows}</tbody></table></div>`;
const act = (url, label, o = {}) => h`<form method="post" action="${url}"${o.confirm ? h` data-confirm="${o.confirm}"` : ''}>${Object.entries(o.data || {}).map(([k, v]) => h`<input type="hidden" name="${k}" value="${v}">`)}<button class="act">${label}</button></form>`;
const state = (x) => (x.status === 'taslak' ? h`<span class="tag">Taslak</span>` : x.status === 'sirada' ? h`<span class="tag">Sırada</span>` : x.published_at > Date.now() ? h`<span class="tag tag-v">${fmt('full', x.published_at)}</span>` : h`<span class="tag tag-y">Yayında</span>`);
const staff = (ctx) => ctx.staff(), admin = (ctx) => ctx.admin();

GET('/panel', staff, (ctx) => {
  const now = Date.now(), n = (s, ...a) => val(s, ...a);
  const t0 = Date.parse(dayKey() + 'T00:00:00+03:00') - 29 * DAY;
  const by = new Map(all('SELECT CAST((created-?)/86400000 AS INTEGER) d, COUNT(*) n FROM users WHERE created>=? GROUP BY d', t0, t0).map((r) => [r.d, r.n]));
  const days = Array.from({ length: 30 }, (_, i) => ({ at: t0 + i * DAY, n: by.get(i) || 0 })), max = Math.max(4, ...days.map((d) => d.n));
  const kpi = [['Üye', n("SELECT COUNT(*) FROM users WHERE status='aktif'"), `son 7 günde ${num(n('SELECT COUNT(*) FROM users WHERE created>?', now - 7 * DAY))} yeni`], ['Bu hafta giren', n('SELECT COUNT(*) FROM users WHERE last_seen>?', now - 7 * DAY), 'farklı üye'], ['Gönderi', n('SELECT COUNT(*) FROM posts'), `son 7 günde ${num(n('SELECT COUNT(*) FROM posts WHERE created>?', now - 7 * DAY))}`], ['Yorum', n('SELECT COUNT(*) FROM comments'), `son 7 günde ${num(n('SELECT COUNT(*) FROM comments WHERE created>?', now - 7 * DAY))}`]];
  const top = all("SELECT title,slug,views FROM articles WHERE status='yayinda' ORDER BY views DESC LIMIT 5");
  const drafts = [...all("SELECT id,title,'videolar' k FROM videos WHERE status='taslak'"), ...all("SELECT id,title,'yazilar' k FROM articles WHERE status='taslak'")].slice(0, 8);
  const open = n('SELECT COUNT(*) FROM reports WHERE done=0'), wait = n("SELECT COUNT(*) FROM users WHERE status='bekliyor'");
  page(ctx, 'Yönetim', h`${head('Özet', h`<div class="cta"><a class="btn btn-y" href="/panel/videolar/yeni">Video ekle</a><a class="btn" href="/panel/yazilar/yeni">Yazı yaz</a></div>`)}
${open || (wait && ctx.user.admin) ? h`<p class="todo">${open ? h`<a href="/panel/bildirimler">${num(open)} şikâyet inceleme bekliyor</a>` : ''}${wait && ctx.user.admin ? h`<a href="/panel/uyeler?durum=bekliyor">${num(wait)} üyelik onay bekliyor</a>` : ''}</p>` : ''}
<dl class="kpi">${kpi.map(([t, v, s]) => h`<div><dt>${t}</dt><dd>${num(v)}</dd><small>${s}</small></div>`)}</dl>
<section class="paper"><h2>Son 30 günde yeni üyeler</h2><div class="bars" role="img" aria-label="Son 30 günde toplam ${num(days.reduce((s, d) => s + d.n, 0))} yeni üye">${days.map((d) => h`<i title="${fmt('short', d.at)}: ${d.n}" style="height:${Math.max(2, Math.round((d.n / max) * 100))}%"${d.n ? raw(' class="on"') : ''}></i>`)}</div><p class="axis"><span>${fmt('short', t0)}</span><span>en yüksek gün: ${num(Math.max(...days.map((d) => d.n)))}</span><span>bugün</span></p></section>
<div class="pair"><section class="paper"><h2>En çok okunan yazılar</h2><ul class="plain">${top.map((a) => h`<li><a href="/yazi/${a.slug}">${a.title}</a><b>${num(a.views)}</b></li>`)}</ul></section><section class="paper"><h2>Taslaklar</h2>${drafts.length ? h`<ul class="plain">${drafts.map((d) => h`<li><a href="/panel/${d.k}/${d.id}">${d.title}</a><span class="meta">${d.k === 'videolar' ? 'video' : 'yazı'}</span></li>`)}</ul>` : h`<p class="quiet">Bekleyen taslak yok.</p>`}</section></div>`);
});

// ---- videolar ----
GET('/panel/videolar', staff, (ctx) => {
  const list = all(`SELECT v.*,s.name stage,(SELECT COUNT(*) FROM comments WHERE kind='video' AND ref_id=v.id) c FROM videos v LEFT JOIN stages s ON s.id=v.stage_id ORDER BY status='taslak' DESC, status='sirada' DESC, CASE WHEN status='sirada' THEN number END, published_at DESC`);
  page(ctx, 'Videolar', h`${head('Videolar', h`<div class="cta">${act('/panel/videolar/cek', 'Kanaldan yeni videoları çek')}<a class="btn btn-y" href="/panel/videolar/yeni">Video ekle</a></div>`)}
${table(['Video', 'Durum', 'Tarih', 'Yorum', ''], list.map((v) => h`<tr><td><a href="/panel/videolar/${v.id}">${v.number ? `Dosya ${v.number}: ` : ''}${v.title}</a><small>${v.kind === 'short' ? 'Kısa video' : v.stage || 'Seri dışı'}${v.seconds ? ' · ' + clock(v.seconds) : ''}</small></td><td>${state(v)}</td><td>${fmt('date', v.published_at)}</td><td>${num(v.c)}</td><td>${v.yt ? h`<a class="act" href="/video/${v.slug}">Gör</a>` : ''}</td></tr>`))}`);
});
const vForm = (ctx, v, error) => page(ctx, v.id ? 'Videoyu düzenle' : 'Video ekle', h`${head(v.id ? 'Videoyu düzenle' : 'Video ekle')}${errorBox(error)}<form class="form" method="post" action="/panel/videolar/${v.id || 'yeni'}">
${field('YouTube bağlantısı', 'yt', v.yt_raw ?? (v.yt ? `https://youtu.be/${v.yt}` : ''), { ph: 'https://www.youtube.com/watch?v=…', hint: 'Başlığı boş bırakırsan YouTube’dan alınır. “Sırada” durumundaki videolar için bağlantı gerekmez.' })}${field('Başlık', 'title', v.title, { max: 160 })}
<div class="row">${field('Durum', 'status', v.status || 'yayinda', { options: [['yayinda', 'Yayında (tarihi gelince görünür)'], ['sirada', 'Sırada (seri haritasında adı görünür)'], ['taslak', 'Taslak (yalnız yöneticiler görür)']] })}${field('Yayın tarihi', 'at', toLocalInput(v.published_at), { type: 'datetime-local', hint: 'Boşsa şimdi. İleri bir tarih yazarsan o an yayınlanır.' })}</div>
<div class="row">${field('Tür', 'kind', v.kind || 'uzun', { options: [['uzun', 'Uzun video'], ['short', 'Kısa video']] })}${field('Seri aşaması', 'stage', v.stage_id, { options: [['', 'Seri dışı'], ...all('SELECT id,name FROM stages ORDER BY pos').map((s) => [s.id, s.name])] })}${field('Dosya no', 'number', v.number, { type: 'number' })}</div>
${field('Kısa açıklama', 'summary', v.summary, { rows: 3, max: 400 })}${field('Ödev', 'homework', v.homework, { rows: 3, max: 1000, hint: 'Yazarsan ana sayfadaki “Haftanın ödevi” bölümüne gelir ve ödevini yazan üyeler 3 puan kazanır.' })}${field('Ayrıntılı notlar', 'body', v.body, { rows: 8, md: true, hint: 'Bölümler, kaynaklar, bağlantılar.' })}
<p class="cta"><button class="btn btn-y">Kaydet</button><a class="lnk" href="/panel/videolar">Vazgeç</a></p></form>${v.id ? h`<div class="danger">${act(`/panel/videolar/${v.id}/sil`, 'Videoyu siteden sil', { confirm: 'Video, altındaki bütün yorumlarla birlikte siteden kalıcı olarak silinsin mi? YouTube’daki video etkilenmez.' })}</div>` : ''}`);
async function saveVideo(ctx, id) {
  const link = ctx.s('yt', 300), v = { id, yt: ytId(link), yt_raw: link, title: ctx.s('title', 160), status: ctx.s('status'), kind: ctx.s('kind') === 'short' || /\/shorts\//.test(link) ? 'short' : 'uzun', stage_id: ctx.n('stage') || null, number: ctx.n('number') || null, summary: ctx.s('summary', 400), homework: ctx.s('homework', 1000), body: ctx.s('body', 20000) };
  if (!['yayinda', 'sirada', 'taslak'].includes(v.status)) v.status = 'taslak';
  v.published_at = fromLocalInput(ctx.s('at')) ?? (v.status === 'yayinda' ? Date.now() : null);
  let error = link && !v.yt ? 'Bu bir YouTube video bağlantısına benzemiyor.' : !v.yt && v.status === 'yayinda' ? 'Yayınlamak için YouTube bağlantısı gerekli.' : v.yt && get('SELECT 1 FROM videos WHERE yt=? AND id<>?', v.yt, id || 0) ? 'Bu video sitede zaten var.' : '';
  if (!error && !v.title && v.yt) { try { v.title = (await videoTitle(v.yt)).slice(0, 160); } catch { error = 'Başlık YouTube’dan alınamadı. Lütfen elle yaz.'; } }
  if (!error && !v.title) error = 'Başlık gerekli.';
  if (error) return vForm(ctx, v, error);
  const a = [v.yt, v.title, v.status, v.kind, v.stage_id, v.number, v.summary, v.homework, v.body, v.published_at];
  if (id) run('UPDATE videos SET yt=?,title=?,status=?,kind=?,stage_id=?,number=?,summary=?,homework=?,body=?,published_at=? WHERE id=?', ...a, id);
  else run('INSERT INTO videos(yt,title,status,kind,stage_id,number,summary,homework,body,published_at,slug,created) VALUES(?,?,?,?,?,?,?,?,?,?,?,?)', ...a, uniqueSlug('videos', slugify(v.title)), Date.now());
  announce(); ctx.saved();
  ctx.go('/panel/videolar', v.status === 'yayinda' ? (v.published_at > Date.now() ? 'Zamanlandı. Tarihi gelince yayınlanacak.' : 'Video yayında.') : 'Kaydedildi.');
}
GET('/panel/videolar/yeni', staff, (ctx) => vForm(ctx, {}));
POST('/panel/videolar/yeni', staff, (ctx) => saveVideo(ctx, 0));
POST('/panel/videolar/cek', staff, async (ctx) => {
  limit('youtube', 20, 3600000);
  try { const n = await syncChannel({ publish: false }); ctx.go('/panel/videolar', n ? `${n} yeni video taslak olarak eklendi.` : 'Kanalda yeni video yok. Hepsi zaten sitede.'); } catch (e) { ctx.go('/panel/videolar', `Kanal okunamadı: ${e.message}`); }
});
const row = (ctx, t) => { const r = get(`SELECT * FROM ${t} WHERE id=?`, ctx.id()); if (!r) throw new HttpError(404, 'Kayıt bulunamadı.'); return r; };
GET('/panel/videolar/:id', staff, (ctx) => vForm(ctx, row(ctx, 'videos')));
POST('/panel/videolar/:id', staff, (ctx) => saveVideo(ctx, row(ctx, 'videos').id));
POST('/panel/videolar/:id/sil', staff, (ctx) => { const v = row(ctx, 'videos'); tx(() => { deleteThread('video', v.id); run('DELETE FROM points WHERE key LIKE ?', `odev:${v.id}:%`); run('DELETE FROM videos WHERE id=?', v.id); }); ctx.go('/panel/videolar', 'Video siteden silindi.'); });

// ---- yazılar ----
GET('/panel/yazilar', staff, (ctx) => page(ctx, 'Yazılar', h`${head('Yazılar', h`<a class="btn btn-y" href="/panel/yazilar/yeni">Yazı yaz</a>`)}${table(['Yazı', 'Durum', 'Tarih', 'Okunma', ''], all("SELECT * FROM articles ORDER BY status='taslak' DESC, published_at DESC").map((a) => h`<tr><td><a href="/panel/yazilar/${a.id}">${a.title}</a><small>${a.category}</small></td><td>${state(a)}</td><td>${fmt('date', a.published_at)}</td><td>${num(a.views)}</td><td><a class="act" href="/yazi/${a.slug}">Gör</a></td></tr>`))}`));
const COVERS = [['', 'Kapak yok'], ['yonetim', 'Takvim blokları'], ['yaratmak', 'Dilimlenmiş saat'], ['yetmiyor', 'Zaman konfetisi'], ['akis', 'Akış'], ['gtd', 'Gelen kutusu'], ['yillar', 'Daralan yıllar'], ['saat', 'Gece ve gündüz'], ['icat', 'Güneş saati'], ['nedir', 'Kum saati']];
const aForm = (ctx, a, error) => {
  const ready = (a.cover || '').match(/^\/s\/kapak\/(\w+)\.svg$/)?.[1];
  page(ctx, a.id ? 'Yazıyı düzenle' : 'Yazı yaz', h`${head(a.id ? 'Yazıyı düzenle' : 'Yazı yaz')}${errorBox(error)}<form class="form" method="post" action="/panel/yazilar/${a.id || 'yeni'}" enctype="multipart/form-data">${field('Başlık', 'title', a.title, { required: true, max: 160 })}${field('Özet', 'excerpt', a.excerpt, { rows: 2, max: 300, hint: 'Kartlarda ve arama sonuçlarında görünür.' })}${field('Metin', 'body', a.body, { rows: 22, md: true, required: true, hint: '## ile ara başlık açarsan yazının yanında içindekiler listesi oluşur.' })}
<div class="row">${field('Kategori', 'category', a.category, { max: 40, ph: all("SELECT DISTINCT category c FROM articles WHERE category<>''").map((c) => c.c).join(', ') })}${field('İlgili video', 'video', a.video_id, { options: [['', 'Yok'], ...all("SELECT id,title,number FROM videos WHERE kind='uzun' AND yt<>'' ORDER BY published_at DESC").map((v) => [v.id, `${v.number ? `Dosya ${v.number}: ` : ''}${v.title}`])] })}</div>
<div class="row">${field('Hazır kapak', 'ready', ready || '', { options: COVERS })}${field('Kendi kapağın', 'cover', '', { type: 'file', accept: 'image/jpeg,image/png,image/webp', hint: a.cover?.startsWith('/yukleme/') ? 'Şu an yüklediğin görsel kullanılıyor. Hazır kapak seçersen yerini o alır.' : '16:9, en az 1200 piksel genişlik önerilir.' })}</div>
<div class="row">${field('Durum', 'status', a.status || 'taslak', { options: [['taslak', 'Taslak'], ['yayinda', 'Yayında (tarihi gelince görünür)']] })}${field('Yayın tarihi', 'at', toLocalInput(a.published_at), { type: 'datetime-local', hint: 'Boşsa şimdi.' })}</div>
<p class="cta"><button class="btn btn-y">Kaydet</button><a class="lnk" href="/panel/yazilar">Vazgeç</a></p></form>${a.id ? h`<div class="danger">${act(`/panel/yazilar/${a.id}/sil`, 'Yazıyı sil', { confirm: 'Yazı ve altındaki yorumlar kalıcı olarak silinsin mi?' })}</div>` : ''}`);
};
async function saveArticle(ctx, old) {
  const a = { id: old?.id, title: ctx.s('title', 160), excerpt: ctx.s('excerpt', 300), body: ctx.s('body', 100000), category: ctx.s('category', 40), video_id: ctx.n('video') || null, status: ctx.s('status') === 'yayinda' ? 'yayinda' : 'taslak' };
  a.published_at = fromLocalInput(ctx.s('at')) ?? (a.status === 'yayinda' ? Date.now() : null);
  const ready = COVERS.find(([k]) => k && k === ctx.s('ready'))?.[0];
  a.cover = ready ? `/s/kapak/${ready}.svg` : old?.cover?.startsWith('/yukleme/') ? old.cover : '';
  if (a.title.length < 3 || !a.body) return aForm(ctx, a, 'Başlık ve metin gerekli.');
  a.cover = (await saveImage(ctx.body.get('cover'))) || a.cover;
  const v = [a.title, a.excerpt, a.body, a.category, a.video_id, a.cover, a.status, a.published_at, Date.now()];
  let slug = old?.slug;
  if (old) run('UPDATE articles SET title=?,excerpt=?,body=?,category=?,video_id=?,cover=?,status=?,published_at=?,updated=? WHERE id=?', ...v, old.id);
  else run('INSERT INTO articles(title,excerpt,body,category,video_id,cover,status,published_at,updated,slug,author_id,created) VALUES(?,?,?,?,?,?,?,?,?,?,?,?)', ...v, (slug = uniqueSlug('articles', slugify(a.title))), ctx.user.id, Date.now());
  announce(); ctx.saved();
  ctx.go(`/yazi/${slug}`, a.status === 'taslak' ? 'Taslak kaydedildi. Bu bir ön izleme.' : a.published_at > Date.now() ? 'Zamanlandı. Tarihi gelince yayınlanacak.' : 'Yazı yayında.');
}
GET('/panel/yazilar/yeni', staff, (ctx) => aForm(ctx, {}));
POST('/panel/yazilar/yeni', staff, (ctx) => saveArticle(ctx));
GET('/panel/yazilar/:id', staff, (ctx) => aForm(ctx, row(ctx, 'articles')));
POST('/panel/yazilar/:id', staff, (ctx) => saveArticle(ctx, row(ctx, 'articles')));
POST('/panel/yazilar/:id/sil', staff, (ctx) => { const a = row(ctx, 'articles'); tx(() => { deleteThread('yazi', a.id); run('DELETE FROM articles WHERE id=?', a.id); }); ctx.go('/panel/yazilar', 'Yazı silindi.'); });
POST('/panel/onizle', (ctx) => { ctx.need(); ctx.ok({ html: String(mdRich(ctx.s('body', 100000))) }); });
POST('/panel/gorsel', staff, async (ctx) => { const url = await saveImage(ctx.body.get('image')); if (!url) throw new HttpError(400, 'Görsel seçilmedi.'); ctx.ok({ url }); });

/** Yayın anı gelen içerikleri bütün üyelere bir kez bildirir. Dakikada bir ve her kayıttan sonra çalışır. */
export function announce() {
  const now = Date.now();
  for (const [t, path, text] of [['videos', 'video', 'Yeni video'], ['articles', 'yazi', 'Yeni yazı']]) {
    for (const x of all(`SELECT id,title,slug FROM ${t} WHERE status='yayinda' AND announced=0 AND published_at<=?`, now)) tx(() => {
      run(`UPDATE ${t} SET announced=1 WHERE id=?`, x.id);
      run("INSERT INTO notifs(user_id,text,url,created) SELECT id,?,?,? FROM users WHERE status='aktif'", `${text}: ${x.title}`, `/${path}/${x.slug}`, now);
    });
  }
}

// ---- etkinlikler ----
const eForm = (e = {}) => h`<form class="form paper" method="post" action="/panel/etkinlikler${e.id ? '/' + e.id : ''}"><h2>${e.id ? 'Etkinliği düzenle' : 'Yeni etkinlik'}</h2>${field('Ad', 'title', e.title, { required: true, max: 120, ph: 'Pazar akşamı ortak planlama' })}<div class="row">${field('Başlangıç', 'starts', toLocalInput(e.starts), { type: 'datetime-local', required: true })}${field('Bitiş', 'ends', toLocalInput(e.ends), { type: 'datetime-local', required: true })}</div>${field('Yayın / toplantı bağlantısı', 'url', e.url, { type: 'url', ph: 'https://', hint: 'Yalnızca giriş yapmış üyeler görür.' })}${field('Açıklama', 'body', e.body, { rows: 4, max: 3000 })}<p class="cta"><button class="btn btn-y">${e.id ? 'Kaydet' : 'Ekle ve üyelere bildir'}</button></p></form>`;
const ePage = (ctx, e, error) => page(ctx, 'Etkinlikler', h`${head('Etkinlikler')}${errorBox(error)}${eForm(e)}${table(['Etkinlik', 'Tarih', 'Katılan', ''], all('SELECT e.*,(SELECT COUNT(*) FROM rsvps WHERE event_id=e.id) n FROM events e ORDER BY starts DESC').map((x) => h`<tr><td><a href="/panel/etkinlikler/${x.id}">${x.title}</a></td><td>${fmt('full', x.starts)}</td><td>${num(x.n)}</td><td>${act(`/panel/etkinlikler/${x.id}/sil`, 'Sil', { confirm: 'Etkinlik ve katılım listesi kalıcı olarak silinsin mi?' })}</td></tr>`))}`);
GET('/panel/etkinlikler', staff, (ctx) => ePage(ctx));
GET('/panel/etkinlikler/:id', staff, (ctx) => ePage(ctx, row(ctx, 'events')));
function saveEvent(ctx, id) {
  const e = { id, title: ctx.s('title', 120), starts: fromLocalInput(ctx.s('starts')), ends: fromLocalInput(ctx.s('ends')), url: httpUrl(ctx.s('url', 400)), body: ctx.s('body', 3000) };
  if (!e.title || !e.starts || !e.ends || e.ends <= e.starts) return ePage(ctx, e, 'Ad gerekli ve bitiş, başlangıçtan sonra olmalı.');
  if (id) run('UPDATE events SET title=?,starts=?,ends=?,url=?,body=? WHERE id=?', e.title, e.starts, e.ends, e.url, e.body, id);
  else tx(() => {
    run('INSERT INTO events(title,starts,ends,url,body,created) VALUES(?,?,?,?,?,?)', e.title, e.starts, e.ends, e.url, e.body, Date.now());
    if (e.ends > Date.now()) run("INSERT INTO notifs(user_id,text,url,created) SELECT id,?,'/takvim',? FROM users WHERE status='aktif' AND id<>?", `Yeni etkinlik: ${e.title}, ${fmt('full', e.starts)}`, Date.now(), ctx.user.id);
  });
  ctx.go('/panel/etkinlikler', id ? 'Etkinlik güncellendi.' : 'Etkinlik eklendi.');
}
POST('/panel/etkinlikler', staff, (ctx) => saveEvent(ctx, 0));
POST('/panel/etkinlikler/:id', staff, (ctx) => saveEvent(ctx, row(ctx, 'events').id));
POST('/panel/etkinlikler/:id/sil', staff, (ctx) => { run('DELETE FROM events WHERE id=?', ctx.id()); ctx.go('/panel/etkinlikler', 'Etkinlik silindi.'); });

// ---- özlü sözler ----
const qPage = (ctx, q = {}, error) => page(ctx, 'Sözler', h`${head('Sözler')}<p class="meta">Bir yerde birden çok söz varsa her gün sıradaki gösterilir.</p>${errorBox(error)}<form class="form paper" method="post" action="/panel/sozler${q.id ? '/' + q.id : ''}"><h2>${q.id ? 'Sözü düzenle' : 'Yeni söz'}</h2>${field('Söz', 'text', q.text, { rows: 2, max: 240, required: true })}<div class="row">${field('Kim söyledi?', 'who', q.who, { max: 80 })}${field('Kaynak', 'source', q.source, { max: 120, ph: 'Kitap, mektup, yıl' })}${field('Nerede görünsün?', 'place', q.place || 'ana', { options: ui.PLACES })}</div><p class="cta"><button class="btn btn-y">${q.id ? 'Kaydet' : 'Ekle'}</button>${q.id ? h`<a class="lnk" href="/panel/sozler">Vazgeç</a>` : ''}</p></form>
<section>${table(['Söz', 'Yer', ''], ui.PLACES.flatMap(([k, t]) => all('SELECT * FROM quotes WHERE place=? ORDER BY id', k).map((x) => h`<tr><td><a href="/panel/sozler/${x.id}">${x.text}</a><small>${[x.who, x.source].filter(Boolean).join(', ')}</small></td><td>${t}</td><td>${act(`/panel/sozler/${x.id}/sil`, 'Sil', { confirm: 'Bu söz silinsin mi?' })}</td></tr>`)))}</section>`);
GET('/panel/sozler', staff, (ctx) => qPage(ctx));
GET('/panel/sozler/:id', staff, (ctx) => qPage(ctx, row(ctx, 'quotes')));
function saveQuote(ctx, id) {
  const q = { id, text: ctx.s('text', 240), who: ctx.s('who', 80), source: ctx.s('source', 120), place: ctx.s('place') };
  if (!q.text || !ui.PLACES.some(([k]) => k === q.place)) return qPage(ctx, q, 'Sözü yaz ve yerini seç.');
  if (id) run('UPDATE quotes SET text=?,who=?,source=?,place=? WHERE id=?', q.text, q.who, q.source, q.place, id);
  else run('INSERT INTO quotes(text,who,source,place) VALUES(?,?,?,?)', q.text, q.who, q.source, q.place);
  ctx.go('/panel/sozler', 'Kaydedildi.');
}
POST('/panel/sozler', staff, (ctx) => saveQuote(ctx, 0));
POST('/panel/sozler/:id', staff, (ctx) => saveQuote(ctx, row(ctx, 'quotes').id));
POST('/panel/sozler/:id/sil', staff, (ctx) => { run('DELETE FROM quotes WHERE id=?', ctx.id()); ctx.go('/panel/sozler', 'Söz silindi.'); });

// ---- referanslar ----
const rPage = (ctx, r = {}, error) => page(ctx, 'Referanslar', h`${head('Referanslar')}<p class="meta">Ana sayfanın en altında görünür. Üyeler kendi cümlesini yazar, sen onaylarsın. Siteye üye olmayanların cümlelerini, izinlerini aldıktan sonra buradan ekleyebilirsin.</p>${errorBox(error)}
<section>${(() => { const list = all("SELECT * FROM refs ORDER BY status='yayinda', created DESC"); return list.length ? table(['Cümle', 'Kişi', 'Durum', ''], list.map((x) => h`<tr><td>${x.body}</td><td>${x.name}<small>${x.detail}</small><small>${x.user_id ? 'Üye yazdı' : 'Panelden eklendi'}</small></td><td>${x.status === 'yayinda' ? h`<span class="tag tag-y">Yayında</span>` : h`<span class="tag">Onay bekliyor</span>`}</td><td>${act(`/panel/referanslar/${x.id}`, x.status === 'yayinda' ? 'Yayından al' : 'Onayla')}${act(`/panel/referanslar/${x.id}/sil`, 'Sil', { confirm: 'Bu referans kalıcı olarak silinsin mi?' })}</td></tr>`)) : ui.empty('Henüz referans yok', 'Bir üye deneyimini yazdığında burada onayını bekler.'); })()}</section>
<form class="form paper" method="post" action="/panel/referanslar"><h2>Dışarıdan ekle</h2>${field('Kişinin kendi cümlesi', 'body', r.body, { rows: 3, max: 400, required: true, hint: 'Yazdığı gibi aktar.' })}<div class="row">${field('Adı', 'name', r.name, { max: 60, required: true })}${field('Tanıtım', 'detail', r.detail, { max: 60, ph: 'YouTube izleyicisi' })}</div><label class="ck"><input type="checkbox" name="izin" value="1" required> Bu cümle gerçek bir kişiye ait ve yayınlamak için iznini aldım.</label><p class="cta"><button class="btn btn-y">Yayınla</button></p></form>`);
GET('/panel/referanslar', staff, (ctx) => rPage(ctx));
POST('/panel/referanslar', staff, (ctx) => {
  const r = { body: ctx.s('body', 400), name: ctx.s('name', 60), detail: ctx.s('detail', 60) };
  if (!r.body || !r.name || !ctx.s('izin')) return rPage(ctx, r, 'Cümleyi, adı ve izin kutusunu doldur.');
  run("INSERT INTO refs(name,detail,body,status,created) VALUES(?,?,?,'yayinda',?)", r.name, r.detail, r.body, Date.now());
  ctx.go('/panel/referanslar', 'Referans yayında.');
});
POST('/panel/referanslar/:id', staff, (ctx) => { const r = row(ctx, 'refs'), on = r.status !== 'yayinda'; run('UPDATE refs SET status=? WHERE id=?', on ? 'yayinda' : 'bekliyor', r.id); ctx.go('/panel/referanslar', on ? 'Referans yayında.' : 'Yayından alındı.'); });
POST('/panel/referanslar/:id/sil', staff, (ctx) => { run('DELETE FROM refs WHERE id=?', ctx.id()); ctx.go('/panel/referanslar', 'Referans silindi.'); });

// ---- şikâyetler ----
GET('/panel/bildirimler', staff, (ctx) => {
  const list = all('SELECT r.*,u.name,u.username FROM reports r LEFT JOIN users u ON u.id=r.user_id ORDER BY r.done, r.created DESC LIMIT 100').map((r) => { let t = null; try { t = target(ctx, r.kind, r.ref_id); } catch { /* silinmiş */ } return { ...r, t }; });
  page(ctx, 'Şikâyetler', h`${head('Şikâyetler')}${list.length ? table(['İçerik', 'Neden', 'Bildiren', 'Durum'], list.map((r) => h`<tr><td>${r.t ? h`<a href="${r.t.url}">${clip(r.t.title, 90)}</a>` : 'Silinmiş içerik'}<small>${r.kind === 'yorum' ? 'Yorum' : 'Gönderi'}</small></td><td>${r.reason}</td><td>${r.name || 'Silinmiş üye'}<small>${ago(r.created)}</small></td><td>${r.done ? 'Kapandı' : act(`/panel/bildirimler/${r.id}`, 'İncelendi, kapat')}</td></tr>`)) : ui.empty('Şikâyet yok', 'Üyeler bir gönderi ya da yorumu bildirdiğinde burada görünür.')}<p class="meta">İçeriği açınca altındaki “Gizle” ya da “Sil” ile işlem yapabilirsin.</p>`);
});
POST('/panel/bildirimler/:id', staff, (ctx) => { run('UPDATE reports SET done=1 WHERE id=?', ctx.id()); ctx.go('/panel/bildirimler', 'Şikâyet kapatıldı.'); });

// ---- üyeler (yalnız yönetici) ----
GET('/panel/uyeler', admin, (ctx) => {
  const per = 50, q = (ctx.q.get('q') || '').slice(0, 60), st = ['bekliyor', 'yasakli'].includes(ctx.q.get('durum')) ? ctx.q.get('durum') : '', like = `%${fold(q).replace(/[%_\\]/g, '\\$&')}%`;
  const w = `(fold(name) LIKE ? ESCAPE '\\' OR username LIKE ? ESCAPE '\\' OR email LIKE ? ESCAPE '\\')${st ? ` AND status='${st}'` : ''}`;
  const total = val(`SELECT COUNT(*) FROM users WHERE ${w}`, like, like, like);
  const list = all(`SELECT u.*,${ui.PTS},(SELECT adim FROM oyun WHERE user_id=u.id) adim FROM users u WHERE ${w} ORDER BY created DESC LIMIT ${per} OFFSET ?`, like, like, like, (ctx.pageNo() - 1) * per);
  const on = (u) => (u.id === ctx.user.id ? h`<span class="meta">Sensin</span>` : h`<details class="inl"><summary class="act">İşlemler</summary><div class="pop">${u.status === 'bekliyor' ? act(`/panel/uyeler/${u.id}`, 'Onayla', { data: { ne: 'aktif' } }) : ''}${u.role === 'uye' && u.status === 'aktif' ? act(`/panel/uyeler/${u.id}`, 'Moderatör yap', { data: { ne: 'mod' }, confirm: `${u.name} videoları, yazıları ve topluluğu yönetebilecek. Onaylıyor musun?` }) : ''}${u.role === 'mod' ? act(`/panel/uyeler/${u.id}`, 'Moderatörlükten al', { data: { ne: 'uye' } }) : ''}${act(`/panel/uyeler/${u.id}`, 'Şifre bağlantısı oluştur', { data: { ne: 'sifre' } })}${u.status === 'yasakli' ? act(`/panel/uyeler/${u.id}`, 'Engeli kaldır', { data: { ne: 'aktif' } }) : act(`/panel/uyeler/${u.id}`, 'Engelle', { data: { ne: 'yasakli' }, confirm: `${u.name} siteye giremeyecek. Engellensin mi?` })}${act(`/panel/uyeler/${u.id}`, 'Hesabı sil', { data: { ne: 'sil' }, confirm: `${u.name} ve bütün paylaşımları kalıcı olarak silinsin mi? Geri alınamaz.` })}</div></details>`);
  page(ctx, 'Üyeler', h`${head('Üyeler', h`<a class="btn btn-o" href="/panel/uyeler.csv">Listeyi indir (CSV)</a>`)}<form class="find" action="/panel/uyeler"><label class="sr" for="mq">Ara</label><input id="mq" name="q" type="search" value="${q}" placeholder="İsim, kullanıcı adı, e-posta"><button class="btn">Ara</button></form><nav class="chips">${[['', 'Hepsi'], ['bekliyor', 'Onay bekleyen'], ['yasakli', 'Engelli']].map(([k, t]) => h`<a href="/panel/uyeler${k ? '?durum=' + k : ''}"${k === st ? raw(' aria-current="true"') : ''}>${t}</a>`)}</nav>
${list.length ? table(['Üye', 'E-posta', 'Durum', 'Kayıt', 'Son giriş', 'Puan', 'Oyun', ''], list.map((u) => h`<tr><td><a href="/uye/${u.username}">${u.name}</a> ${ui.roleTag(u.role)}<small>@${u.username}</small></td><td>${u.email}${mailReady() && !u.email_ok ? h`<small>doğrulanmadı</small>` : ''}</td><td>${{ aktif: 'Aktif', bekliyor: 'Onay bekliyor', yasakli: 'Engelli' }[u.status]}</td><td>${fmt('short', u.created)}</td><td>${ago(u.last_seen)}</td><td>${num(u.pts)}</td><td>${oyunText(u) || 'Başlamadı'}</td><td>${on(u)}</td></tr>`)) : ui.empty('Üye bulunamadı', 'Aramayı ya da filtreyi değiştir.')}${ui.pager(ctx, total, per)}`);
});
GET('/panel/uyeler.csv', admin, (ctx) => {
  const c = (s) => { let v = String(s ?? ''); if (/^[=+\-@\t]/.test(v)) v = "'" + v; return `"${v.replace(/"/g, '""')}"`; }; // Excel formülü olarak çalışmasın
  ctx.send('text/csv; charset=utf-8', '\ufeff' + [['Ad', 'Kullanıcı adı', 'E-posta', 'Rol', 'Durum', 'Kayıt', 'Oyunda geçtiği adım', 'Oyunda beklediği dakika'], ...all('SELECT u.name,u.username,u.email,u.role,u.status,u.created,o.adim,o.saniye FROM users u LEFT JOIN oyun o ON o.user_id=u.id ORDER BY u.created').map((u) => [u.name, u.username, u.email, u.role, u.status, dayKey(u.created), u.adim, u.saniye == null ? '' : Math.round(u.saniye / 60)])].map((r) => r.map(c).join(';')).join('\r\n'), { 'content-disposition': `attachment; filename="uyeler-${dayKey()}.csv"`, 'cache-control': 'no-store' });
});
POST('/panel/uyeler/:id', admin, (ctx) => {
  const u = row(ctx, 'users'), ne = ctx.s('ne');
  if (u.id === ctx.user.id || u.role === 'admin') throw new HttpError(403, 'Yönetici hesabı üzerinde bu işlem yapılamaz.');
  if (ne === 'sifre') {
    const url = `${ctx.origin}/sifre/${createReset(u.id, DAY)}`;
    return page(ctx, 'Şifre bağlantısı', h`${head('Şifre bağlantısı hazır')}<p>Bu bağlantıyı yalnızca <b>${u.name}</b> kişisine, kayıtlı adresine (${u.email}) gönder. 24 saat geçerli ve bir kez kullanılabilir.</p><p class="copy"><input readonly value="${url}" aria-label="Şifre bağlantısı"><button class="btn" type="button" data-copy="${url}">Kopyala</button></p><p><a href="/panel/uyeler">Üyelere dön</a></p>`);
  }
  if (ne === 'sil') { removeUser(u.id); return ctx.go('/panel/uyeler', 'Hesap ve paylaşımları silindi.'); }
  if (ne === 'mod' || ne === 'uye') run('UPDATE users SET role=? WHERE id=?', ne, u.id);
  else if (ne === 'aktif' || ne === 'yasakli') { run('UPDATE users SET status=? WHERE id=?', ne, u.id); if (ne === 'yasakli') endAllSessions(u.id); }
  else throw new HttpError(400, 'Bilinmeyen işlem.');
  ctx.go('/panel/uyeler', `${u.name} güncellendi.`);
});

// ---- kategoriler ve seri aşamaları ----
const listForm = (t, items, extra) => h`<form class="form" method="post" action="/panel/kategoriler/${t}">${items.map((c, i) => h`<div class="row cat"><input type="hidden" name="id${i}" value="${c.id}">${field('Ad', `name${i}`, c.name, { max: 40 })}${field('Sıra', `pos${i}`, c.pos + 1, { type: 'number' })}${extra ? h`<label class="ck"><input type="checkbox" name="staff${i}" value="1"${c.staff_only ? ' checked' : ''}> Yalnız yöneticiler yazar</label>` : ''}<label class="ck"><input type="checkbox" name="del${i}" value="1"> Sil</label></div>`)}<div class="row cat">${field('Yeni ekle', 'yeni', '', { max: 40 })}</div><button class="btn btn-y">Kaydet</button></form>`;
GET('/panel/kategoriler', admin, (ctx) => page(ctx, 'Kategoriler', h`${head('Kategoriler')}<section class="paper"><h2>Topluluk kategorileri</h2><p class="meta">Bir kategori silinirse içindeki gönderiler kategorisiz kalır, silinmez.</p>${listForm('topluluk', all('SELECT * FROM cats ORDER BY pos'), true)}</section><section class="paper"><h2>Zaman Serisi aşamaları</h2><p class="meta">Bir aşama silinirse videoları haritadan kalkar, silinmez.</p>${listForm('asamalar', all('SELECT * FROM stages ORDER BY pos'))}</section>`));
POST('/panel/kategoriler/:t', admin, (ctx) => {
  const c = ctx.params.t === 'topluluk', t = c ? 'cats' : 'stages';
  tx(() => {
    for (let i = 0; ctx.n(`id${i}`); i++) {
      const id = ctx.n(`id${i}`), name = ctx.s(`name${i}`, 40);
      if (ctx.s(`del${i}`)) run(`DELETE FROM ${t} WHERE id=?`, id);
      else if (name) { run(`UPDATE ${t} SET name=?,pos=? WHERE id=?`, name, Math.max(0, ctx.n(`pos${i}`) - 1), id); if (c) run('UPDATE cats SET staff_only=? WHERE id=?', ctx.s(`staff${i}`) ? 1 : 0, id); }
    }
    const n = ctx.s('yeni', 40), pos = 1 + (val(`SELECT MAX(pos) FROM ${t}`) ?? -1);
    if (n) c ? run('INSERT INTO cats(slug,name,pos) VALUES(?,?,?)', uniqueSlug('cats', slugify(n)), n, pos) : run('INSERT INTO stages(name,pos) VALUES(?,?)', n, pos);
  });
  ctx.go('/panel/kategoriler', 'Kaydedildi.');
});

// ---- sayfalar ----
GET('/panel/sayfalar', admin, (ctx) => page(ctx, 'Sayfalar', h`${head('Sayfalar')}${table(['Sayfa', 'Son güncelleme', ''], all('SELECT * FROM pages').map((p) => h`<tr><td><a href="/panel/sayfalar/${p.slug}">${p.title}</a></td><td>${fmt('date', p.updated)}</td><td><a class="act" href="/sayfa/${p.slug}">Gör</a></td></tr>`))}`));
const pg = (ctx) => { const p = get('SELECT * FROM pages WHERE slug=?', ctx.params.slug); if (!p) throw new HttpError(404, 'Sayfa bulunamadı.'); return p; };
GET('/panel/sayfalar/:slug', admin, (ctx) => { const p = pg(ctx); page(ctx, p.title, h`${head(p.title)}<form class="form" method="post">${field('Başlık', 'title', p.title, { required: true, max: 100 })}${field('Metin', 'body', p.body, { rows: 24, md: true, required: true })}<button class="btn btn-y">Kaydet</button></form>`); });
POST('/panel/sayfalar/:slug', admin, (ctx) => { const p = pg(ctx); run('UPDATE pages SET title=?,body=?,updated=? WHERE slug=?', ctx.s('title', 100) || p.title, ctx.s('body', 100000), Date.now(), p.slug); ctx.saved(); ctx.go(`/sayfa/${p.slug}`, 'Sayfa güncellendi.'); });

// ---- ayarlar ----
GET('/panel/ayarlar', admin, (ctx) => page(ctx, 'Site ayarları', h`${head('Site ayarları')}<form class="form" method="post">
<section class="paper"><h2>Kimlik</h2>${field('Site adı', 'site_name', set('site_name'), { required: true, max: 60 })}${field('Ana sayfa başlığı', 'headline', set('headline'), { max: 120 })}${field('Kısa tanıtım', 'tagline', set('tagline'), { rows: 2, max: 300 })}${field('Duyuru şeridi', 'announcement', set('announcement'), { max: 200, hint: 'Doluysa bütün sayfaların üstünde görünür.' })}</section>
<section class="paper"><h2>Bağlantılar</h2>${field('YouTube', 'youtube', set('youtube'), { type: 'url' })}${field('Instagram', 'instagram', set('instagram'), { type: 'url' })}${field('İletişim e-postası', 'contact', set('contact'), { type: 'email' })}</section>
<section class="paper"><h2>Topluluk</h2>${field('Yeni üyelik', 'registration', set('registration'), { options: [['acik', 'Açık: herkes hemen katılır'], ['onayli', 'Onaylı: her başvuruyu sen onaylarsın'], ['kapali', 'Kapalı: yeni üye alınmaz']] })}${field('Gönderileri kim okuyabilir?', 'community', set('community'), { options: [['acik', 'Herkes'], ['uye', 'Yalnızca üyeler']] })}</section>
<section class="paper"><h2>YouTube kanalı</h2>${field('Kanal kimliği', 'channel_id', set('channel_id'), { max: 40, hint: 'UC ile başlar.' })}${field('Kanala yeni video yüklediğimde', 'auto_sync', set('auto_sync'), { options: [['0', 'Bir şey yapma, ben eklerim'], ['1', 'Saatte bir kontrol et ve sitede kendiliğinden yayınla']] })}</section>
<button class="btn btn-y">Ayarları kaydet</button></form>
<section class="paper"><h2>Yedek ve e-posta</h2><p>Veritabanı her gün kendiliğinden yedeklenir, son 7 gün saklanır. Yüklenen görseller <code>data/yukleme</code> klasöründedir.</p><p><a class="btn btn-o" href="/panel/yedek">Yedeği şimdi indir</a></p><p class="meta">Yedek dosyasında üyelerin e-posta adresleri bulunur; güvenli bir yerde sakla.</p><p>Şifre yenileme e-postası: <b>${mailReady() ? 'açık' : 'kapalı'}</b>${mailReady() ? '' : '. Açmak için .env dosyasına SMTP bilgilerini yaz. O zamana kadar Üyeler bölümünden tek kullanımlık bağlantı oluşturabilirsin.'}</p></section>`));
POST('/panel/ayarlar', admin, (ctx) => {
  const pick = { registration: ['acik', 'onayli', 'kapali'], community: ['acik', 'uye'], auto_sync: ['0', '1'] };
  for (const k of SETTING_KEYS) {
    let v = ctx.s(k, 300);
    if (pick[k] && !pick[k].includes(v)) continue;
    if (k === 'site_name' && !v) continue;
    if (k === 'youtube' || k === 'instagram') v = httpUrl(v);
    saveSetting(k, v);
  }
  ctx.go('/panel/ayarlar', 'Ayarlar kaydedildi.');
});
GET('/panel/yedek', admin, (ctx) => { const f = backup('indirilen.db'), b = readFileSync(f); rmSync(f, { force: true }); ctx.send('application/octet-stream', b, { 'content-disposition': `attachment; filename="zaman-rehberi-${dayKey()}.db"`, 'cache-control': 'no-store' }); });
