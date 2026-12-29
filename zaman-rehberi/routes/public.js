// Herkese açık sayfalar: ana sayfa, videolar, yazılar, takvim, arama, RSS, site haritası.
import { GET, POST, asset } from '../lib/http.js';
import { all, get, run, set, val } from '../lib/db.js';
import { h, raw, esc, HttpError, fmt, num, clip, fold, minutesToRead, mins, weekStart, HOUR } from '../lib/core.js';
import { mdRich, mdLite, mdText } from '../lib/md.js';
import * as ui from '../lib/ui.js';
import { hub, game, talk, homework, references, canRead as canReadCommunity } from '../lib/home.js';

const { layout, icon } = ui;
const LIVE = "status='yayinda' AND published_at<=?";

const videos = (ctx, where, ...a) => all(`SELECT v.*, EXISTS(SELECT 1 FROM watched w WHERE w.video_id=v.id AND w.user_id=?) seen FROM videos v WHERE ${where}`, ctx.user?.id ?? 0, ...a);

function board(ctx) {
  const rows = videos(ctx, 'number IS NOT NULL AND status<>\'taslak\' ORDER BY number');
  if (!rows.length) return '';
  const now = Date.now();
  const stages = all('SELECT * FROM stages ORDER BY pos').map((s) => ({ ...s, v: rows.filter((r) => r.stage_id === s.id) })).filter((s) => s.v.length);
  const live = (v) => v.status === 'yayinda' && v.published_at <= now;
  const next = rows.find((v) => !live(v));
  return h`<ol class="board">${stages.map((s) => h`<li><h3>${s.name}</h3><ol>${s.v.map((v) => live(v)
    ? h`<li class="on"><a href="/video/${v.slug}"><b>${v.number}</b><span>${v.title}</span>${v.seen ? icon('check') : icon('play')}</a></li>`
    : h`<li${v === next ? raw(' class="next"') : ''}><b>${v.number}</b><span>${v.title}${v === next ? h` <em>Sırada</em>` : ''}</span></li>`)}</ol></li>`)}</ol>`;
}

GET('/', (ctx) => {
  const now = Date.now(), u = ctx.user;
  const last = videos(ctx, `${LIVE} AND kind='uzun' ORDER BY published_at DESC LIMIT 1`, now)[0];
  const hw = videos(ctx, `${LIVE} AND homework<>'' ORDER BY published_at DESC LIMIT 1`, now)[0];
  const arts = all(`SELECT * FROM articles WHERE ${LIVE} ORDER BY published_at DESC LIMIT 5`, now);
  const shorts = videos(ctx, `${LIVE} AND kind='short' ORDER BY published_at DESC LIMIT 8`, now);
  let hello = '';
  if (u) {
    const total = val(`SELECT COUNT(*) FROM videos WHERE ${LIVE} AND number IS NOT NULL`, now);
    const seen = val(`SELECT COUNT(*) FROM watched w JOIN videos v ON v.id=w.video_id WHERE w.user_id=? AND v.number IS NOT NULL AND v.${LIVE.replace('AND ', 'AND v.')}`, u.id, now);
    const week = val('SELECT COALESCE(SUM(minutes),0) FROM focus WHERE user_id=? AND created>=?', u.id, weekStart());
    const pts = ui.pointsOf(u.id), l = ui.levelOf(pts);
    hello = h`<dl class="mine"><div><dt>Seride izlediğin</dt><dd>${seen} / ${total}</dd></div><div><dt>Bu hafta odak</dt><dd>${mins(week)}</dd></div><div><dt>${l.next ? `${l.next.name} için` : 'Puanın'}</dt><dd>${l.next ? `${num(l.next.min - pts)} puan` : num(pts)}</dd></div></dl>`;
  }
  const top = hub(ctx);
  ctx.html(layout(ctx, { scripts: ['iris.js'], cls: 'home', ld: { '@context': 'https://schema.org', '@type': 'WebSite', name: set('site_name'), url: ctx.origin, inLanguage: 'tr', potentialAction: { '@type': 'SearchAction', target: ctx.origin + '/ara?q={q}', 'query-input': 'required name=q' } } }, h`
<section class="hero"><div class="hero-t">${u ? h`<h1>Merhaba ${u.name.split(' ')[0]}, bugün zamanın nereye gidiyor?</h1>${hello}` : h`<h1>${set('headline')}</h1><p class="lead">${set('tagline')}</p>`}</div>
<div class="iris"><canvas id="iris" width="900" height="900" role="img" aria-label="İbreleri şu anki saati gösteren mor bir göz"></canvas></div></section>
${top.html}${game(ctx)}${talk(ctx, top.shown)}${homework(ctx, hw)}
${last ? h`<section class="wrap latest"><div><h2>Son video</h2>${ui.player(last.yt, last.title)}</div><div class="latest-t"><p class="meta">${last.number ? `Zaman Serisi, dosya ${last.number} · ` : ''}${fmt('date', last.published_at)}</p><h3><a href="/video/${last.slug}">${last.title}</a></h3><p>${last.summary}</p><p><a class="more" href="/videolar">Bütün videolar ${icon('arrow')}</a></p></div></section>` : ''}
${ui.quote('ana', 'qt-l')}
<section class="wrap sec"><div class="sec-h"><h2>Zaman Serisi: 15 dosya</h2><p>Zamanın ne olduğundan başlayıp gelecek haftana kadar uzanan yol.</p></div>${board(ctx)}</section>
${arts.length ? h`<section class="wrap sec"><div class="sec-h"><h2>Yazılar</h2><a class="more" href="/yazilar">Tümü ${icon('arrow')}</a></div><div class="mag">${arts.map((a, i) => ui.articleCard(a, i === 0))}</div></section>` : ''}
${shorts.length ? h`<section class="dark"><div class="wrap sec"><div class="sec-h"><h2>Bir dakikalık fikirler</h2><a class="more" href="/videolar?tur=kisa">Tümü ${icon('arrow')}</a></div><div class="rail">${shorts.map(ui.shortCard)}</div></div></section>` : ''}
${references(ctx)}`));
});

