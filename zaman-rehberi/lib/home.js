// Ana sayfanın topluluk bölümleri: merkez, cevap bekleyen yorumlar, referanslar.
import { all, get, set, val } from './db.js';
import { h, num, clip, ago, fmt, MIN, DAY } from './core.js';
import { mdText } from './md.js';
import { asset } from './http.js';
import { ADIM, oyunOf } from './oyun.js';
import * as ui from './ui.js';

const { icon } = ui;
export const canRead = (ctx) => set('community') === 'acik' || !!ctx.user;
const join = (next) => `/kayit?next=${encodeURIComponent(next)}`;

/** Sayfadan ayrılmadan yanıt yazma alanı. Üye olmayanı kayda götürür. */
const reply = (ctx, { kind, id, parent = 0, label = 'Yanıtla', ph, url, open }) => {
  if (!ctx.user) return h`<a class="act" href="${join(url)}">${icon('talk')}${label}</a>`;
  const key = `h${kind}${id}-${parent}`;
  const form = h`<form method="post" action="/yorum" class="cform"><input type="hidden" name="kind" value="${kind}"><input type="hidden" name="id" value="${id}">${parent ? h`<input type="hidden" name="parent" value="${parent}">` : ''}<label class="sr" for="${key}">${label}</label><textarea id="${key}" name="body" rows="2" maxlength="5000" required placeholder="${ph}" data-grow></textarea><button class="btn">${label}</button></form>`;
  return open ? form : h`<details class="inl wide"><summary class="act">${icon('talk')}${label}</summary>${form}</details>`;
};

const IDEAS = [['deneyim', 'Bu hafta zamanım en çok nereye gitti?'], ['soru', 'Sürekli ertelediğim bir işe nasıl başlarım?'], ['oneri', 'Zamanımı yönetirken bana en çok yarayan araç']];

