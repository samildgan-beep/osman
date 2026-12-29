// Sayfa çatısı ve ortak bileşenler.
import { h, raw, ago, dayKey, DAY, fmt, num, clip, clock, minutesToRead, esc } from './core.js';
import { all, get, set, val } from './db.js';
import { mdLite, mdText } from './md.js';
import { asset, unread } from './http.js';

const I = {
  search: '<circle cx="11" cy="11" r="6.5"/><path d="m16 16 4.5 4.5"/>', bell: '<path d="M6 16V11a6 6 0 0 1 12 0v5l1.5 2h-15zM10 20.5h4"/>',
  heart: '<path d="M12 20S4 15 4 9.3A4.3 4.3 0 0 1 12 7a4.3 4.3 0 0 1 8 2.3C20 15 12 20 12 20z"/>', talk: '<path d="M4 5h16v11H10l-5 4v-4H4z"/>',
  save: '<path d="M7 4h10v16l-5-4-5 4z"/>', play: '<path d="M8 5.5v13l11-6.500z" fill="currentColor" stroke="none"/>', menu: '<path d="M4 7h16M4 12h16M4 17h16"/>',
  flag: '<path d="M6 21V4h11l-2 4 2 4H6"/>', pin: '<path d="M9 4h6l-1 6 3 3H7l3-3zM12 13v7"/>', lock: '<path d="M6 11h12v9H6zM8.500 11V8a3.500 3.500 0 0 1 7 0v3"/>',
  timer: '<circle cx="12" cy="13" r="7.500"/><path d="M12 13V9M9.500 2.500h5"/>', cal: '<path d="M4 6h16v14H4zM4 10.500h16M8 3.500V7M16 3.500V7"/>', check: '<path d="m5 12.500 4.500 4.500L19 7.500"/>',
  home: '<path d="M4 11 12 4l8 7v9h-5v-5H9v5H4z"/>', video: '<rect x="3.500" y="5.500" width="17" height="13" rx="2"/><path d="m10.500 9.500 4 2.500-4 2.500z" fill="currentColor"/>', user: '<circle cx="12" cy="8.500" r="4"/><path d="M4.500 20c1-4 4-5.500 7.500-5.500s6.500 1.500 7.500 5.500"/>',
  image: '<path d="M4 5h16v14H4zM4 16l5-5 4 4 2.500-2.500L20 17"/><circle cx="15.500" cy="9" r="1.300"/>', poll: '<path d="M5 20V11M12 20V5M19 20v-6"/>', share: '<path d="M12 15V4m-4 4 4-4 4 4M5 12v8h14v-8"/>', arrow: '<path d="M5 12h14m-6-6 6 6-6 6"/>', book: '<path d="M5 4h11a3 3 0 0 1 3 3v13H8a3 3 0 0 1-3-3zM5 17a3 3 0 0 1 3-3h11"/>', gear: '<path d="M4 7h10M18 7h2M4 17h2M10 17h10"/><circle cx="16" cy="7" r="2"/><circle cx="8" cy="17" r="2"/>',
};
export const icon = (n) => raw(`<svg class="i" viewBox="0 0 24 24" aria-hidden="true">${I[n] || ''}</svg>`);

export const mark = raw(`<svg class="mark" viewBox="0 0 40 40" aria-hidden="true"><circle cx="20" cy="20" r="20" fill="#6d28d9"/><circle cx="20" cy="20" r="15.500" fill="none" stroke="#c026d3" stroke-width="5" stroke-dasharray="1.500 1.100"/><circle cx="20" cy="20" r="11" fill="#0d0418"/><path d="M20 20 11 14.500M20 20 32 9.500" stroke="#f4ee2a" stroke-width="2.600" stroke-linecap="round"/><circle cx="20" cy="20" r="2.200" fill="#0d0418" stroke="#f4ee2a" stroke-width="1.600"/></svg>`);

