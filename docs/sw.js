// Siteyi internetsiz açar ve ses üretimini hızlandıran çok çekirdekli çalışma
// için gereken başlıkları ekler (GitHub Pages bunları kendisi göndermiyor).
const CACHE = 'site-1';

self.addEventListener('install', () => self.skipWaiting());
self.addEventListener('activate', (e) => e.waitUntil(self.clients.claim()));

function isolated(res) {
  if (!res || res.status === 0 || res.type === 'opaqueredirect') return res;
  const headers = new Headers(res.headers);
  headers.set('Cross-Origin-Opener-Policy', 'same-origin');
  headers.set('Cross-Origin-Embedder-Policy', 'require-corp');
  headers.set('Cross-Origin-Resource-Policy', 'same-origin');
  return new Response(res.body, { status: res.status, statusText: res.statusText, headers });
}

self.addEventListener('fetch', (e) => {
  const url = new URL(e.request.url);
  if (e.request.method !== 'GET' || url.origin !== location.origin) return;
  if (url.pathname.includes('/dogal/model/')) return; // büyük ses dosyalarını dogal_yukle.ts saklar
  e.respondWith((async () => {
    const cache = await caches.open(CACHE);
    try {
      const res = await fetch(e.request);
      if (res.status === 200) e.waitUntil(cache.put(e.request, res.clone()).catch(() => {}));
      return isolated(res);
    } catch (err) {
      const hit = await cache.match(e.request, { ignoreSearch: true });
      if (hit) return isolated(hit);
      throw err;
    }
  })());
});
