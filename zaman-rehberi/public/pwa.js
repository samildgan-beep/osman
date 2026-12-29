// Uygulama katmanı: service worker kaydı, kurulum düğmesi, bağlantı durumu.
'use strict';
{
  const kurulu = matchMedia('(display-mode: standalone)').matches || navigator.standalone === true;
  if (kurulu) document.documentElement.classList.add('kurulu');
  if ('serviceWorker' in navigator && window.isSecureContext) addEventListener('load', () => { navigator.serviceWorker.register('/sw.js').catch(() => { /* site uygulamasız da çalışır */ }); });

  // Kurulum: Android ve bilgisayarda tarayıcının kendi penceresi açılır; iPhone'da adımlar yazılıdır.
  const dugme = document.getElementById('kur-dugme'), durum = document.getElementById('kur-durum');
  let istek = null;
  addEventListener('beforeinstallprompt', (e) => { if (!dugme) return; e.preventDefault(); istek = e; dugme.hidden = false; });
  addEventListener('appinstalled', () => { if (dugme) { dugme.hidden = true; durum.textContent = 'Kuruldu. Uygulamayı ana ekranında bulabilirsin.'; } });
  if (dugme) {
    dugme.addEventListener('click', async () => { if (!istek) return; istek.prompt(); await istek.userChoice; istek = null; dugme.hidden = true; });
    if (kurulu) durum.textContent = 'Uygulama kurulu, şu an onun içindesin.';
    const ios = /iPhone|iPad|iPod/.test(navigator.userAgent) || (navigator.platform === 'MacIntel' && navigator.maxTouchPoints > 1);
    const bu = document.getElementById(ios ? 'kur-iphone' : /Android/.test(navigator.userAgent) ? 'kur-android' : '');
    if (bu) bu.parentElement.prepend(bu);
  }

  // Çevrimdışı kopya açıkken bağlantı gelirse haber ver; çalışan sayaç bozulmasın diye sayfa kendiliğinden yenilenmez.
  const serit = document.getElementById('baglanti');
  if (serit) addEventListener('online', () => { const a = document.createElement('a'); a.href = location.pathname + location.search; a.textContent = 'Sayfayı yenile'; serit.replaceChildren('Bağlantı geldi. ', a); });
}
