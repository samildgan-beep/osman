// Service worker. routes/uygulama.js baştaki üç değeri doldurup /sw.js adresinden sunar.
// Kural: üyeye özel sayfalar hiçbir zaman saklanmaz. Yalnızca tasarım dosyaları ve üyesiz çevrimdışı kopyalar cihazda durur.
'use strict';
const SURUM = '__SURUM__', DOSYALAR = __DOSYALAR__, SAYFALAR = __SAYFALAR__;
const DEPO = 'zr-' + SURUM, YAZI = 'zr-yazi-tipi', GENEL = '/cevrimdisi';

self.addEventListener('install', (e) => e.waitUntil((async () => {
  const d = await caches.open(DEPO);
  await d.addAll([...DOSYALAR, ...[GENEL, ...Object.values(SAYFALAR)].map((u) => new Request(u, { credentials: 'omit', cache: 'reload' }))]);
  await self.skipWaiting();
})()));

self.addEventListener('activate', (e) => e.waitUntil((async () => {
  for (const k of await caches.keys()) if (k.startsWith('zr-') && k !== DEPO && k !== YAZI) await caches.delete(k);
  await self.clients.claim();
})()));

const bul = async (u) => (await caches.open(DEPO)).match(u, { ignoreVary: true });

async function sayfa(req, yol) {
  const kopya = SAYFALAR[yol], iptal = new AbortController();
  // Araçlar çok yavaş bağlantıda bekletmesin; öteki sayfaların yerine geçecek bir kopya olmadığı için onlar beklenir.
  const s = kopya && setTimeout(() => iptal.abort(), 8000);
  try {
    const r = await fetch(req, kopya ? { signal: iptal.signal } : undefined);
    if (r.status >= 502) throw new Error('sunucu kapalı');
    return r;
  } catch {
    return (await bul(kopya || GENEL)) || Response.error();
  } finally { clearTimeout(s); }
}

async function yaziTipi(req) {
  const d = await caches.open(YAZI), v = await d.match(req, { ignoreVary: true });
  if (v) return v;
  const r = await fetch(req);
  if (r.ok || r.type === 'opaque') await d.put(req, r.clone());
  return r;
}

self.addEventListener('fetch', (e) => {
  const { request: req } = e, u = new URL(req.url);
  if (req.method !== 'GET') return;
  if (u.origin === location.origin) {
    if (req.mode === 'navigate') e.respondWith(sayfa(req, u.pathname.replace(/(.)\/+$/, '$1')));
    else if (u.pathname.startsWith('/s/')) e.respondWith(bul(req.url).then((r) => r || fetch(req)));
  } else if (u.hostname === 'fonts.googleapis.com' || u.hostname === 'fonts.gstatic.com') e.respondWith(yaziTipi(req));
});
