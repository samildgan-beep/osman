// Araçlar: odak sayacı, günün üç işi, 4.000 hafta.
import { readFileSync } from 'node:fs';
import { GET, POST, asset } from '../lib/http.js';
import { all, run, val, set } from '../lib/db.js';
import { h, esc, HttpError, dayKey, mins, weekStart, DAY, HOUR } from '../lib/core.js';
import { limit } from '../lib/auth.js';
import { oyunOf, oyunYaz } from '../lib/oyun.js';
import * as ui from '../lib/ui.js';

const { layout, icon } = ui;
const DAYS = ['Pzt', 'Sal', 'Çar', 'Per', 'Cum', 'Cmt', 'Paz'];

export function odakSayfa(ctx) {
  const u = ctx.user, w0 = weekStart();
  const tasks = u ? all('SELECT * FROM tasks WHERE user_id=? AND day=? ORDER BY id', u.id, dayKey()) : [];
  const rows = u ? all('SELECT * FROM focus WHERE user_id=? AND created>=? ORDER BY created DESC', u.id, w0) : [];
  const per = DAYS.map((d, i) => ({ d, m: rows.filter((r) => Math.floor((r.created - w0) / DAY) === i).reduce((s, r) => s + r.minutes, 0) }));
  const max = Math.max(60, ...per.map((p) => p.m)), sum = per.reduce((s, p) => s + p.m, 0);
  const allMin = ctx.cevrimdisi ? 0 : val('SELECT COALESCE(SUM(minutes),0) FROM focus WHERE created>=?', w0), today = Math.floor((Date.now() - w0) / DAY);
  return layout(ctx, { title: 'Odak sayacı', desc: 'Günün üç işini yaz, blok blok çalış, haftanı gör.', scripts: ['odak.js'], cls: 'focus' }, h`<section class="fx"><div class="fx-l"><h1>Odak</h1><p>Tek cümlelik bir hedef, tek bir blok, kapalı bir telefon.</p>
<div class="dial"><svg viewBox="0 0 320 320" role="img" aria-label="Kalan süre"><circle cx="160" cy="160" r="150" class="d0"/><path id="wedge" class="d1"/><g id="ticks"></g><circle cx="160" cy="160" r="84" class="d2"/></svg><output id="left" aria-live="off">25:00</output><p id="phase">Odak</p></div>
<div class="seg" role="group" aria-label="Blok uzunluğu"><button type="button" data-m="25" data-b="5" aria-pressed="true">25 / 5</button><button type="button" data-m="50" data-b="10" aria-pressed="false">50 / 10</button><button type="button" data-m="90" data-b="20" aria-pressed="false">90 / 20</button></div>
<p class="cta"><button class="btn btn-y" id="go" type="button">Başlat</button><button class="btn btn-w" id="stop" type="button" hidden>Bitir</button></p><p class="meta" id="fmsg" role="status">${ctx.cevrimdisi ? 'Sayaç internetsiz de çalışır. Şimdi tamamladığın bloklar haftana eklenmez.' : u ? 'Tamamlanan bloklar haftana eklenir.' : 'Sayaç üye olmadan da çalışır. Haftanı kaydetmek için üye ol.'}</p>${ctx.cevrimdisi ? '' : ui.quote('odak', 'qt-f')}</div>
${ctx.cevrimdisi ? h`<div class="fx-r"><section class="paper"><h2>İşlerin ve haftan</h2><p>Üyeysen günün işleri ve haftalık dökümün bağlantı gelince burada görünür.</p></section></div></section>` : h`<div class="fx-r"><section class="paper"><h2>Bugünün üç işi</h2>${u ? h`<ul class="tasks">${tasks.map((t) => h`<li${t.done ? ' class=done' : ''}><form method="post" action="/odak/is/${t.id}"><button name="ne" value="bitti" class="tick" aria-label="${t.done ? 'Bitmedi olarak işaretle' : 'Bitti olarak işaretle'}: ${t.text}">${t.done ? icon('check') : ''}</button></form><label><input type="radio" name="task" value="${t.text}"${t.done ? ' disabled' : ''}><span>${t.text}</span></label><form method="post" action="/odak/is/${t.id}"><button name="ne" value="sil" class="act" aria-label="Sil: ${t.text}">Sil</button></form></li>`)}</ul>
${tasks.length < 3 ? h`<form class="addt" method="post" action="/odak/is"><label class="sr" for="nt">Yeni iş</label><input id="nt" name="text" maxlength="120" required placeholder="${tasks.length ? 'Bir iş daha' : 'Örnek: ilk üç slaydın başlıkları'}"><button class="btn">Ekle</button></form>` : h`<p class="meta">Üç iş yeter. Biri bitince yenisi yarına.</p>`}<p class="meta">Bir işi seçip sayacı başlatırsan blok o işin adıyla kaydedilir.</p>` : h`<p>Üçten fazlası çoğu zaman yarına kalır. Üye olunca işlerini burada tutabilir, blokları onlara bağlayabilirsin.</p><a class="btn" href="/kayit?next=/odak">Ücretsiz katıl</a>`}</section>
<section class="paper"><h2>Bu haftan</h2>${u ? h`<p class="big">${mins(sum)}</p><div class="week">${per.map((p, i) => h`<div${i === today ? ' class=now' : ''}><i style="height:${Math.round((p.m / max) * 100)}%"></i><b>${p.m || ''}</b><span>${p.d}</span></div>`)}</div><p class="meta">Dakika olarak, gün gün.</p>${rows.length ? h`<details><summary>Son bloklar</summary><ul class="flist">${rows.slice(0, 12).map((r) => h`<li><span>${r.task || 'Adsız blok'}</span><b>${mins(r.minutes)}</b><form method="post" action="/odak/sil/${r.id}"><button class="act" aria-label="Bloğu sil">Sil</button></form></li>`)}</ul></details>` : ''}` : h`<p>Tamamladığın bloklar gün gün burada birikir.</p>`}${allMin >= 60 ? h`<p class="com">Topluluk bu hafta birlikte <b>${mins(allMin)}</b> odaklandı.</p>` : ''}</section></div></section>`}`);
}
GET('/odak', (ctx) => ctx.html(odakSayfa(ctx)));
POST('/odak/kayit', (ctx) => {
  const u = ctx.need(), m = ctx.n('minutes');
  if (m < 1 || m > 180) throw new HttpError(422, 'Süre 1 ile 180 dakika arasında olmalı.');
  limit(`odak:${u.id}`, 40, 12 * HOUR);
  // Saatten hızlı ilerleyen kayıtlar kabul edilmez: bugünkü toplam, günün geçen süresini aşamaz.
  const since = Date.now() - m * 60000;
  if (val('SELECT COUNT(*) FROM focus WHERE user_id=? AND created>?', u.id, since + 30000)) throw new HttpError(422, 'Bu süre bir önceki blokla çakışıyor.');
  run('INSERT INTO focus(user_id,task,minutes,created) VALUES(?,?,?,?)', u.id, ctx.s('task', 120), m, Date.now());
  ctx.ok({ ok: true });
});
POST('/odak/sil/:id', (ctx) => { run('DELETE FROM focus WHERE id=? AND user_id=?', ctx.id(), ctx.need().id); ctx.go('/odak', 'Blok silindi.'); });
POST('/odak/is', (ctx) => {
  const u = ctx.need(), t = ctx.s('text', 120), day = dayKey();
  if (t && val('SELECT COUNT(*) FROM tasks WHERE user_id=? AND day=?', u.id, day) < 3) run('INSERT INTO tasks(user_id,day,text) VALUES(?,?,?)', u.id, day, t);
  ctx.go('/odak');
});
POST('/odak/is/:id', (ctx) => {
  const u = ctx.need();
  if (ctx.s('ne') === 'sil') run('DELETE FROM tasks WHERE id=? AND user_id=?', ctx.id(), u.id);
  else run('UPDATE tasks SET done=1-done WHERE id=? AND user_id=?', ctx.id(), u.id);
  ctx.go('/odak');
});