export function hub(ctx) {
  const now = Date.now(), me = ctx.user, open = canRead(ctx), shown = new Set();
  const posts = open ? all(`${ui.POST_SQL} WHERE p.hidden=0 ORDER BY p.pinned DESC, p.active DESC LIMIT 5`) : [];
  const cats = all('SELECT c.*,(SELECT COUNT(*) FROM posts WHERE cat_id=c.id AND hidden=0) n FROM cats c ORDER BY pos');
  const n = val("SELECT COUNT(*) FROM users WHERE status='aktif'"), on = val("SELECT COUNT(*) FROM users WHERE status='aktif' AND last_seen>?", now - 5 * MIN);
  const total = val('SELECT COUNT(*) FROM posts WHERE hidden=0'), said = val('SELECT COUNT(*) FROM comments WHERE hidden=0');
  const top = all("SELECT u.id,u.name,u.username,u.avatar,SUM(p.amount) s FROM points p JOIN users u ON u.id=p.user_id WHERE p.created>? AND u.status='aktif' GROUP BY u.id HAVING s>0 ORDER BY s DESC LIMIT 5", now - 7 * DAY);
  const fresh = all("SELECT u.id,u.name,u.username,u.avatar FROM users u WHERE status='aktif' ORDER BY created DESC LIMIT 8");
  const ev = get('SELECT * FROM events WHERE ends>? ORDER BY starts LIMIT 1', now);
  const write = (cat, title) => { const u = '/topluluk/yeni' + (cat ? `?${new URLSearchParams({ kategori: cat, baslik: title })}` : ''); return me ? u : join(u); };
  const card = (p) => {
    const mine = me && !!get("SELECT 1 FROM likes WHERE kind='gonderi' AND ref_id=? AND user_id=?", p.id, me.id);
    const last = all(`SELECT c.*,u.name,u.username,u.avatar FROM comments c JOIN users u ON u.id=c.user_id WHERE c.kind='gonderi' AND c.ref_id=? AND c.hidden=0 ORDER BY c.created DESC LIMIT 2`, p.id).reverse();
    last.forEach((c) => shown.add(c.id));
    const img = p.yt ? ui.thumb(p.yt) : p.image, url = `/topluluk/${p.id}`;
    return h`<article class="hpost"><header>${ui.avatar({ ...p, id: p.user_id }, 'av-s')}<p class="meta">${ui.byline(p, p.created, p.edited)}${p.cat ? h` · <a href="/topluluk?kategori=${p.cat_slug}">${p.cat}</a>` : ''}</p>${p.pinned ? h`<span class="tag">${icon('pin')}Sabit</span>` : ''}</header>
<div class="hpost-b"><div><h3><a href="${url}">${p.title}</a></h3><p class="ex">${clip(mdText(p.body), 210)}</p></div>${img ? h`<a href="${url}" tabindex="-1" aria-hidden="true"><img src="${img}" alt="" loading="lazy"></a>` : ''}</div>
${last.length ? h`<ul class="hrep">${last.map((c) => h`<li>${ui.avatar({ ...c, id: c.user_id }, 'av-s')}<p><a class="who" href="/uye/${c.username}">${c.name}</a> ${clip(mdText(c.body), 140)} <span class="meta">${ago(c.created)}</span></p></li>`)}</ul>` : ''}
<div class="cacts">${ui.likeBtn(ctx, 'gonderi', p.id, p.likes, mine)}<a class="act" href="${url}#yorumlar">${num(p.replies)} yanıt</a>${p.locked ? '' : reply(ctx, { kind: 'gonderi', id: p.id, ph: `${p.name} için yanıtın…`, url })}</div></article>`;
  };
  const feed = posts.map(card);
  const html = h`<section class="hub" aria-label="Topluluk"><div class="wrap hub-g">
<nav class="hub-l" aria-label="Topluluk başlıkları"><h2>Topluluk</h2><a href="/topluluk"><span>Bütün gönderiler</span><b>${num(total)}</b></a>${cats.map((c) => h`<a href="/topluluk?kategori=${c.slug}"><span>${c.name}</span><b>${num(c.n)}</b></a>`)}<a href="/siralama"><span>Sıralama</span></a><a href="/uyeler"><span>Üyeler</span><b>${num(n)}</b></a><a href="/takvim"><span>Takvim</span></a></nav>
<div class="hub-c"><a class="ask" href="${write()}">${me ? ui.avatar(me) : icon('talk')}<span>Bugün zamanın nereye gitti?</span><b class="btn btn-y">Yaz</b></a>
<div class="ideas"><span class="meta">Konu aç:</span>${IDEAS.map(([c, t]) => h`<a href="${write(c, t)}">${t}</a>`)}</div>
${feed.length ? feed : h`<p class="hpost quiet">${open ? 'İlk gönderiyi sen aç.' : 'Topluluk gönderilerini yalnızca üyeler görebilir.'}</p>`}
<p class="hub-m"><a class="more" href="/topluluk">Topluluğun tamamı ${icon('arrow')}</a></p></div>
<aside class="hub-r"><div class="box box-v"><dl class="nums"><div><dt>Üye</dt><dd>${num(n)}</dd></div><div><dt>Çevrimiçi</dt><dd>${num(on)}</dd></div><div><dt>Yorum</dt><dd>${num(said)}</dd></div></dl>${fresh.length ? h`<p class="faces">${fresh.map((u) => h`<a href="/uye/${u.username}" title="${u.name}" aria-label="${u.name}">${ui.avatar(u, 'av-s')}</a>`)}</p>` : ''}${me ? h`<a class="btn btn-y" href="/topluluk/yeni">Yeni gönderi</a>` : h`<a class="btn btn-y" href="/kayit">Ücretsiz katıl</a>`}</div>
<div class="box"><h3>Son 7 günün öncüleri</h3>${top.length ? h`<ol class="lead5">${top.map((u) => h`<li>${ui.avatar(u, 'av-s')}<a href="/uye/${u.username}">${u.name}</a><b>+${num(u.s)}</b></li>`)}</ol>` : h`<p class="quiet">Bu hafta henüz puan alan yok. Ödevini yaz, ilk sıraya geç.</p>`}</div>
<div class="box"><h3>${ev ? 'Sıradaki buluşma' : 'Birlikte çalış'}</h3>${ev ? h`<p><b>${ev.title}</b><br>${fmt('full', ev.starts)}</p><a class="btn btn-o" href="/takvim">Takvime bak</a>` : h`<p>Günün üç işini yaz, blok blok çalış.</p><a class="btn btn-o" href="/odak">Odak sayacını aç</a>`}</div>${ui.quote('topluluk', 'box')}</aside></div></section>`;
  return { html, shown };
}

/** Oyunun ana sayfadaki yeri. Üyeye kaldığı adımı gösterir. */
export function game(ctx) {
  const r = ctx.user && oyunOf(ctx.user.id), n = r?.adim || 0;
  return h`<section class="game" aria-labelledby="oyun-b"><img src="${asset('oyun/kapak.jpg')}" alt="" width="1200" height="630" loading="lazy"><div class="wrap"><div class="game-t"><h2 id="oyun-b">Bekle ve Gör</h2><p>Sakin bir bekleme oyunu. İlk adımda bir dakika, sonuncusunda altmış dakika yalnızca bakarsın. Beklerken üç küçük şey belirir; gözün oradaysa görürsün.</p>${r ? h`<p class="game-n">${n >= ADIM ? 'Altmış adımı da tamamladın.' : `${n + 1}. adımdasın, ${n} adım geçtin.`}</p>` : ''}<p class="cta"><a class="btn btn-y" href="/oyun">${!r ? 'Oyuna gir' : n >= ADIM ? 'Yeniden bekle' : 'Kaldığın yerden sürdür'}</a>${ctx.user ? '' : h`<a class="btn btn-w" href="/kayit?next=/oyun">Oyun için kaydol</a>`}</p></div></div></section>`;
}