GET('/videolar', (ctx) => {
  const now = Date.now(), t = ctx.q.get('tur');
  const tab = ['seri', 'diger', 'kisa'].includes(t) ? t : 'seri';
  const list = videos(ctx, `${LIVE} AND ${tab === 'kisa' ? "kind='short'" : tab === 'seri' ? 'number IS NOT NULL' : "kind='uzun' AND number IS NULL"} ORDER BY published_at DESC`, now);
  ctx.html(layout(ctx, { title: 'Videolar', desc: 'Zaman Serisi, diğer videolar ve bir dakikalık fikirler.' }, h`<div class="wrap page"><h1>Videolar</h1>
<nav class="chips" aria-label="Video türü">${[['seri', 'Zaman Serisi'], ['diger', 'Diğer videolar'], ['kisa', 'Kısa videolar']].map(([k, n]) => h`<a href="/videolar?tur=${k}"${k === tab ? raw(' aria-current="true"') : ''}>${n}</a>`)}</nav>
${list.length ? h`<div class="${tab === 'kisa' ? 'sgrid' : 'vgrid'}">${list.map(tab === 'kisa' ? ui.shortCard : ui.videoCard)}</div>` : ui.empty('Burada henüz video yok', 'Yeni videolar yayınlandığında bu sayfada görünecek.')}
${tab === 'seri' ? h`<section class="sec"><div class="sec-h"><h2>Serinin haritası</h2></div>${board(ctx)}</section>` : ''}</div>`));
});

const likeInfo = (ctx, kind, id) => [val('SELECT COUNT(*) FROM likes WHERE kind=? AND ref_id=?', kind, id), !!ctx.user && !!get('SELECT 1 FROM likes WHERE kind=? AND ref_id=? AND user_id=?', kind, id, ctx.user.id)];