// ---- seviyeler ----
const LV = [[0, 'Meraklı'], [5, 'Gözlemci'], [20, 'İz Sürücü'], [60, 'Dedektif Adayı'], [150, 'Dedektif'], [400, 'Kıdemli Dedektif'], [1000, 'Müfettiş'], [2500, 'Başmüfettiş'], [6000, 'Zaman Ustası']];
export const LEVELS = LV.map(([min, name], i) => ({ n: i + 1, min, name }));
export const levelOf = (pts) => { const l = LEVELS.findLast((x) => (pts || 0) >= x.min); return { ...l, next: LEVELS[l.n] || null }; };
export const PTS = '(SELECT COALESCE(SUM(amount),0) FROM points WHERE user_id=u.id) pts';
export const pointsOf = (id) => val('SELECT COALESCE(SUM(amount),0) FROM points WHERE user_id=?', id);

const HUE = [['#6d28d9', '#fff'], ['#be1a8b', '#fff'], ['#1f3fbf', '#fff'], ['#0b7285', '#fff'], ['#9a3412', '#fff'], ['#f4ee2a', '#190a30']];
export const avatar = (u, cls = '') => {
  if (u.avatar) return h`<img class="av ${cls}" src="${u.avatar}" alt="" loading="lazy">`;
  const [bg, fg] = HUE[(u.id || 0) % HUE.length];
  const ini = String(u.name || '?').trim().split(/\s+/).map((w) => [...w][0]).slice(0, 2).join('').toLocaleUpperCase('tr-TR');
  return h`<span class="av ${cls}" style="background:${bg};color:${fg}" aria-hidden="true">${ini}</span>`;
};
export const roleTag = (r) => (r === 'admin' ? h`<span class="tag tag-y">Yönetici</span>` : r === 'mod' ? h`<span class="tag">Moderatör</span>` : '');
export const byline = (u, when, edited) => h`<a class="who" href="/uye/${u.username}">${u.name}</a> ${roleTag(u.role)} <span class="lvl" title="Seviye ${levelOf(u.pts).n}: ${levelOf(u.pts).name}">${levelOf(u.pts).name}</span> <time datetime="${new Date(when).toISOString()}">${ago(when)}</time>${edited ? ' · düzenlendi' : ''}`;

const NAV = [['/topluluk', 'Topluluk'], ['/videolar', 'Videolar'], ['/yazilar', 'Yazılar'], ['/takvim', 'Takvim'], ['/siralama', 'Sıralama'], ['/odak', 'Odak'], ['/oyun', 'Oyun']];

/** Uygulama olarak kurulabilmesi için her sayfanın başında duranlar. */
export const pwaHead = (name) => h`<link rel="manifest" href="/site.webmanifest"><link rel="apple-touch-icon" href="/apple-touch-icon.png"><meta name="apple-mobile-web-app-title" content="${name}"><script src="${asset('pwa.js')}" defer></script>`;