/** Videolar, yazılar ve gönderiler altındaki yorumlar. Yalnızca başkalarının yanıtsız yorumları. */
export function talk(ctx, skip) {
  const now = Date.now(), live = "status='yayinda' AND published_at<=?";
  const list = all(`SELECT c.*,u.name,u.username,u.avatar,u.role,${ui.PTS},
    (SELECT COUNT(*) FROM comments WHERE parent_id=c.id AND hidden=0) answers,
    CASE c.kind WHEN 'video' THEN (SELECT title FROM videos WHERE id=c.ref_id AND ${live}) WHEN 'yazi' THEN (SELECT title FROM articles WHERE id=c.ref_id AND ${live}) ELSE (SELECT title FROM posts WHERE id=c.ref_id AND hidden=0 AND locked=0) END t,
    CASE c.kind WHEN 'video' THEN (SELECT '/video/'||slug FROM videos WHERE id=c.ref_id) WHEN 'yazi' THEN (SELECT '/yazi/'||slug FROM articles WHERE id=c.ref_id) ELSE '/topluluk/'||c.ref_id END url
    FROM comments c JOIN users u ON u.id=c.user_id WHERE c.hidden=0 AND c.parent_id IS NULL AND (c.kind<>'gonderi' OR ?) AND t IS NOT NULL AND answers=0 AND c.user_id<>?
    ORDER BY c.created DESC LIMIT 16`, now, now, canRead(ctx) ? 1 : 0, ctx.user?.id ?? 0).filter((c) => !skip.has(c.id)).slice(0, 6);
  if (!list.length) return '';
  return h`<section class="wrap sec"><div class="sec-h"><h2>Cevabını bekleyen yorumlar</h2><p>Bildiğin bir şey varsa buradan yaz.</p></div><ul class="talks">${list.map((c) => h`<li>${ui.avatar({ ...c, id: c.user_id }, 'av-s')}<div><p class="meta">${ui.byline(c, c.created, 0)}</p><p class="say">${clip(mdText(c.body), 240)}</p><p class="meta"><a href="${c.url}#yorum-${c.id}">${c.t}</a></p>${reply(ctx, { kind: c.kind, id: c.ref_id, parent: c.id, ph: `${c.name} için yanıtın…`, url: `${c.url}#yorum-${c.id}` })}</div></li>`)}</ul></section>`;
}

export function homework(ctx, v) {
  if (!v) return '';
  const n = val("SELECT COUNT(DISTINCT user_id) FROM comments WHERE kind='video' AND ref_id=? AND hidden=0 AND parent_id IS NULL", v.id), url = `/video/${v.slug}`;
  return h`<section class="hw"><div class="wrap hw-g"><div><h2>Haftanın ödevi</h2><p class="hw-q">${v.homework}</p><p class="hw-n">${n ? `${num(n)} kişi yazdı` : 'İlk yazan sen ol'} · <a href="${url}#yorumlar">${v.title}</a></p></div>${ctx.user ? reply(ctx, { kind: 'video', id: v.id, label: 'Ödevimi paylaş', ph: 'Ne denedin, ne oldu?', open: true }) : h`<a class="btn btn-k" href="${join(`${url}#yorumlar`)}">Ödevini yaz</a>`}</div></section>`;
}

/** Yalnızca gerçek kişilerin izin verdiği, onaylanmış cümleler. */
export function references(ctx) {
  const list = all("SELECT r.*,u.username,u.avatar FROM refs r LEFT JOIN users u ON u.id=r.user_id WHERE r.status='yayinda' ORDER BY r.created DESC LIMIT 9");
  const mine = ctx.user && get('SELECT 1 FROM refs WHERE user_id=?', ctx.user.id);
  return h`<section class="refs" id="referanslar"><div class="wrap sec"><div class="sec-h"><h2>Referanslarımız</h2><p>Zaman Rehberi ile çalışanların kendi cümleleri.</p></div>
${list.length ? h`<ul class="ref-g">${list.map((r) => h`<li><p class="ref-t">${r.body}</p><p class="ref-w">${ui.avatar({ id: r.user_id || r.id, name: r.name, avatar: r.avatar || '' }, 'av-s')}<span><b>${r.username ? h`<a href="/uye/${r.username}">${r.name}</a>` : r.name}</b>${r.detail ? h`<small>${r.detail}</small>` : ''}</span></p></li>`)}</ul>` : ''}
<div class="ref-a"><p><b>${list.length ? 'Sende ne değişti?' : 'İlk cümle senin olabilir.'}</b> Zamanını yönetmeye başladıktan sonra değişen bir şeyi birkaç cümleyle anlat. Onaylanınca burada adınla görünür.</p><a class="btn btn-y" href="${ctx.user ? '/referans' : join('/referans')}">${mine ? 'Cümlemi düzenle' : 'Deneyimimi yaz'}</a></div></div></section>`;
}