GET('/video/:slug', (ctx) => {
  const now = Date.now();
  const v = videos(ctx, 'slug=?', ctx.params.slug)[0];
  const live = v && v.status === 'yayinda' && v.published_at <= now;
  if (!v || !v.yt || (!live && !ctx.user?.staff)) throw new HttpError(404, 'Bu video bulunamadı ya da henüz yayında değil.');
  const [likes, mine] = likeInfo(ctx, 'video', v.id);
  const near = v.number ? [get(`SELECT * FROM videos WHERE number<? AND ${LIVE} ORDER BY number DESC LIMIT 1`, v.number, now), get(`SELECT * FROM videos WHERE number>? AND ${LIVE} ORDER BY number LIMIT 1`, v.number, now)] : [];
  const arts = all(`SELECT * FROM articles WHERE video_id=? AND ${LIVE}`, v.id, now);
  const more = videos(ctx, `${LIVE} AND kind=? AND id<>? ORDER BY published_at DESC LIMIT 4`, now, v.kind, v.id);
  ctx.html(layout(ctx, { title: v.title, desc: v.summary, image: ui.thumb(v.yt, true), active: '/videolar', type: 'video.other', noindex: !live,
    ld: { '@context': 'https://schema.org', '@type': 'VideoObject', name: v.title, description: v.summary || v.title, thumbnailUrl: ui.thumb(v.yt, true), uploadDate: new Date(v.published_at || v.created).toISOString(), embedUrl: `https://www.youtube-nocookie.com/embed/${v.yt}` } },
  h`<article class="watch${v.kind === 'short' ? ' watch-s' : ''}"><div class="stage">${ui.player(v.yt, v.title, v.kind === 'short')}</div><div class="wrap vbody"><div class="main">
${live ? '' : h`<p class="err">Bu video henüz yayında değil. Yalnızca yöneticiler görüyor.</p>`}<p class="meta">${v.number ? `Zaman Serisi, dosya ${v.number} · ` : ''}${fmt('date', v.published_at)}</p><h1>${v.title}</h1>${v.summary ? h`<p class="lead">${v.summary}</p>` : ''}
<div class="acts-row">${ui.likeBtn(ctx, 'video', v.id, likes, mine)}${ui.saveBtn(ctx, 'video', v.id)}${ui.shareBtn(v.title)}<form class="like" method="post" action="/izledim" data-ajax="seen"><input type="hidden" name="id" value="${v.id}"><button class="act" aria-pressed="${v.seen ? 'true' : 'false'}">${icon('check')}<span data-t>${v.seen ? 'İzledim' : 'İzledim olarak işaretle'}</span></button></form></div>
${v.body ? h`<div class="md prose">${mdRich(v.body)}</div>` : ''}${v.homework ? h`<div class="hwbox"><h2>Bu videonun ödevi</h2><p>${v.homework}</p></div>` : ''}
${near.some(Boolean) ? h`<nav class="near" aria-label="Seride gezin">${near[0] ? h`<a href="/video/${near[0].slug}"><small>Önceki dosya</small>${near[0].title}</a>` : h`<span></span>`}${near[1] ? h`<a href="/video/${near[1].slug}"><small>Sonraki dosya</small>${near[1].title}</a>` : ''}</nav>` : ''}
${ui.comments(ctx, 'video', v.id, v.homework ? { title: 'Ödevler ve yorumlar', cta: 'Paylaş', ph: 'Ödevde ne denedin, ne oldu?', gate: 'Ödevini yazmak için üye ol. Bir dakikadan kısa sürer.', empty: 'Henüz kimse ödevini yazmadı. İlk sen yaz.' } : {})}</div>
<aside class="side">${ui.quote('video', 'box', v.id)}${arts.length ? h`<div class="box"><h3>Bu videonun yazısı</h3>${arts.map((a) => ui.articleCard(a))}</div>` : ''}${more.length ? h`<div class="${v.kind === 'short' ? 'more-s' : 'more-v'}"><h3>Diğer videolar</h3>${more.map(v.kind === 'short' ? ui.shortCard : ui.videoCard)}</div>` : ''}</aside></div></article>`));
});