// Bekle ve Gör: public/oyun/index.html tek başına da açılır; burada dosya adresleri siteninkilerle değişir.
const oyun = readFileSync(new URL('../public/oyun/index.html', import.meta.url), 'utf8').replace(/^<!doctype html>\s*/i, '').replace(/(src|href)="(\w+\.(?:js|css))"/g, (_, a, f) => `${a}="${asset('oyun/' + f)}"`);
const KURULUM = asset('indir/Bekle-ve-Gor-Kurulum.exe').endsWith('v=0') ? '' : asset('indir/Bekle-ve-Gor-Kurulum.exe'); // dosya yoksa bağlantı da çıkmaz
export function oyunSayfa(ctx) {
  const u = ctx.user, r = u && oyunOf(u.id), uye = u && { id: u.id, ad: u.name.split(' ')[0], kullanici: u.username, yonetici: u.staff, yeni: !r, adim: r?.adim || 0, saniye: r?.saniye || 0, his: r?.his ? r.his.split(',').map(Number) : [] };
  const kok = `<html lang="tr" data-site="1"${ctx.cevrimdisi ? ' data-cevrimdisi="1"' : ''}${KURULUM && !ctx.cevrimdisi ? ` data-kur="${KURULUM}"` : ''}${uye ? ` data-uye="${esc(JSON.stringify(uye))}"` : ''}${ctx.flash ? ` data-mesaj="${esc(ctx.flash)}"` : ''}>`;
  return oyun.replace('<html lang="tr">', () => kok).replace('</title>', `</title>\n<meta property="og:title" content="Bekle ve Gör"><meta property="og:image" content="${ctx.origin}${asset('oyun/kapak.jpg')}">\n${ui.pwaHead(set('site_name'))}`);
}
GET('/oyun', (ctx) => ctx.html(oyunSayfa(ctx)));
POST('/oyun/kayit', (ctx) => {
  const u = ctx.need(), sayi = (k) => { const v = ctx.s(k, 12); return /^\d+$/.test(v) ? Number(v) : NaN; };
  if (sayi('uye') !== u.id) throw new HttpError(409, 'Bu sekmedeki oyun başka bir hesapla açılmış. Sayfayı yenile.');
  limit(`oyun:${u.id}`, 120, HOUR);
  ctx.ok(oyunYaz(u.id, { adim: sayi('adim'), saniye: sayi('saniye'), his: ctx.s('his', 100).split(',').filter(Boolean).map(Number) }));
});