export function layout(ctx, o, body) {
  const u = ctx.user, name = set('site_name'), n = unread(u);
  const title = o.title ? `${o.title} · ${name}` : `${name} · ${set('headline')}`;
  const desc = clip(o.desc || set('tagline'), 160);
  const image = o.image ? (o.image.startsWith('/') ? ctx.origin + o.image : o.image) : ctx.origin + '/s/paylasim.png';
  const cur = (href) => (ctx.path === href || ctx.path.startsWith(href + '/') || o.active === href ? raw(' aria-current="page"') : '');
  const off = ctx.cevrimdisi, notice = off ? '' : set('announcement');
  return String(h`<html lang="tr"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1,viewport-fit=cover">
<title>${title}</title><meta name="description" content="${desc}">${o.noindex || ctx.path.startsWith('/panel') ? raw('<meta name="robots" content="noindex">') : h`<link rel="canonical" href="${ctx.origin + ctx.path}">`}
<meta property="og:site_name" content="${name}"><meta property="og:title" content="${o.title || name}"><meta property="og:description" content="${desc}"><meta property="og:image" content="${image}"><meta property="og:type" content="${o.type || 'website'}"><meta property="og:locale" content="tr_TR"><meta name="twitter:card" content="summary_large_image">
<meta name="theme-color" content="#1d0b3d"><link rel="icon" href="${asset('ikon.svg')}" type="image/svg+xml">${pwaHead(name)}<link rel="alternate" type="application/rss+xml" title="${name}" href="/rss.xml">
<link rel="preconnect" href="https://fonts.googleapis.com"><link rel="preconnect" href="https://fonts.gstatic.com" crossorigin><link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Archivo:wdth,wght@112,600..900&family=Inter:wght@400..700&display=swap">
<link rel="stylesheet" href="${asset('site.css')}"><script src="${asset('app.js')}" defer></script>${(o.scripts || []).map((s) => h`<script src="${asset(s)}" defer></script>`)}
${o.ld ? raw(`<script type="application/ld+json">${JSON.stringify(o.ld).replace(/</g, '\\u003c')}</script>`) : ''}</head>
<body class="${o.cls || ''}"${off ? raw(' data-cevrimdisi="1"') : ''}><a class="skip" href="#icerik">İçeriğe geç</a>
<header class="top"><div class="bar"><a class="brand" href="/">${mark}<span>${name}</span></a>
<nav class="nav" aria-label="Ana menü">${NAV.map(([href, t]) => h`<a href="${href}"${cur(href)}>${t}</a>`)}</nav>
<div class="acts"><details class="menu burger"><summary class="ib" aria-label="Menü">${icon('menu')}</summary><div class="pop">${[...NAV, ['/uyeler', 'Üyeler'], ['/haftalar', '4.000 hafta'], ['/uygulama', 'Telefonuna kur'], ['/sayfa/hakkinda', 'Hakkında'], ['/ara', 'Ara']].map(([href, t]) => h`<a href="${href}"${cur(href)}>${t}</a>`)}</div></details>${off ? '' : h`<a class="ib" href="/ara" aria-label="Ara">${icon('search')}</a>`}
${off ? '' : u ? h`<a class="ib" href="/bildirimler" aria-label="Bildirimler${n ? `, ${n} okunmamış` : ''}">${icon('bell')}${n ? h`<b class="dot">${n > 99 ? '99+' : n}</b>` : ''}</a>
<details class="menu"><summary aria-label="Hesap menüsü">${avatar(u, 'av-s')}</summary><div class="pop"><p><strong>${u.name}</strong><br>@${u.username}</p><a href="/uye/${u.username}">Profilim</a><a href="/kaydettiklerim">Kaydettiklerim</a><a href="/haftalar">4.000 hafta</a><a href="/ayarlar">Ayarlar</a>${u.staff ? h`<a class="strong" href="/panel">Yönetim paneli</a>` : ''}<form method="post" action="/cikis"><button>Çıkış yap</button></form></div></details>`
    : h`<a class="lnk" href="/giris">Giriş yap</a><a class="btn btn-y" href="/kayit">Katıl</a>`}</div></div></header>
${off ? h`<p class="notice" id="baglanti" role="status">Çevrimdışısın.</p>` : ''}${notice ? h`<p class="notice">${notice}</p>` : ''}${u?.staff && ctx.path.startsWith('/panel') ? panelNav(ctx) : ''}
<main id="icerik">${body}</main>
<footer class="foot"><div class="wrap"><div class="foot-a"><a class="brand" href="/">${mark}<span>${name}</span></a><p>Amaç daha çok iş değil, zamanına sahip çıkmak.</p></div>
<nav aria-label="Alt menü"><div><h2>Keşfet</h2><a href="/videolar">Videolar</a><a href="/yazilar">Yazılar</a><a href="/odak">Odak sayacı</a><a href="/haftalar">4.000 hafta</a><a href="/oyun">Bekle ve Gör</a><a href="/uygulama">Telefonuna kur</a></div><div><h2>Topluluk</h2><a href="/topluluk">Gönderiler</a><a href="/uyeler">Üyeler</a><a href="/takvim">Takvim</a><a href="/siralama">Sıralama</a></div><div><h2>Kanal</h2>${set('youtube') ? h`<a href="${set('youtube')}" rel="me noopener" target="_blank">YouTube</a>` : ''}${set('instagram') ? h`<a href="${set('instagram')}" rel="me noopener" target="_blank">Instagram</a>` : ''}${set('contact') ? h`<a href="mailto:${set('contact')}">E-posta</a>` : ''}<a href="/rss.xml">RSS</a></div><div><h2>Site</h2>${all('SELECT slug,title FROM pages ORDER BY rowid').map((p) => h`<a href="/sayfa/${p.slug}">${p.title}</a>`)}</div></nav></div></footer>
<nav class="tabs" aria-label="Hızlı menü">${[['/', 'Ana sayfa', 'home'], ['/topluluk', 'Topluluk', 'talk'], ['/videolar', 'Videolar', 'video'], ['/yazilar', 'Yazılar', 'book'], ['/odak', 'Odak', 'timer']].map(([href, t, ic]) => h`<a href="${href}"${href === '/' ? (ctx.path === '/' ? raw(' aria-current="page"') : '') : cur(href)}>${icon(ic)}${t}</a>`)}</nav>
<div class="toast" role="status" aria-live="polite">${ctx.flash}</div></body></html>`);
}

