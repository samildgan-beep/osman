// Uçtan uca testler: gerçek sunucuyu geçici bir veri klasörüyle başlatır.
import { test, before, after } from 'node:test';
import assert from 'node:assert/strict';
import { spawn } from 'node:child_process';
import { mkdtempSync, rmSync, readFileSync, statSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import net from 'node:net';
import { mdLite, mdRich, ytId } from '../lib/md.js';
import { safeNext, slugify, fold, weekStart } from '../lib/core.js';

const dir = mkdtempSync(join(tmpdir(), 'zaman-test-'));
let proc, base, smtp; const mails = [];

class Client {
  jar = new Map();
  async req(path, { body, headers = {}, multipart, method } = {}) {
    let b = body;
    if (body && !multipart) b = new URLSearchParams(body);
    if (multipart) { b = new FormData(); for (const [k, v] of Object.entries(body)) b.append(k, v); }
    const r = await fetch(base + path, { method: method || (body ? 'POST' : 'GET'), body: b, redirect: 'manual', headers: { cookie: [...this.jar].map(([k, v]) => `${k}=${v}`).join('; '), ...(body ? { origin: base } : {}), ...headers } });
    for (const c of r.headers.getSetCookie()) { const [k, v] = c.split(';')[0].split('='); v ? this.jar.set(k, v) : this.jar.delete(k); }
    return { status: r.status, loc: r.headers.get('location'), headers: r.headers, text: await r.text() };
  }
}
/** Gelen test iletilerinde alıcıya giden bağlantıyı bekler. */
const posta = async (kime, re) => { for (let i = 0; i < 60; i++) { for (const m of [...mails].reverse()) { if (!m.includes(`To: <${kime}>`)) continue; const x = Buffer.from(m.split('\r\n\r\n')[1].replace(/\r\n\.\r\n$/, ''), 'base64').toString().match(re); if (x) return x[0]; } await new Promise((r) => setTimeout(r, 50)); } throw new Error('ileti gelmedi: ' + kime); };
const admin = new Client(), ali = new Client(), ayse = new Client(), guest = new Client();
const person = (username, extra = {}) => ({ name: `${username} kişi`, username, email: `${username}@ornek.test`, password: `deneme-${username}-1`, ok: '1', ...extra });

before(async () => {
  smtp = net.createServer((s) => { let data = false, buf = ''; s.write('220 test\r\n'); s.on('data', (d) => { buf += d; if (data) { if (buf.endsWith('\r\n.\r\n')) { mails.push(buf); buf = ''; data = false; s.write('250 ok\r\n'); } return; } let i; while ((i = buf.indexOf('\r\n')) >= 0) { const l = buf.slice(0, i); buf = buf.slice(i + 2); if (l === 'DATA') { data = true; s.write('354 yaz\r\n'); } else if (l === 'QUIT') s.end('221 hosca kal\r\n'); else s.write(l.startsWith('EHLO') ? '250-test\r\n250 ok\r\n' : '250 ok\r\n'); } }); s.on('error', () => {}); });
  await new Promise((r) => smtp.listen(0, '127.0.0.1', r));
  proc = spawn(process.execPath, ['server.js'], { cwd: new URL('..', import.meta.url), env: { ...process.env, DATA_DIR: dir, PORT: '0', HOST: '127.0.0.1', BASE_URL: '', SMTP_HOST: '127.0.0.1', SMTP_PORT: String(smtp.address().port), SMTP_FROM: 'Zaman Rehberi <site@ornek.test>', SMTP_PLAIN: '1' } });
  proc.stderr.on('data', (d) => process.stderr.write(d));
  base = await new Promise((res, rej) => { let o = ''; proc.stdout.on('data', (d) => { o += d; const m = o.match(/(http:\/\/localhost:\d+)/); if (m) res(m[1]); }); proc.on('exit', () => rej(new Error('sunucu açılmadı'))); });
});
after(async () => { proc.removeAllListeners('exit'); proc.kill(); await new Promise((r) => proc.on('exit', r)); smtp.close(); rmSync(dir, { recursive: true, force: true }); });

test('markdown HTML geçirmez, bağlantıları güvenli kurar', () => {
  const s = (x) => String(mdLite(x));
  assert.ok(!/<script|<img/.test(s('<script>x</script> <img src=x onerror=1>')));
  assert.ok(!/href="javascript/i.test(s('[a](javascript:alert(1))')));
  assert.ok(!/onmouseover="/.test(s('https://a.com/"onmouseover="x')));
  assert.match(s('https://a.com/x.'), /href="https:\/\/a\.com\/x"[^>]*>a\.com\/x<\/a>\./);
  assert.match(s('selam @ali_1 nasılsın'), /href="\/uye\/ali_1"/);
  assert.ok(!/<img/.test(s('![a](/yukleme/abc.jpg)')));
  assert.match(String(mdRich('![a](/yukleme/abc.jpg)')), /<img src="\/yukleme\/abc.jpg"/);
  assert.match(s('1. bir\n2. **iki**'), /<ol><li>bir<\/li><li><strong>iki<\/strong><\/li><\/ol>/);
});
test('yardımcılar', () => {
  assert.equal(slugify('İçimizdeki Şaşkın Göz!'), 'icimizdeki-saskin-goz'); assert.equal(fold('IŞIK İĞNE'), 'isik igne');
  for (const x of ['//evil.com', '/\\evil.com', 'https://evil.com', 'javascript:1', '/a b']) assert.equal(safeNext(x), '/');
  assert.equal(safeNext('/video/a?b=1#c'), '/video/a?b=1#c');
  assert.equal(ytId('https://www.youtube.com/shorts/v2NH0ijZBKs'), 'v2NH0ijZBKs'); assert.equal(ytId('https://www.youtube.com/watch?app=x&v=v2NH0ijZBKs&t=1'), 'v2NH0ijZBKs'); assert.equal(ytId('https://example.com'), '');
  assert.equal(new Date(weekStart(Date.parse('2026-12-22T10:00:00+03:00'))).toISOString(), '2026-12-20T21:00:00.000Z');
});

test('kurulum yalnızca kodla ve bir kez yapılır', async () => {
  assert.equal((await guest.req('/kurulum')).status, 403);
  assert.equal((await guest.req('/kayit', { body: person('erken') })).status, 503);
  const kod = readFileSync(join(dir, 'kurulum-kodu.txt'), 'utf8');
  assert.equal((await admin.req('/kurulum', { body: { ...person('patron'), kod: 'yanlis' } })).status, 403);
  assert.equal((await admin.req('/kurulum', { body: { ...person('patron'), kod } })).loc, '/panel');
  assert.equal((await admin.req('/panel')).status, 200);
  assert.equal((await guest.req('/kurulum', { body: { ...person('hirsiz'), kod } })).status, 403);
});
test('herkese açık sayfalar açılır', async () => {
  for (const p of ['/', '/videolar', '/videolar?tur=kisa', '/videolar?tur=diger', '/yazilar', '/yazi/zaman-nedir', '/yazi/zaman-yonetimi-nereden-baslanir', '/video/zaman-nedir', '/topluluk', '/topluluk/1', '/takvim', '/siralama', '/uyeler', '/uye/patron', '/odak', '/haftalar', '/oyun', '/ara?q=odak', '/sayfa/gizlilik', '/giris', '/kayit', '/sifre', '/rss.xml', '/sitemap.xml', '/robots.txt', '/site.webmanifest', '/saglik']) {
    const r = await guest.req(p); assert.equal(r.status, 200, p); assert.ok(!/undefined|\[object|NaN/.test(r.text), `${p} bozuk metin içeriyor: ${r.text.match(/.{40}(undefined|\[object|NaN).{20}/)?.[0]}`);
  }
  assert.equal((await guest.req('/yok')).status, 404); assert.equal((await guest.req('/video/beklemek-neden-bu-kadar-zor')).status, 404);
  assert.match((await guest.req('/ara?q=YILLAR')).text, /yillar-neden-hizlaniyor/);
});
test('kayıt, yanlış şifre, CSRF ve yetki', async () => {
  assert.equal((await ali.req('/kayit', { body: person('ali_1') })).loc, '/topluluk');
  assert.equal((await ayse.req('/kayit', { body: person('ayse') })).loc, '/topluluk');
  assert.equal((await guest.req('/kayit', { body: person('ALI_1', { email: 'b@ornek.test' }) })).status, 422);
  assert.equal((await guest.req('/kayit', { body: person('bot_x', { web: 'spam' }) })).loc, '/');
  assert.equal((await guest.req('/giris', { body: { login: 'ali_1', password: 'yanlis-sifre' } })).status, 401);
  assert.equal((await ali.req('/topluluk/yeni', { body: { title: 'x' }, headers: { origin: 'https://kotu.example' } })).status, 403);
  for (const p of ['/panel', '/panel/uyeler', '/panel/uyeler.csv', '/panel/yedek', '/panel/ayarlar', '/panel/videolar']) { assert.equal((await ali.req(p)).status, 403, p); assert.match((await guest.req(p)).loc, /^\/giris\?next=/); }
  assert.equal((await ali.req('/panel/uyeler/1', { body: { ne: 'sil' } })).status, 403);
  assert.equal((await ali.req('/panel/ayarlar', { body: { site_name: 'Ele geçirildi' } })).status, 403);
});
test('gönderi, yanıt, beğeni, puan, bildirim, anket', async () => {
  const r = await ali.req('/topluluk/yeni', { multipart: true, body: { title: 'Üç gün hesap tuttum', cat: '3', body: 'Sonuç **şaşırtıcı** @ayse <b>x</b>', opt1: 'Sabah', opt2: 'Akşam' } });
  const url = r.loc; assert.match(url, /^\/topluluk\/\d+$/); const id = url.split('/').pop();
  const v = await ayse.req(url); assert.match(v.text, /<strong>şaşırtıcı<\/strong>/); assert.match(v.text, /&lt;b&gt;x/);
  assert.match((await ayse.req('/bildirimler')).text, /senden söz etti/);
  assert.match((await ayse.req('/yorum', { body: { kind: 'gonderi', id, body: 'Ben de denedim' } })).loc, /#yorum-\d+$/);
  const like = await ayse.req('/begen', { body: { kind: 'gonderi', id }, headers: { accept: 'application/json' } }); assert.deepEqual(JSON.parse(like.text), { on: true, n: 1 });
  assert.match((await ali.req('/bildirimler')).text, /beğendi/); assert.match((await guest.req('/siralama')).text, /ali_1 kişi/);
  await ayse.req('/begen', { body: { kind: 'gonderi', id } }); assert.doesNotMatch((await guest.req('/siralama')).text, /ali_1 kişi/);
  await ali.req('/begen', { body: { kind: 'gonderi', id } }); assert.doesNotMatch((await guest.req('/siralama')).text, /ali_1 kişi/, 'kendi beğenisi puan vermez');
  const opt = v.text.match(/name="opt" value="(\d+)"/)[1]; await ayse.req(`${url}/oy`, { body: { opt } }); await ayse.req(`${url}/oy`, { body: { opt } }); assert.match((await ayse.req(url)).text, /1 oy/);
  assert.equal((await ayse.req(`${url}/duzenle`)).status, 403); assert.equal((await ayse.req(`${url}/sil`, { body: { a: 1 } })).status, 403);
  assert.equal((await ayse.req(`${url}/yonet`, { body: { ne: 'sabit' } })).status, 403);
  await ayse.req('/bildir', { body: { kind: 'gonderi', id, reason: 'Diğer' } }); assert.match((await admin.req('/panel/bildirimler')).text, /Üç gün hesap/);
  await admin.req(`${url}/yonet`, { body: { ne: 'kilit' } }); assert.equal((await ayse.req('/yorum', { body: { kind: 'gonderi', id, body: 'x' } })).status, 403);
  await admin.req(`${url}/yonet`, { body: { ne: 'gizli' } }); assert.equal((await guest.req(url)).status, 404); assert.equal((await ayse.req('/begen', { body: { kind: 'gonderi', id } })).status, 404);
  await ali.req(`${url}/sil`, { body: { a: 1 } }); assert.equal((await admin.req(url)).status, 404);
});
test('ödev bir kez 3 puan verir, yorum silinince geri alınır', async () => {
  const page = await ayse.req('/video/zaman-ucup-giderken-akis-hali'), id = page.text.match(/action="\/yorum"[^]*?name="id" value="(\d+)"/)[1];
  const a = await ayse.req('/yorum', { body: { kind: 'video', id, body: 'Ödevim' } }), b = await ayse.req('/yorum', { body: { kind: 'video', id, body: 'Ek' } });
  assert.match((await guest.req('/siralama')).text, /ayse kişi[^]*?<strong>3<\/strong>/);
  for (const x of [a, b]) await ayse.req(`/yorum/${x.loc.split('-').pop()}/sil`, { body: { a: 1 } });
  assert.doesNotMatch((await guest.req('/siralama')).text, /ayse kişi/);
});
test('ödevli videoda yanıt yazmak puan vermez', async () => {
  const id = (await ayse.req('/video/zaman-ucup-giderken-akis-hali')).text.match(/action="\/yorum"[^]*?name="id" value="(\d+)"/)[1];
  const c = (await admin.req('/yorum', { body: { kind: 'video', id, body: 'Yönetici' } })).loc.split('-').pop(), y = await ayse.req('/yorum', { body: { kind: 'video', id, parent: c, body: 'Teşekkürler' } });
  assert.doesNotMatch((await guest.req('/siralama')).text, /ayse kişi/); assert.match((await guest.req('/')).text, /1 kişi yazdı/);
  await ayse.req(`/yorum/${y.loc.split('-').pop()}/sil`, { body: { a: 1 } }); await admin.req(`/yorum/${c}/sil`, { body: { a: 1 } });
});
test('girişten sonra gelinen sayfaya dönülür, konu başlığı kaybolmaz', async () => {
  const r = await guest.req('/topluluk/1/oy', { body: { opt: 1 }, headers: { referer: base + '/topluluk/1?a=b' } }); assert.equal(r.loc, '/giris?next=' + encodeURIComponent('/topluluk/1?a=b'));
  assert.equal((await guest.req('/yorum', { body: { kind: 'video', id: 1, body: 'x' }, headers: { referer: 'https://kotu.example/x' } })).loc, '/giris?next=%2F');
  const next = '/topluluk/yeni?kategori=soru&baslik=Bir+iki#son', k = (await guest.req('/kayit?next=' + encodeURIComponent(next))).text; assert.equal(new URL(base + k.match(/Zaten üye misin\? <a href="([^"]+)"/)[1].replaceAll('&amp;', '&')).searchParams.get('next'), next);
});
test('metin kaydedilince işaret gelir, hata olunca gelmez', async () => {
  const ok = await ali.req('/topluluk/yeni', { multipart: true, body: { title: 'İşaret denemesi', body: 'a', opt1: 'E', opt2: 'H' } }); assert.match(ok.headers.getSetCookie().join(), /zr_tamam=1/);
  for (const [c, body] of [[ali, { title: 'x' }], [guest, { title: 'Oturumsuz' }]]) assert.doesNotMatch((await c.req('/topluluk/yeni', { multipart: true, body })).headers.getSetCookie().join(), /zr_tamam/);
  await admin.req(ok.loc + '/yonet', { body: { ne: 'kilit' } }); assert.doesNotMatch((await guest.req(ok.loc)).text, /görmek için oy ver/); await ali.req(ok.loc + '/sil', { body: { a: 1 } });
  assert.match((await ali.req('/topluluk/yeni')).text, /<label for="f-body">Metin<\/label><\/span><textarea id="f-body"/);
});
test('yönetici notu ziyaretçiye görünmez; adresler, simgeler, veri dosyası', async () => {
  for (const c of [guest, ali]) assert.doesNotMatch((await c.req('/sayfa/gizlilik')).text, /Yönetici notu|_____|taslaktır/); assert.match((await admin.req('/sayfa/gizlilik')).text, /Yönetici notu/); assert.match((await guest.req('/sayfa/gizlilik')).text, /Çerezler/);
  const t = await guest.req('/topluluk/?kategori=soru'); assert.deepEqual([t.status, t.loc], [301, '/topluluk?kategori=soru']); assert.equal((await guest.req('/yok/')).loc, '/yok'); assert.doesNotMatch((await guest.req('/.//kotu.example/')).loc || '', /^\/\//);
  for (const p of ['/favicon.ico', '/apple-touch-icon.png', ...JSON.parse((await guest.req('/site.webmanifest')).text).icons.map((i) => i.src)]) assert.equal((await guest.req(p)).status, 200, p);
  assert.ok(statSync(join(dir, 'zaman.db')).size > 50000, 'zaman.db tek başına dolu');
});
test('e-posta: doğrulama ve değiştirme', async () => {
  const c = new Client(); await c.req('/kayit', { body: person('postaci') }); assert.match((await c.req('/ayarlar')).text, /doğrulanmadı/); assert.match((await admin.req('/panel/uyeler?q=postaci')).text, /doğrulanmadı/);
  const l = await posta('postaci@ornek.test', /\/eposta\/[\w-]+/); assert.equal((await guest.req(l)).status, 200); assert.equal((await c.req(l, { body: { a: 1 } })).loc, '/ayarlar'); assert.match((await c.req('/ayarlar')).text, /\(doğrulandı\)/); assert.equal((await c.req(l)).status, 410);
  const deg = (email, password = 'deneme-postaci-1') => c.req('/ayarlar/eposta', { body: { email, password } });
  assert.equal((await deg('yeni@ornek.test', 'yanlis')).status, 422); assert.equal((await deg('ayse@ornek.test')).status, 422); assert.equal((await deg('bozuk')).status, 422); assert.equal((await deg('Yeni@ornek.test')).loc, '/ayarlar');
  assert.match((await c.req('/ayarlar')).text, /<b>postaci@ornek\.test/, 'bağlantı açılmadan değişmez'); await c.req(await posta('yeni@ornek.test', /\/eposta\/[\w-]+/), { body: { a: 1 } }); assert.match((await c.req('/ayarlar')).text, /<b>yeni@ornek\.test/);
  assert.equal((await new Client().req('/giris', { body: { login: 'yeni@ornek.test', password: 'deneme-postaci-1' } })).loc, '/'); await c.req('/ayarlar/sil', { body: { password: 'deneme-postaci-1' } });
});
test('görsel yükleme içeriğe bakar', async () => {
  const png = Buffer.from('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==', 'base64');
  assert.equal((await ali.req('/topluluk/yeni', { multipart: true, body: { title: 'kötü dosya', image: new File(['<html>'], 'a.png', { type: 'image/png' }) } })).status, 400);
  const r = await ali.req('/topluluk/yeni', { multipart: true, body: { title: 'iyi dosya', image: new File([png], 'a.exe') } });
  const src = (await ali.req(r.loc)).text.match(/\/yukleme\/[a-f0-9]{24}\.png/)[0]; const g = await guest.req(src); assert.equal(g.status, 200); assert.equal(g.headers.get('content-type'), 'image/png');
  await ali.req(r.loc + '/sil', { body: { a: 1 } }); assert.equal((await guest.req(src)).status, 404);
  assert.equal((await guest.req('/yukleme/..%2f..%2fzaman.db')).status, 404); assert.equal((await guest.req('/s/../server.js')).status, 404);
});
test('panel: yazı yazma, ileri tarih, video ekleme, etkinlik', async () => {
  const b = { title: 'Deneme yazısı', body: '## Bir\n\nMetin', status: 'taslak', category: 'Odak', ready: 'akis' };
  const r = await admin.req('/panel/yazilar/yeni', { multipart: true, body: b }); assert.equal(r.loc, '/yazi/deneme-yazisi'); assert.equal((await guest.req(r.loc)).status, 404);
  const id = (await admin.req('/panel/yazilar')).text.match(/yazilar\/(\d+)">Deneme/)[1];
  await admin.req(`/panel/yazilar/${id}`, { multipart: true, body: { ...b, status: 'yayinda', at: '2099-01-01T10:00' } }); assert.equal((await guest.req(r.loc)).status, 404); assert.doesNotMatch((await guest.req('/rss.xml')).text, /Deneme/);
  await admin.req(`/panel/yazilar/${id}`, { multipart: true, body: { ...b, status: 'yayinda', at: '' } }); assert.equal((await guest.req(r.loc)).status, 200); assert.match((await ali.req('/bildirimler')).text, /Yeni yazı: Deneme/);
  const v = await admin.req('/panel/videolar/yeni', { body: { yt: 'https://youtu.be/AAAAAAAAAAA', title: 'Test videosu', status: 'yayinda', kind: 'uzun', homework: 'Dene' } }); assert.equal(v.loc, '/panel/videolar'); assert.equal((await guest.req('/video/test-videosu')).status, 200); assert.match((await guest.req('/')).text, /Dene/);
  assert.match((await admin.req('/panel/videolar/yeni', { body: { yt: 'https://youtu.be/AAAAAAAAAAA', title: 'Aynısı', status: 'yayinda' } })).text, /zaten var/);
  await admin.req('/panel/etkinlikler', { body: { title: 'Ortak planlama', starts: '2099-01-04T20:00', ends: '2099-01-04T21:00', url: 'https://meet.example/x' } });
  assert.match((await guest.req('/takvim')).text, /Ortak planlama/); assert.doesNotMatch((await guest.req('/takvim')).text, /meet\.example/); assert.match((await ali.req('/takvim')).text, /meet\.example/);
  assert.match((await guest.req('/takvim/1.ics')).text, /DTSTART:20990104T170000Z/); assert.match((await ali.req('/takvim/1/katil', { body: { a: 1 } })).loc, /takvim/);
  for (const p of ['/panel', '/panel/videolar', '/panel/uyeler', '/panel/kategoriler', '/panel/sayfalar', '/panel/sayfalar/gizlilik', '/panel/ayarlar', '/panel/etkinlikler', '/panel/etkinlikler/1', '/panel/uyeler.csv', '/panel/videolar/1', '/ayarlar', '/ayarlar/verilerim', '/kaydettiklerim', '/topluluk/yeni']) { const x = await admin.req(p); assert.equal(x.status, 200, p); assert.ok(!/undefined|\[object/.test(x.text), p); }
  const db = await admin.req('/panel/yedek'); assert.ok(db.text.startsWith('SQLite format 3'));
});
test('ana sayfa: topluluk önde, yorumlara yanıt, sözler', async () => {
  const r = await ali.req('/topluluk/yeni', { multipart: true, body: { title: 'Sabah planı', cat: '3', body: 'Metin' } }), id = r.loc.split('/').pop();
  await ayse.req('/yorum', { body: { kind: 'gonderi', id, body: 'Yanıt bekleyen <i>söz</i>' } });
  const vid = (await ayse.req('/video/zaman-nedir')).text.match(/action="\/yorum"[^]*?name="id" value="(\d+)"/)[1];
  const c = await ayse.req('/yorum', { body: { kind: 'video', id: vid, body: 'Videoya yorum' } }), cid = c.loc.split('-').pop();
  let p = (await ali.req('/')).text;
  assert.ok(p.indexOf('class="hub"') < p.indexOf('Son video') && p.indexOf('Son video') < p.indexOf('id="referanslar"'));
  assert.match(p, /&lt;i&gt;|Yanıt bekleyen/); assert.doesNotMatch(p, /<i>söz/); assert.ok(p.includes(`name="parent" value="${cid}"`));
  await ali.req('/yorum', { body: { kind: 'video', id: vid, parent: cid, body: 'Cevabım' } }); assert.ok(!(await ali.req('/')).text.includes(`name="parent" value="${cid}"`), 'yanıtlanan yorum bekleyenlerden düşer');
  assert.doesNotMatch((await guest.req('/')).text, /action="\/yorum"/);
  assert.match((await ali.req('/topluluk/yeni?kategori=soru&baslik=%3Cb%3Ex')).text, /value="&lt;b&gt;x"/);
  for (const x of ['/', '/yazilar', '/yazi/zaman-nedir', '/video/zaman-nedir', '/topluluk', '/odak', '/haftalar', '/takvim']) assert.match((await guest.req(x)).text, /class="qt /, x);
  assert.equal((await ali.req('/panel/sozler')).status, 403);
  await admin.req('/panel/sozler', { body: { text: 'Deneme sözü', who: 'Biri', place: 'kapali' } }); p = (await admin.req('/panel/sozler')).text; const q = p.match(/sozler\/(\d+)">Deneme sözü/)[1]; assert.doesNotMatch((await guest.req('/')).text, /Deneme sözü/);
  assert.equal((await admin.req(`/panel/sozler/${q}`)).status, 200); await admin.req(`/panel/sozler/${q}/sil`, { body: { a: 1 } }); assert.doesNotMatch((await admin.req('/panel/sozler')).text, /Deneme sözü/);
  await ali.req(`${r.loc}/sil`, { body: { a: 1 } }); await ayse.req(`/yorum/${cid}/sil`, { body: { a: 1 } });
});
test('referans izinsiz alınmaz, onaysız görünmez', async () => {
  const b = { body: 'Akşamlarım artık bana kalıyor.', detail: 'Öğretmen' };
  assert.match((await guest.req('/referans')).loc, /giris/); assert.equal((await ali.req('/referans', { body: b })).status, 422);
  await ali.req('/referans', { body: { ...b, izin: '1' } }); assert.doesNotMatch((await guest.req('/')).text, /Akşamlarım artık/); assert.match((await admin.req('/bildirimler')).text, /referans cümlesi/);
  const id = (await admin.req('/panel/referanslar')).text.match(/referanslar\/(\d+)"/)[1]; assert.equal((await ali.req(`/panel/referanslar/${id}`, { body: { a: 1 } })).status, 403);
  await admin.req(`/panel/referanslar/${id}`, { body: { a: 1 } }); assert.match((await guest.req('/')).text, /Akşamlarım artık/);
  await ali.req('/referans', { body: { ...b, body: 'Değişen cümle burada.', izin: '1' } }); assert.doesNotMatch((await guest.req('/')).text, /Değişen cümle|Akşamlarım/);
  assert.match((await admin.req('/panel/referanslar', { body: { body: 'Dışarıdan cümle', name: 'Biri' } })).text, /izin kutusunu/);
  await admin.req('/panel/referanslar', { body: { body: 'Dışarıdan cümle', name: 'Biri', izin: '1' } }); assert.match((await guest.req('/')).text, /Dışarıdan cümle/);
  await ali.req('/referans/sil', { body: { a: 1 } }); assert.doesNotMatch((await admin.req('/panel/referanslar')).text, /Değişen cümle/);
});
test('Bekle ve Gör oyunu: sayfa, dosyalar, bağlantılar', async () => {
  const p = (await guest.req('/oyun')).text; assert.match(p, /data-site="1"/); assert.equal(p.match(/<!doctype html>/gi).length, 1);
  const L = [...p.matchAll(/(?:src|href)="(\/s\/oyun\/[^"]+)"/g)].map((m) => m[1]); assert.equal(L.length, 10);
  for (const u of L) { assert.doesNotMatch(u, /v=0$/); assert.equal((await guest.req(u)).status, 200, u); }
  assert.doesNotMatch(p, /<script(?![^>]*src=)/, 'satır içi betik güvenlik kuralına takılır');
  assert.match((await guest.req('/')).text, /href="\/oyun"/); const kur = p.match(/data-kur="([^"]+)"/)[1]; assert.equal((await guest.req(kur)).status, 200);
});

test('oyun kaydı: üyeye bağlı, sırayla, yalnız sahibi ve yönetici görür', async () => {
  const J = { accept: 'application/json' }, uye = (t) => JSON.parse(t.match(/data-uye="([^"]*)"/)[1].replaceAll('&quot;', '"').replaceAll('&#39;', "'").replaceAll('&amp;', '&'));
  assert.doesNotMatch((await guest.req('/oyun')).text, /data-uye/); assert.match((await guest.req('/')).text, /href="\/kayit\?next=\/oyun"/); assert.match((await guest.req('/kayit?next=/oyun')).text, /Bekle ve Gör oyununda kaldığın adım/);
  const o = new Client(); assert.equal((await o.req('/kayit', { body: person('oyuncu', { next: '/oyun', name: "O'yun <b>" }) })).loc, '/oyun');
  const p = (await o.req('/oyun')).text; assert.match(p, /data-mesaj="Hoş geldin/); assert.doesNotMatch(p, /<b>/); const u = uye(p); assert.deepEqual([u.yeni, u.adim, u.yonetici], [true, 0, false]);
  const yolla = (c, body) => c.req('/oyun/kayit', { body, headers: J }), kayit = { uye: u.id, adim: 1, saniye: 60, his: '58' };
  assert.equal((await yolla(guest, kayit)).status, 401); assert.equal((await yolla(ali, kayit)).status, 409, 'başka üyenin adına yazılamaz');
  assert.equal((await yolla(o, { ...kayit, saniye: 20 })).status, 422, 'süresi beklenmemiş adım'); assert.equal((await yolla(o, { ...kayit, adim: 61, saniye: 399999 })).status, 422); assert.equal((await yolla(o, { ...kayit, adim: '1e1' })).status, 422);
  assert.deepEqual(JSON.parse((await yolla(o, kayit)).text), { adim: 1, saniye: 60 }); assert.equal((await yolla(o, { ...kayit, adim: 5, saniye: 60 })).status, 422, 'adım atlanamaz');
  assert.deepEqual(JSON.parse((await yolla(o, { ...kayit, adim: 2, saniye: 120 })).text), { adim: 2, saniye: 180 }); assert.equal(JSON.parse((await yolla(o, { ...kayit, adim: 0, saniye: 0 })).text).adim, 2, 'geri gitmez');
  assert.deepEqual((({ yeni, adim, saniye, his }) => ({ yeni, adim, saniye, his }))(uye((await o.req('/oyun')).text)), { yeni: false, adim: 2, saniye: 180, his: [58] });
  assert.match((await o.req('/uye/oyuncu')).text, /3\. adımda/); assert.match((await admin.req('/uye/oyuncu')).text, /3\. adımda/); for (const c of [guest, ali]) assert.doesNotMatch((await c.req('/uye/oyuncu')).text, /3\. adımda/);
  assert.match((await admin.req('/panel/uyeler')).text, /3\. adımda/); assert.match((await admin.req('/panel/uyeler.csv')).text, /"oyuncu".*"2";"3"/); assert.match((await o.req('/')).text, /3\. adımdasın/); assert.match((await o.req('/ayarlar/verilerim')).text, /"gecilen_adim": 2/);
  assert.equal((await o.req('/ayarlar/sil', { body: { password: 'deneme-oyuncu-1' } })).loc, '/'); assert.doesNotMatch((await admin.req('/panel/uyeler.csv')).text, /oyuncu/);
});

test('odak kayıtları ve günün işleri', async () => {
  assert.equal((await guest.req('/odak/kayit', { body: { minutes: 25 }, headers: { accept: 'application/json' } })).status, 401);
  assert.equal((await ali.req('/odak/kayit', { body: { minutes: 999 }, headers: { accept: 'application/json' } })).status, 422);
  assert.equal((await ali.req('/odak/kayit', { body: { minutes: 25, task: 'rapor' }, headers: { accept: 'application/json' } })).status, 200);
  assert.equal((await ali.req('/odak/kayit', { body: { minutes: 25 }, headers: { accept: 'application/json' } })).status, 422, 'çakışan süre');
  for (const t of ['bir', 'iki', 'üç', 'dört']) await ali.req('/odak/is', { body: { text: t } });
  const p = (await ali.req('/odak')).text; assert.match(p, /25 dk/); assert.match(p, /üç/); assert.doesNotMatch(p, /dört/);
});
test('uygulama olarak kurulabilir', async () => {
  const m = JSON.parse((await guest.req('/site.webmanifest')).text);
  assert.equal(m.display, 'standalone'); assert.equal(m.start_url, '/');
  for (const n of ['192x192', '512x512']) for (const p of ['any', 'maskable']) assert.ok(m.icons.some((i) => i.sizes === n && i.purpose === p), `${n} ${p}`);
  for (const i of m.icons) assert.equal((await guest.req(i.src)).status, 200);
  for (const s of m.shortcuts) assert.ok((await guest.req(s.url)).status < 400, s.url);
  for (const u of ['/', '/oyun']) assert.match((await guest.req(u)).text, /rel="manifest"[\s\S]*pwa\.js/);
  assert.match((await guest.req('/uygulama')).text, /iPhone/);
});
test('çevrimdışı kopyalar eksiksizdir ve üye bilgisi taşımaz', async () => {
  const r = await ali.req('/sw.js'), liste = (ad) => JSON.parse(r.text.match(new RegExp(`${ad} = ([\\[{].*?[\\]}])[,;]`))[1]);
  assert.match(r.headers.get('content-type'), /javascript/); assert.equal(r.headers.get('cache-control'), 'no-cache'); assert.doesNotMatch(r.text, /__\w+__/);
  assert.equal((await guest.req('/sw.js')).text, r.text, 'üyeye göre değişmez');
  const dosya = liste('DOSYALAR'), sayfa = ['/cevrimdisi', ...Object.values(liste('SAYFALAR'))];
  assert.ok(!dosya.some((f) => f.includes('.exe'))); assert.equal(sayfa.length, 4);
  for (const f of dosya) assert.equal((await guest.req(f)).status, 200, f);
  for (const y of sayfa) {
    const t = (await ali.req(y)).text; assert.doesNotMatch(t, /ali_1|data-uye|\/cikis/, y);
    for (const [, f] of t.matchAll(/(?:src|href)="(\/s\/[^"]+\.(?:js|css)\?v=\w+)"/g)) assert.ok(dosya.includes(f), `${y} → ${f}`);
  }
});
test('şifre yenileme e-postası, engelleme, hesap silme', async () => {
  await guest.req('/sifre', { body: { email: 'ayse@ornek.test' } });
  const link = await posta('ayse@ornek.test', /\/sifre\/[\w-]+/);
  assert.equal((await guest.req(link, { body: { password: 'yepyeni-sifre' } })).loc, '/giris'); assert.equal((await guest.req(link)).status, 410); assert.match((await ayse.req('/ayarlar')).loc, /giris/, 'eski oturum kapanır');
  assert.equal((await ayse.req('/giris', { body: { login: 'ayse', password: 'yepyeni-sifre' } })).loc, '/');
  const id = (await admin.req('/panel/uyeler?q=ayse')).text.match(/panel\/uyeler\/(\d+)/)[1];
  await admin.req(`/panel/uyeler/${id}`, { body: { ne: 'yasakli' } }); assert.equal((await ayse.req('/giris', { body: { login: 'ayse', password: 'yepyeni-sifre' } })).status, 403);
  assert.equal((await ali.req('/ayarlar/sil', { body: { password: 'yanlis' } })).status, 422); assert.equal((await ali.req('/ayarlar/sil', { body: { password: 'deneme-ali_1-1' } })).loc, '/'); assert.equal((await guest.req('/uye/ali_1')).status, 404);
});
test('ayarlar: onaylı kayıt ve üyelere özel topluluk', async () => {
  const s = { site_name: 'Zaman Rehberi', registration: 'onayli', community: 'uye', auto_sync: '0' };
  await admin.req('/panel/ayarlar', { body: s }); assert.match((await guest.req('/topluluk')).loc, /giris/); assert.match((await guest.req('/topluluk/1')).loc, /giris/); assert.doesNotMatch((await guest.req('/')).text, /Önce tanışalım/); assert.doesNotMatch((await guest.req('/ara?q=tanışalım')).text, /\/topluluk\/1"/); assert.doesNotMatch((await guest.req('/sitemap.xml')).text, /topluluk\/1</);
  const veli = new Client(); await veli.req('/kayit', { body: person('veli') }); assert.equal((await veli.req('/giris', { body: { login: 'veli', password: 'deneme-veli-1' } })).status, 403);
  const id = (await admin.req('/panel/uyeler?durum=bekliyor')).text.match(/panel\/uyeler\/(\d+)/)[1]; await admin.req(`/panel/uyeler/${id}`, { body: { ne: 'aktif' } }); assert.equal((await veli.req('/giris', { body: { login: 'veli', password: 'deneme-veli-1' } })).loc, '/');
});
test('kayıtlı e-postalar tek tek sorulamaz', async () => {
  let n = 0; for (let i = 0; i < 20; i++) if ((await guest.req('/kayit', { body: person(`tara_${i}`, { email: 'patron@ornek.test' }) })).status === 429) n++; assert.ok(n >= 5);
});
test('tekrarlanan hatalı giriş sınırlandırılır', async () => {
  let last; for (let i = 0; i < 12; i++) last = await guest.req('/giris', { body: { login: 'hedef', password: 'x' } });
  assert.equal(last.status, 429);
});