GET('/yazilar', (ctx) => {
  const now = Date.now(), per = 13, cat = ctx.q.get('kategori') || '';
  const cats = all(`SELECT category c, COUNT(*) n FROM articles WHERE ${LIVE} AND category<>'' GROUP BY category ORDER BY n DESC, c`, now);
  const w = `${LIVE}${cat ? ' AND category=?' : ''}`, a = cat ? [now, cat] : [now];
  const total = val(`SELECT COUNT(*) FROM articles WHERE ${w}`, ...a);
  const list = all(`SELECT * FROM articles WHERE ${w} ORDER BY published_at DESC LIMIT ${per} OFFSET ?`, ...a, (ctx.pageNo() - 1) * per);
  ctx.html(layout(ctx, { title: cat || 'Yazılar', desc: 'Zaman yönetimi, odak ve zaman algısı üzerine yazılar.' }, h`<div class="wrap page"><h1>Yazılar</h1>
<nav class="chips" aria-label="Kategoriler"><a href="/yazilar"${cat ? '' : raw(' aria-current="true"')}>Hepsi</a>${cats.map((c) => h`<a href="/yazilar?${new URLSearchParams({ kategori: c.c })}"${c.c === cat ? raw(' aria-current="true"') : ''}>${c.c}</a>`)}</nav>
${list.length ? h`<div class="agrid">${list.map((x, i) => ui.articleCard(x, i === 0 && ctx.pageNo() === 1))}</div>${ui.pager(ctx, total, per)}` : ui.empty('Bu başlıkta yazı yok', 'Başka bir kategori seçebilir ya da tüm yazılara dönebilirsin.', h`<a class="btn" href="/yazilar">Tüm yazılar</a>`)}${ui.quote('yazilar', 'qt-m')}</div>`));
});