function panelNav(ctx) {
  const open = val('SELECT COUNT(*) FROM reports WHERE done=0'), wait = val("SELECT COUNT(*) FROM users WHERE status='bekliyor'"), refs = val("SELECT COUNT(*) FROM refs WHERE status='bekliyor'");
  const L = [['/panel', 'Özet'], ['/panel/videolar', 'Videolar'], ['/panel/yazilar', 'Yazılar'], ['/panel/etkinlikler', 'Etkinlikler'], ['/panel/referanslar', 'Referanslar', refs], ['/panel/sozler', 'Sözler'], ['/panel/bildirimler', 'Şikâyetler', open]];
  if (ctx.user.admin) L.push(['/panel/uyeler', 'Üyeler', wait], ['/panel/kategoriler', 'Kategoriler'], ['/panel/sayfalar', 'Sayfalar'], ['/panel/ayarlar', 'Ayarlar']);
  return h`<nav class="pnav" aria-label="Yönetim menüsü"><div>${L.map(([href, t, n]) => h`<a href="${href}"${ctx.path === href || (href !== '/panel' && ctx.path.startsWith(href)) ? raw(' aria-current="page"') : ''}>${t}${n ? h` <b class="dot">${n}</b>` : ''}</a>`)}</div></nav>`;
}

// ---- özlü sözler: her yer için günde bir söz ----
export const PLACES = [['ana', 'Ana sayfa'], ['yazilar', 'Yazılar listesi'], ['yazi', 'Yazı sonu'], ['video', 'Video sayfası'], ['topluluk', 'Topluluk'], ['odak', 'Odak sayacı'], ['haftalar', '4.000 hafta'], ['takvim', 'Takvim'], ['kapali', 'Gösterme']];
export function quote(place, cls = '', salt = 0) {
  const list = all('SELECT * FROM quotes WHERE place=? ORDER BY id', place);
  if (!list.length) return '';
  const q = list[(Date.parse(dayKey()) / DAY + salt) % list.length];
  return h`<figure class="qt ${cls}"><blockquote>${q.text}</blockquote>${q.who ? h`<figcaption><b>${q.who}</b>${q.source ? h`<span>${q.source}</span>` : ''}</figcaption>` : ''}</figure>`;
}

// ---- kartlar ----
export const thumb = (yt, big) => `https://i.ytimg.com/vi/${yt}/${big ? 'maxresdefault' : 'mqdefault'}.jpg`;
export const player = (yt, title, short) => h`<div class="player${short ? ' player-v' : ''}" data-yt="${yt}"><a href="https://www.youtube.com/watch?v=${yt}" target="_blank" rel="noopener"><img src="${short ? `https://i.ytimg.com/vi/${yt}/oardefault.jpg` : thumb(yt, true)}" data-fallback="https://i.ytimg.com/vi/${yt}/hqdefault.jpg" alt=""><span class="pbtn">${icon('play')}<span>Oynat<span class="sr">: ${title}</span></span></span></a></div>`;