export const haftalarSayfa = (ctx) => layout(ctx, { title: '4.000 hafta', desc: 'Hayatın tamamına tek sayfadan bak: yaşadığın ve önünde duran haftalar.', scripts: ['haftalar.js'], cls: 'weeks' }, h`<div class="wk"><div class="wk-t"><h1>4.000 hafta</h1><p class="lead">Yaklaşık 77 yıllık bir ömür, 4.000 hafta eder. Her kare bir hafta. Bu bir tahmin değil, yalnızca bir ölçek.</p>
<form id="wf" class="form"><label class="f"><span>Doğum tarihin</span><input type="date" id="bd" min="1920-01-01" required><small>Yalnızca bu tarayıcıda kalır, siteye gönderilmez.</small></label><button class="btn btn-y">Haftalarımı göster</button></form><p id="wr" class="wr" role="status"></p><p><a class="more" href="/yazi/zaman-nedir">Zaman nedir? ${icon('arrow')}</a></p>${ctx.cevrimdisi ? '' : ui.quote('haftalar')}</div><div class="wk-g"><canvas id="wc" role="img" aria-label="4.000 karelik hafta tablosu"></canvas><p class="key"><span class="k1">Yaşadığın</span><span class="k2">Bu hafta</span><span class="k3">Önündeki</span></p></div></div>`);
GET('/haftalar', (ctx) => ctx.html(haftalarSayfa(ctx)));