const seenViews = new Map();
GET('/yazi/:slug', (ctx) => {
  const now = Date.now();
  const a = get('SELECT a.*,u.name an,u.username au,u.avatar aa FROM articles a LEFT JOIN users u ON u.id=a.author_id WHERE a.slug=?', ctx.params.slug);
  const live = a && a.status === 'yayinda' && a.published_at <= now;
  if (!a || (!live && !ctx.user?.staff)) throw new HttpError(404, 'Bu yazı bulunamadı ya da henüz yayında değil.');
  const key = `${a.id}|${ctx.ip}`;
  if (live && !(seenViews.get(key) > now - 6 * HOUR)) {
    if (seenViews.size > 20000) seenViews.clear();
    seenViews.set(key, now); run('UPDATE articles SET views=views+1 WHERE id=?', a.id);
  }
  const [likes, mine] = likeInfo(ctx, 'yazi', a.id);
  const v = a.video_id && get(`SELECT * FROM videos WHERE id=? AND ${LIVE}`, a.video_id, now);
  const more = all(`SELECT * FROM articles WHERE id<>? AND ${LIVE} ORDER BY category=? DESC, published_at DESC LIMIT 3`, a.id, now, a.category);
  const toc = [...a.body.matchAll(/^##\s+(.+)$/gm)].map((m) => mdText(m[1]));
  let i = 0;
  const body = raw(String(mdRich(a.body)).replace(/<h2>/g, () => `<h2 id="b${i++}">`));
  const author = a.an || set('site_name');
  ctx.html(layout(ctx, { title: a.title, desc: a.excerpt || mdText(a.body), type: 'article', active: '/yazilar', noindex: !live, image: a.cover && !a.cover.endsWith('.svg') ? a.cover : v ? ui.thumb(v.yt, true) : '',
    ld: { '@context': 'https://schema.org', '@type': 'BlogPosting', headline: a.title, description: a.excerpt, datePublished: new Date(a.published_at || a.created).toISOString(), dateModified: new Date(a.updated).toISOString(), author: { '@type': a.an ? 'Person' : 'Organization', name: author }, inLanguage: 'tr', mainEntityOfPage: ctx.origin + ctx.path } },
  h`<article><header class="ahead"><div class="wrap"><div><p class="meta">${a.category ? h`<a href="/yazilar?${new URLSearchParams({ kategori: a.category })}">${a.category}</a> · ` : ''}${minutesToRead(a.body)} dk okuma</p><h1>${a.title}</h1><p class="lead">${a.excerpt}</p><p class="meta">${a.au ? h`<a href="/uye/${a.au}">${author}</a>` : author} · ${fmt('date', a.published_at || a.created)}</p></div>${a.cover ? h`<img src="${a.cover}" alt="" width="640" height="360">` : ''}</div></header>
<div class="wrap abody">${toc.length > 2 ? h`<nav class="toc" aria-label="Bu yazıda"><h2>Bu yazıda</h2>${toc.map((t, n) => h`<a href="#b${n}">${t}</a>`)}</nav>` : h`<span></span>`}<div class="main">${live ? '' : h`<p class="err">Taslak ya da ileri tarihli yazı. Yalnızca yöneticiler görüyor.</p>`}<div class="md prose">${body}</div>${ui.quote('yazi', 'qt-m', a.id)}
<div class="acts-row">${ui.likeBtn(ctx, 'yazi', a.id, likes, mine)}${ui.saveBtn(ctx, 'yazi', a.id)}${ui.shareBtn(a.title)}${ctx.user?.staff ? h`<a class="act" href="/panel/yazilar/${a.id}">Düzenle</a><span class="meta">${num(a.views)} okunma</span>` : ''}</div>
${v ? h`<div class="linked"><h2>Videosunu izle</h2>${ui.player(v.yt, v.title)}<p><a href="/video/${v.slug}">${v.title}</a></p></div>` : ''}${ui.comments(ctx, 'yazi', a.id)}</div></div>
<section class="wrap sec"><div class="sec-h"><h2>Sıradaki yazılar</h2></div><div class="agrid">${more.map((x) => ui.articleCard(x))}</div></section></article>`));
});

/** Yöneticiye yazılmış notlar ve doldurulmamış boşluklar ziyaretçiye gösterilmez. */
const forAll = (s) => s.split('\n').filter((l) => !/^>\s*\**Yönetici notu/i.test(l) && !/_{5,}/.test(l)).join('\n').replace(/\n{3,}/g, '\n\n').trim();
GET('/sayfa/:slug', (ctx) => {
  const p = get('SELECT * FROM pages WHERE slug=?', ctx.params.slug);
  if (!p) throw new HttpError(404, 'Bu sayfa bulunamadı.');
  const open = forAll(p.body), extra = ctx.user?.admin && open !== p.body.trim();
  ctx.html(layout(ctx, { title: p.title, desc: mdText(open) }, h`<div class="wrap page narrow"><h1>${p.title}</h1>${extra ? h`<p class="err">Bu sayfada doldurulmamış yerler var. Yönetici notunu ve boş alanları yalnızca sen görüyorsun. <a href="/panel/sayfalar/${p.slug}">Düzenle</a></p>` : ''}<div class="md prose">${mdRich(extra ? p.body : open)}</div><p class="meta">Son güncelleme: ${fmt('date', p.updated)}</p></div>`));
});

// ---- takvim ----
GET('/takvim', (ctx) => {
  const now = Date.now(), me = ctx.user?.id ?? 0;
  const q = `SELECT e.*,(SELECT COUNT(*) FROM rsvps WHERE event_id=e.id) going,EXISTS(SELECT 1 FROM rsvps WHERE event_id=e.id AND user_id=?) mine FROM events e WHERE`;
  const next = all(`${q} ends>? ORDER BY starts LIMIT 50`, me, now), past = all(`${q} ends<=? ORDER BY starts DESC LIMIT 6`, me, now);
  const row = (e, old) => h`<li class="ev${old ? ' ev-o' : ''}"><p class="ev-d"><b>${new Intl.DateTimeFormat('tr-TR', { timeZone: 'Europe/Istanbul', day: 'numeric' }).format(e.starts)}</b>${fmt('month', e.starts)}</p><div><h2>${e.title}</h2><p class="meta">${fmt('full', e.starts)} – ${fmt('time', e.ends)} (Türkiye saati)</p><div class="md">${mdLite(e.body)}</div>${old ? '' : h`<div class="acts-row"><form method="post" action="/takvim/${e.id}/katil"><button class="btn${e.mine ? ' btn-o' : ''}">${e.mine ? 'Katılmaktan vazgeç' : 'Katılacağım'}</button></form>${e.url && ctx.user ? h`<a class="btn btn-o" href="${e.url}" target="_blank" rel="noopener">Bağlantıyı aç</a>` : ''}<a class="act" href="/takvim/${e.id}.ics">${icon('cal')}Takvimime ekle</a><span class="meta">${num(e.going)} kişi katılıyor</span></div>`}</div></li>`;
  ctx.html(layout(ctx, { title: 'Takvim', desc: 'Canlı yayınlar, topluluk buluşmaları ve ortak odak saatleri.' }, h`<div class="wrap page narrow"><h1>Takvim</h1><p class="lead">Canlı yayınlar, topluluk buluşmaları ve ortak odak saatleri.</p>
${next.length ? h`<ul class="evs">${next.map((e) => row(e))}</ul>` : ui.empty('Planlanmış etkinlik yok', 'Yeni bir buluşma açıldığında burada görünür, üyelere bildirim gider.', ctx.user?.staff ? h`<a class="btn" href="/panel/etkinlikler">Etkinlik ekle</a>` : ctx.user ? '' : h`<a class="btn btn-y" href="/kayit">Haberdar olmak için katıl</a>`)}
${past.length ? h`<section class="sec"><h2>Geçmiş</h2><ul class="evs">${past.map((e) => row(e, true))}</ul></section>` : ''}${ui.quote('takvim', 'qt-m')}</div>`));
});
POST('/takvim/:id/katil', (ctx) => {
  const u = ctx.need(), id = ctx.id();
  if (!get('SELECT 1 FROM events WHERE id=? AND ends>?', id, Date.now())) throw new HttpError(404, 'Etkinlik bulunamadı.');
  const had = run('DELETE FROM rsvps WHERE event_id=? AND user_id=?', id, u.id).changes;
  if (!had) run('INSERT INTO rsvps VALUES(?,?)', id, u.id);
  ctx.go('/takvim', had ? 'Katılımın geri alındı.' : 'Katılımın kaydedildi.');
});
const icsDate = (ms) => new Date(ms).toISOString().replace(/[-:]|\.\d+/g, '');
const icsText = (s) => String(s).replace(/\\/g, '\\\\').replace(/([,;])/g, '\\$1').replace(/\n/g, '\\n');
GET('/takvim/:id.ics', (ctx) => {
  const e = get('SELECT * FROM events WHERE id=?', ctx.id());
  if (!e) throw new HttpError(404, 'Etkinlik bulunamadı.');
  ctx.send('text/calendar; charset=utf-8', ['BEGIN:VCALENDAR', 'VERSION:2.0', 'PRODID:-//Zaman Rehberi//TR', 'BEGIN:VEVENT', `UID:etkinlik-${e.id}@zaman-rehberi`, `DTSTAMP:${icsDate(Date.now())}`, `DTSTART:${icsDate(e.starts)}`, `DTEND:${icsDate(e.ends)}`, `SUMMARY:${icsText(e.title)}`, `DESCRIPTION:${icsText(mdText(e.body))}`, `URL:${ctx.origin}/takvim`, 'END:VEVENT', 'END:VCALENDAR', ''].join('\r\n'), { 'content-disposition': `attachment; filename="etkinlik-${e.id}.ics"` });
});

GET('/ara', (ctx) => {
  const q = (ctx.q.get('q') || '').trim().slice(0, 80), now = Date.now();
  let body = '';
  if (q.length >= 2) {
    const like = `%${fold(q).replace(/[%_\\]/g, '\\$&')}%`;
    const m = (...f) => f.map((x) => `fold(${x}) LIKE ? ESCAPE '\\'`).join(' OR ');
    const v = videos(ctx, `${LIVE} AND (${m('title', 'summary', 'homework')}) ORDER BY published_at DESC LIMIT 12`, now, like, like, like);
    const a = all(`SELECT * FROM articles WHERE ${LIVE} AND (${m('title', 'excerpt', 'body')}) ORDER BY published_at DESC LIMIT 12`, now, like, like, like);
    const p = canReadCommunity(ctx) ? all(`${ui.POST_SQL} WHERE p.hidden=0 AND (${m('p.title', 'p.body')}) ORDER BY p.active DESC LIMIT 20`, like, like) : [];
    const u = ctx.user ? all(`SELECT u.*,${ui.PTS} FROM users u WHERE status='aktif' AND (${m('name', 'username')}) LIMIT 12`, like, like) : [];
    body = v.length + a.length + p.length + u.length ? h`${a.length ? h`<section><h2>Yazılar</h2><div class="agrid">${a.map((x) => ui.articleCard(x))}</div></section>` : ''}${v.length ? h`<section><h2>Videolar</h2><div class="vgrid">${v.map(ui.videoCard)}</div></section>` : ''}${p.length ? h`<section><h2>Topluluk</h2><div class="feed">${p.map(ui.postRow)}</div></section>` : ''}${u.length ? h`<section><h2>Üyeler</h2><ul class="people">${u.map((x) => h`<li>${ui.avatar(x)}<a href="/uye/${x.username}">${x.name}</a></li>`)}</ul></section>` : ''}`
      : ui.empty(`“${q}” için sonuç yok`, 'Daha kısa ya da farklı bir kelime dene: odak, erteleme, uyku.');
  }
  ctx.html(layout(ctx, { title: q ? `Arama: ${q}` : 'Ara', noindex: true }, h`<div class="wrap page results"><h1>Ara</h1><form class="find" action="/ara" role="search"><label class="sr" for="q">Aranacak kelime</label><input id="q" name="q" type="search" value="${q}" placeholder="odak, erteleme, uyku…" minlength="2" required><button class="btn">Ara</button></form>${body}</div>`));
});

// ---- makineler için ----
GET('/rss.xml', (ctx) => {
  const now = Date.now();
  const items = [...all(`SELECT title,slug,excerpt d,published_at t,'yazi' k FROM articles WHERE ${LIVE} ORDER BY published_at DESC LIMIT 20`, now), ...all(`SELECT title,slug,summary d,published_at t,'video' k FROM videos WHERE ${LIVE} AND kind='uzun' ORDER BY published_at DESC LIMIT 20`, now)].sort((a, b) => b.t - a.t).slice(0, 30);
  ctx.send('application/rss+xml; charset=utf-8', `<?xml version="1.0" encoding="UTF-8"?><rss version="2.0"><channel><title>${esc(set('site_name'))}</title><link>${ctx.origin}</link><description>${esc(set('tagline'))}</description><language>tr</language>${items.map((i) => `<item><title>${esc(i.title)}</title><link>${ctx.origin}/${i.k}/${i.slug}</link><guid>${ctx.origin}/${i.k}/${i.slug}</guid><pubDate>${new Date(i.t).toUTCString()}</pubDate><description>${esc(i.d)}</description></item>`).join('')}</channel></rss>`);
});
GET('/sitemap.xml', (ctx) => {
  const now = Date.now();
  const urls = ['', '/videolar', '/yazilar', '/topluluk', '/takvim', '/odak', '/haftalar', '/oyun', ...all('SELECT slug FROM pages').map((p) => `/sayfa/${p.slug}`), ...all(`SELECT slug FROM articles WHERE ${LIVE}`, now).map((a) => `/yazi/${a.slug}`), ...all(`SELECT slug FROM videos WHERE ${LIVE}`, now).map((v) => `/video/${v.slug}`), ...(set('community') === 'acik' ? all('SELECT id FROM posts WHERE hidden=0 ORDER BY id DESC LIMIT 5000').map((p) => `/topluluk/${p.id}`) : [])];
  ctx.send('application/xml; charset=utf-8', `<?xml version="1.0" encoding="UTF-8"?><urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">${urls.map((u) => `<url><loc>${ctx.origin}${u}</loc></url>`).join('')}</urlset>`);
});
GET('/robots.txt', (ctx) => ctx.send('text/plain; charset=utf-8', `User-agent: *\nDisallow: /panel\nDisallow: /ara\nDisallow: /ayarlar\nSitemap: ${ctx.origin}/sitemap.xml\n`));
GET('/site.webmanifest', (ctx) => ctx.send('application/manifest+json', JSON.stringify({ name: set('site_name'), short_name: clip(set('site_name'), 14), start_url: '/', display: 'standalone', background_color: '#1d0b3d', theme_color: '#1d0b3d', lang: 'tr', icons: [...[192, 512].map((n) => ({ src: asset(`simge-${n}.png`), sizes: `${n}x${n}`, type: 'image/png', purpose: 'any' })), { src: asset('ikon.svg'), sizes: 'any', type: 'image/svg+xml' }] })));
GET('/saglik', (ctx) => ctx.ok({ ok: !!get('SELECT 1') }));