export const videoCard = (v) => h`<a class="vcard" href="/video/${v.slug}"><span class="pic"><img src="${thumb(v.yt)}" alt="" loading="lazy" width="320" height="180">${v.seconds ? h`<span class="len">${clock(v.seconds)}</span>` : ''}${v.seen ? h`<span class="seen">${icon('check')} İzledin</span>` : ''}</span><strong>${v.number ? `Dosya ${v.number}: ` : ''}${v.title}</strong><span class="meta">${fmt('date', v.published_at)}</span></a>`;
export const shortCard = (v) => h`<a class="scard" href="/video/${v.slug}"><span class="pic"><img src="https://i.ytimg.com/vi/${v.yt}/oardefault.jpg" data-fallback="https://i.ytimg.com/vi/${v.yt}/hqdefault.jpg" alt="" loading="lazy" width="270" height="480"></span><strong>${v.title}</strong></a>`;
export const articleCard = (a, big) => h`<a class="acard${big ? ' acard-l' : ''}" href="/yazi/${a.slug}">${a.cover ? h`<span class="pic"><img src="${a.cover}" alt="" loading="lazy" width="640" height="360"></span>` : ''}<span class="acard-t"><span class="meta">${a.category}${a.category ? ' · ' : ''}${minutesToRead(a.body)} dk okuma</span><strong>${a.title}</strong><span class="ex">${a.excerpt || clip(mdText(a.body), 150)}</span></span></a>`;

export const likeBtn = (ctx, kind, id, n, mine) => h`<form class="like" method="post" action="/begen" data-ajax="like"><input type="hidden" name="kind" value="${kind}"><input type="hidden" name="id" value="${id}"><input type="hidden" name="next" value="${ctx.path}"><button class="act" aria-pressed="${mine ? 'true' : 'false'}" aria-label="Beğen">${icon('heart')}<span data-n>${num(n)}</span></button></form>`;
export const saveBtn = (ctx, kind, id) => {
  const on = ctx.user && get('SELECT 1 FROM saves WHERE kind=? AND ref_id=? AND user_id=?', kind, id, ctx.user.id);
  return h`<form class="like" method="post" action="/kaydet" data-ajax="save"><input type="hidden" name="kind" value="${kind}"><input type="hidden" name="id" value="${id}"><input type="hidden" name="next" value="${ctx.path}"><button class="act" aria-pressed="${on ? 'true' : 'false'}">${icon('save')}<span data-t>${on ? 'Kaydedildi' : 'Kaydet'}</span></button></form>`;
};
export const shareBtn = (title) => h`<button class="act" type="button" data-share="${title}">${icon('share')}Paylaş</button>`;
export const reportBox = (ctx, kind, id) => h`<details class="inl"><summary class="act" aria-label="Bildir">${icon('flag')}</summary><form method="post" action="/bildir" class="pop"><input type="hidden" name="kind" value="${kind}"><input type="hidden" name="id" value="${id}"><input type="hidden" name="next" value="${ctx.path}"><label>Neden bildiriyorsun?<select name="reason"><option>Reklam ya da spam</option><option>Hakaret veya taciz</option><option>Kişisel bilgi paylaşımı</option><option>Yanlış ya da zararlı bilgi</option><option>Diğer</option></select></label><button class="btn">Yöneticilere bildir</button></form></details>`;

