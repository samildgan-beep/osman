// Telefona kurulan uygulama: bildirim dosyası, service worker, çevrimdışı kopyalar, kurulum sayfası.
import { readFileSync } from 'node:fs';
import { createHash } from 'node:crypto';
import { GET, asset, assets } from '../lib/http.js';
import { set } from '../lib/db.js';
import { h, clip } from '../lib/core.js';
import { layout, icon } from '../lib/ui.js';
import { odakSayfa, haftalarSayfa, oyunSayfa } from './tools.js';

const genelSayfa = (ctx) => layout(ctx, { title: 'Bağlantı yok', noindex: true, cls: 'cev' }, h`<div class="wrap page narrow"><h1>Bu sayfa için internet gerekiyor</h1><p class="lead">Topluluk, videolar ve yazılar bağlantı gelince açılır. Bunlar şimdi de çalışır:</p>
<ul class="cev-l"><li><a href="/odak">${icon('timer')}<span><b>Odak sayacı</b>Bir blok başlat, telefonu uzağa koy.</span></a></li><li><a href="/oyun">${icon('play')}<span><b>Bekle ve Gör</b>Altmış adımlık bekleme oyunu.</span></a></li><li><a href="/haftalar">${icon('cal')}<span><b>4.000 hafta</b>Ömrüne tek sayfadan bak.</span></a></li></ul>
<p class="cta"><a class="btn" href="">Yeniden dene</a></p></div>`);

const KOPYA = { '/odak': odakSayfa, '/haftalar': haftalarSayfa, '/oyun': oyunSayfa };
/** Üyesiz, kişisel hiçbir şey taşımayan kopya: aynı cihazı kullanan başkası bir üyenin bilgisini göremez. */
const yalin = (ctx, path) => Object.assign(Object.create(ctx), { user: null, flash: '', cevrimdisi: true, path, q: new URLSearchParams() });
const genel = (ctx) => genelSayfa(yalin(ctx, '/cevrimdisi'));
GET('/cevrimdisi', (ctx) => ctx.html(genel(ctx)));
for (const [yol, f] of Object.entries(KOPYA)) GET('/cevrimdisi' + yol, (ctx) => ctx.html(f(yalin(ctx, yol))));

const SW = readFileSync(new URL('../lib/sw.js', import.meta.url), 'utf8');
const DOSYALAR = assets().filter((f) => !/^(indir|kapak)\/|^paylasim\.png$|^favicon\.ico$|^simge-(180|512)\.png$/.test(f)).map(asset);
GET('/sw.js', (ctx) => {
  const sayfalar = Object.fromEntries(Object.keys(KOPYA).map((y) => [y, '/cevrimdisi' + y]));
  // Dosyalardan ya da kopyalardan biri değişince sürüm de değişir; telefondaki uygulama kendini yeniler.
  const surum = createHash('sha1').update([SW, ...DOSYALAR, genel(ctx), ...Object.entries(KOPYA).map(([y, f]) => f(yalin(ctx, y)))].join('\n')).digest('hex').slice(0, 12);
  ctx.send('text/javascript; charset=utf-8', SW.replace('__SURUM__', surum).replace('__DOSYALAR__', () => JSON.stringify(DOSYALAR)).replace('__SAYFALAR__', () => JSON.stringify(sayfalar)), { 'cache-control': 'no-cache' });
});

GET('/site.webmanifest', (ctx) => {
  const simge = (n, purpose) => ({ src: asset(`simge-${n}.png`), sizes: `${n}x${n}`, type: 'image/png', purpose });
  const kisayol = (name, url) => ({ name, url, icons: [simge(192, 'any')] });
  ctx.send('application/manifest+json', JSON.stringify({
    id: '/', name: set('site_name'), short_name: clip(set('site_name'), 14), description: clip(set('tagline'), 160), lang: 'tr', dir: 'ltr',
    start_url: '/', scope: '/', display: 'standalone', background_color: '#1d0b3d', theme_color: '#1d0b3d', categories: ['productivity', 'education', 'lifestyle'],
    // Simgedeki göz, Android'in kırptığı alanın (ortadaki %80) içinde kalır; aynı dosya iki amaçla da kullanılır.
    icons: [simge(192, 'any'), simge(512, 'any'), simge(192, 'maskable'), simge(512, 'maskable')],
    shortcuts: [kisayol('Odak sayacı', '/odak'), kisayol('Bekle ve Gör', '/oyun'), kisayol('Topluluk', '/topluluk')],
  }), { 'cache-control': 'no-cache' });
});

GET('/uygulama', (ctx) => ctx.html(layout(ctx, { title: 'Telefonuna kur', desc: 'Zaman Rehberi’ni telefonuna uygulama olarak kur. Odak sayacı ve oyun internetsiz de çalışır.' }, h`<div class="wrap page narrow"><h1>Telefonuna kur</h1><p class="lead">Mağazaya gerek yok. Kurunca ana ekranında kendi simgesiyle durur, tarayıcı çubuğu olmadan açılır. Odak sayacı, 4.000 hafta ve Bekle ve Gör internetsiz de çalışır.</p>
<p class="cta"><button class="btn btn-y" id="kur-dugme" type="button" hidden>Uygulamayı kur</button></p><p id="kur-durum" class="kur-durum" role="status"></p>
<div class="kur-l"><section class="paper" id="kur-android"><h2>Android</h2><ol><li>Bu sayfayı Chrome’da aç.</li><li>Sağ üstteki üç noktaya dokun.</li><li><b>Ana ekrana ekle</b> ya da <b>Uygulamayı yükle</b> seçeneğine dokun, sonra <b>Yükle</b>’ye bas.</li></ol></section>
<section class="paper" id="kur-iphone"><h2>iPhone ve iPad</h2><ol><li>Bu sayfayı Safari’de aç.</li><li>Paylaş düğmesine dokun (${icon('share')}).</li><li>Aşağı kaydırıp <b>Ana Ekrana Ekle</b>’yi seç, sonra <b>Ekle</b>’ye bas.</li></ol></section></div></div>`)));