export const postRow = (p) => {
  const x = p.yt ? thumb(p.yt) : p.image;
  return h`<article class="post${p.pinned ? ' post-p' : ''}"><a href="/uye/${p.username}" tabindex="-1" aria-hidden="true">${avatar({ ...p, id: p.user_id })}</a><div class="post-b"><p class="meta">${byline(p, p.created, p.edited)}${p.cat ? h` · <a href="/topluluk?kategori=${p.cat_slug}">${p.cat}</a>` : ''}</p>
<h3><a class="cover" href="/topluluk/${p.id}">${p.pinned ? icon('pin') : ''}${p.locked ? icon('lock') : ''}${p.title}</a></h3><p class="ex">${clip(mdText(p.body), 190)}</p><p class="stats"><span>${icon('heart')}${num(p.likes)}</span><span>${icon('talk')}${num(p.replies)}</span>${p.poll ? h`<span>${icon('poll')}Anket</span>` : ''}${p.active > p.created ? h`<span class="last">Son yanıt ${ago(p.active)}</span>` : ''}</p></div>${x ? h`<img class="post-x" src="${x}" alt="" loading="lazy">` : ''}</article>`;
};
export const POST_SQL = `SELECT p.*,u.name,u.username,u.avatar,u.role,${PTS},c.name cat,c.slug cat_slug,
  (SELECT COUNT(*) FROM likes WHERE kind='gonderi' AND ref_id=p.id) likes,
  (SELECT COUNT(*) FROM comments WHERE kind='gonderi' AND ref_id=p.id AND hidden=0) replies,
  EXISTS(SELECT 1 FROM poll_opts WHERE post_id=p.id) poll
  FROM posts p JOIN users u ON u.id=p.user_id LEFT JOIN cats c ON c.id=p.cat_id`;

export function comments(ctx, kind, id, o = {}) {
  const me = ctx.user;
  const list = all(`SELECT c.*,u.name,u.username,u.avatar,u.role,${PTS},
    (SELECT COUNT(*) FROM likes WHERE kind='yorum' AND ref_id=c.id) likes,
    EXISTS(SELECT 1 FROM likes WHERE kind='yorum' AND ref_id=c.id AND user_id=?) mine
    FROM comments c JOIN users u ON u.id=c.user_id WHERE c.kind=? AND c.ref_id=? ORDER BY c.created`, me?.id ?? 0, kind, id);
  const kids = Map.groupBy(list, (c) => c.parent_id ?? 0);
  const roots = kids.get(0) || [];
  const showAll = ctx.q.has('yorumlar') || roots.length <= 60;
  const shown = list.filter((c) => !c.hidden).length;
  const form = (parent, label, ph) => h`<form method="post" action="/yorum" class="cform"><input type="hidden" name="kind" value="${kind}"><input type="hidden" name="id" value="${id}">${parent ? h`<input type="hidden" name="parent" value="${parent}">` : ''}<label class="sr" for="y${parent || 0}">${label}</label><textarea id="y${parent || 0}" name="body" rows="${parent ? 2 : 3}" maxlength="5000" required placeholder="${ph}" data-grow></textarea><button class="btn">${label}</button></form>`;
  const one = (c, child) => h`<li id="yorum-${c.id}" class="cm">${avatar({ ...c, id: c.user_id }, 'av-s')}<div>${c.hidden && !me?.staff ? h`<p class="meta">Bu yorum yöneticiler tarafından gizlendi.</p>` : h`<p class="meta">${byline(c, c.created, c.edited)}${c.hidden ? h` <span class="tag">Gizli</span>` : ''}</p><div class="md">${mdLite(c.body)}</div>
<div class="cacts">${likeBtn(ctx, 'yorum', c.id, c.likes, c.mine)}${me && !o.locked && !child ? h`<details class="inl wide"><summary class="act">Yanıtla</summary>${form(c.id, 'Yanıtla', `${c.name} için yanıtın…`)}</details>` : ''}${me && (me.id === c.user_id || me.staff) ? h`${me.id === c.user_id ? h`<details class="inl wide"><summary class="act">Düzenle</summary><form method="post" action="/yorum/${c.id}/duzenle" class="cform"><label class="sr" for="d${c.id}">Yorumu düzenle</label><textarea id="d${c.id}" name="body" rows="3" maxlength="5000" required data-grow>${c.body}</textarea><button class="btn">Değişikliği kaydet</button></form></details>` : ''}<form method="post" action="/yorum/${c.id}/sil" data-confirm="Yorum ve altındaki yanıtlar kalıcı olarak silinsin mi?"><button class="act">Sil</button></form>${me.staff && me.id !== c.user_id ? h`<form method="post" action="/yorum/${c.id}/gizle"><button class="act">${c.hidden ? 'Göster' : 'Gizle'}</button></form>` : ''}` : ''}${me && me.id !== c.user_id ? reportBox(ctx, 'yorum', c.id) : ''}</div>`}
${(kids.get(c.id) || []).length ? h`<ul class="cms">${kids.get(c.id).map((k) => one(k, true))}</ul>` : ''}</div></li>`;
  return h`<section class="comments" id="yorumlar"><h2>${o.title || 'Yorumlar'} <span class="count">${num(shown)}</span></h2>
${o.locked ? h`<p class="quiet">${icon('lock')} Bu gönderi yeni yanıtlara kapatıldı.</p>` : me ? form(0, o.cta || 'Yorum yap', o.ph || 'Ne düşünüyorsun?') : h`<p class="gate"><span>${o.gate || 'Yorum yazmak için üye ol. Bir dakikadan kısa sürer.'}</span><a class="btn btn-y" href="/kayit?next=${encodeURIComponent(ctx.path)}">Katıl</a><a class="lnk" href="/giris?next=${encodeURIComponent(ctx.path)}">Giriş yap</a></p>`}
${roots.length ? h`<ul class="cms">${(showAll ? roots : roots.slice(-60)).map((c) => one(c))}</ul>${showAll ? '' : h`<p><a href="?yorumlar=hepsi#yorumlar">Tüm yorumları göster (${num(shown)})</a></p>`}` : h`<p class="quiet">${o.empty || 'Henüz yorum yok. İlkini sen yaz.'}</p>`}</section>`;
}

export const pager = (ctx, total, per) => {
  const pages = Math.ceil(total / per), cur = ctx.pageNo();
  if (pages < 2) return '';
  const link = (n, t) => { const q = new URLSearchParams(ctx.q); q.set('sayfa', n); return h`<a class="btn btn-o" href="?${q}">${t}</a>`; };
  return h`<nav class="pager" aria-label="Sayfalar">${cur > 1 ? link(cur - 1, 'Daha yeni') : h`<span></span>`}<span>${cur} / ${pages}</span>${cur < pages ? link(cur + 1, 'Daha eski') : h`<span></span>`}</nav>`;
};
export const empty = (title, text, action) => h`<div class="empty"><h2>${title}</h2><p>${text}</p>${action || ''}</div>`;
// Metin düzenleyicinin düğmeleri etiketin içinde kalmasın: etikete tıklamak ilk düğmeye basardı.
export const field = (label, name, value = '', o = {}) => o.md ? h`<div class="f"><span><label for="f-${name}">${label}</label></span><textarea id="f-${name}" name="${name}" rows="${o.rows}" data-md${o.required ? raw(' required') : ''}${o.max ? raw(` maxlength="${o.max}"`) : ''} placeholder="${o.ph || ''}">${value}</textarea>${o.hint ? h`<small>${o.hint}</small>` : ''}</div>` : h`<label class="f"${o.wide ? raw(' data-wide') : ''}><span>${label}</span>${o.options ? h`<select name="${name}">${o.options.map(([v, t]) => h`<option value="${v}"${String(v) === String(value ?? '') ? raw(' selected') : ''}>${t}</option>`)}</select>` : o.rows ? h`<textarea name="${name}" rows="${o.rows}"${o.required ? raw(' required') : ''}${o.max ? raw(` maxlength="${o.max}"`) : ''} placeholder="${o.ph || ''}">${value}</textarea>` : h`<input name="${name}" type="${o.type || 'text'}" value="${o.type === 'password' || o.type === 'file' ? '' : value}"${o.required ? raw(' required') : ''}${o.max ? raw(` maxlength="${o.max}"`) : ''}${o.min ? raw(` minlength="${o.min}"`) : ''}${o.pattern ? raw(` pattern="${esc(o.pattern)}"`) : ''}${o.auto ? raw(` autocomplete="${o.auto}"`) : ''}${o.accept ? raw(` accept="${o.accept}"`) : ''} placeholder="${o.ph || ''}">`}${o.hint ? h`<small>${o.hint}</small>` : ''}</label>`;
export const errorBox = (e) => (e ? h`<p class="err" role="alert">${e}</p>` : '');
