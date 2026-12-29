// Sayfalar bu dosya olmadan da çalışır; burası yalnızca konfor katmanı.
'use strict';
{
  const $$ = (s, r = document) => [...r.querySelectorAll(s)];
  const toast = document.querySelector('.toast');
  let tt;
  const say = (m) => { toast.textContent = m; clearTimeout(tt); tt = setTimeout(() => { toast.textContent = ''; }, 5000); };
  if (toast.textContent) say(toast.textContent);
  window.say = say;

  const post = async (url, body) => {
    const r = await fetch(url, { method: 'POST', body, headers: { accept: 'application/json' } }).catch(() => { throw new Error('Bağlantı yok. İnternet gelince tekrar dene.'); });
    if (r.status === 401) { location.href = '/giris?next=' + encodeURIComponent(location.pathname); throw new Error('Giriş gerekli'); }
    const j = await r.json().catch(() => ({}));
    if (!r.ok) throw new Error(j.error || 'İşlem tamamlanamadı. Tekrar dene.');
    return j;
  };
  window.zrPost = post;

  // Çıkış yapılınca oyunun çevrimdışı kopyası da üyeyi unutur (oyun.js yazar).
  if (!document.body.dataset.cevrimdisi && !document.querySelector('form[action="/cikis"]')) try { localStorage.removeItem('zr-oyun-uye'); } catch { /* depolama kapalı */ }

  // Beğen, kaydet, izledim: sayfa yenilenmeden
  const LABEL = { save: ['Kaydet', 'Kaydedildi'], seen: ['İzledim olarak işaretle', 'İzledim'] };
  document.addEventListener('submit', async (e) => {
    const f = e.target;
    if (f.method === 'post' && !navigator.onLine) { e.preventDefault(); return say('Bağlantı yok. Yazdıkların sayfada duruyor, internet gelince tekrar dene.'); }
    if (f.dataset.confirm && !confirm(f.dataset.confirm)) return e.preventDefault();
    if (f.dataset.ajax) {
      e.preventDefault();
      const b = f.querySelector('button');
      if (b.disabled) return;
      b.disabled = true;
      try {
        const j = await post(f.action, new URLSearchParams(new FormData(f)));
        b.setAttribute('aria-pressed', j.on);
        const n = f.querySelector('[data-n]'), t = f.querySelector('[data-t]');
        if (n) n.textContent = j.n.toLocaleString('tr-TR');
        if (t) t.textContent = LABEL[f.dataset.ajax][j.on ? 1 : 0];
      } catch (x) { say(x.message); }
      b.disabled = false;
      return;
    }
    if (f.method === 'post' && !e.defaultPrevented) { // çift gönderimi önle
      if (f.dataset.sent) return e.preventDefault();
      f.dataset.sent = '1'; setTimeout(() => delete f.dataset.sent, 4000);
    }
  });

  document.addEventListener('click', async (e) => {
    const p = e.target.closest('.player a');
    if (p && !e.ctrlKey && !e.metaKey) {
      e.preventDefault();
      const box = p.parentElement, f = document.createElement('iframe');
      f.src = `https://www.youtube-nocookie.com/embed/${box.dataset.yt}?autoplay=1&rel=0&hl=tr`;
      f.allow = 'autoplay; encrypted-media; picture-in-picture; fullscreen'; f.allowFullscreen = true; f.title = 'YouTube oynatıcısı';
      box.replaceChildren(f);
    }
    const s = e.target.closest('[data-share]');
    if (s) {
      const url = location.origin + location.pathname;
      if (navigator.share) navigator.share({ title: s.dataset.share, url }).catch(() => {});
      else navigator.clipboard.writeText(url).then(() => say('Bağlantı kopyalandı.'), () => say(url));
    }
    const c = e.target.closest('[data-copy]');
    if (c) navigator.clipboard.writeText(c.dataset.copy).then(() => say('Kopyalandı.'), () => say('Kopyalanamadı. Metni seçip kendin kopyala.'));
    $$('.menu[open], .inl:not(.wide)[open]').forEach((d) => { if (!d.contains(e.target)) d.open = false; });
  });
  document.addEventListener('keydown', (e) => { if (e.key === 'Escape') $$('.menu[open], .inl[open]').forEach((d) => { d.open = false; d.querySelector('summary').focus(); }); });

  // YouTube bazı videolarda büyük kapağı üretmez; o zaman 120 piksellik boş görsel ya da 404 döner.
  $$('img[data-fallback]').forEach((img) => {
    const swap = () => { if (img.dataset.fallback) { img.src = img.dataset.fallback; delete img.dataset.fallback; } };
    img.addEventListener('error', swap, { once: true });
    const check = () => { if (img.naturalWidth && img.naturalWidth <= 120) swap(); };
    if (img.complete) { if (!img.naturalWidth) swap(); else check(); } else img.addEventListener('load', check, { once: true });
  });

  const grow = (t) => { t.style.height = 'auto'; t.style.height = Math.min(t.scrollHeight + 4, 600) + 'px'; };
  document.addEventListener('input', (e) => { if (e.target.matches('[data-grow]')) grow(e.target); });

  // Telefondan gelen büyük fotoğrafları yüklemeden önce küçültür; konum bilgisi de böylece silinir.
  const shrink = async (file, max) => {
    if (!/^image\/(jpeg|png|webp)$/.test(file.type)) return file;
    try {
      const bmp = await createImageBitmap(file, { imageOrientation: 'from-image' });
      const k = Math.min(1, max / Math.max(bmp.width, bmp.height)), c = document.createElement('canvas');
      c.width = Math.round(bmp.width * k); c.height = Math.round(bmp.height * k);
      const g = c.getContext('2d'); g.fillStyle = '#fff'; g.fillRect(0, 0, c.width, c.height); g.drawImage(bmp, 0, 0, c.width, c.height);
      const blob = await new Promise((r) => c.toBlob(r, 'image/jpeg', 0.86));
      return new File([blob], 'gorsel.jpg', { type: 'image/jpeg' });
    } catch { return file; }
  };
  document.addEventListener('change', async (e) => {
    const i = e.target;
    if (i.type !== 'file' || !i.files[0] || i.dataset.busy) return;
    i.dataset.busy = '1';
    const dt = new DataTransfer(); dt.items.add(await shrink(i.files[0], i.name === 'avatar' ? 400 : 1600)); i.files = dt.files;
    delete i.dataset.busy;
  });

  // Yazılan metin bu tarayıcıda saklanır; site "kaydedildi" demeden silinmez. Oturum kapanırsa ya da hata çıkarsa geri gelir.
  const BEK = 'zr-gonderilen';
  let bek = [];
  try {
    bek = JSON.parse(sessionStorage.getItem(BEK)) || [];
    if (/(?:^|; )zr_tamam=1/.test(document.cookie)) { bek.forEach((k) => localStorage.removeItem(k)); bek = []; sessionStorage.removeItem(BEK); document.cookie = 'zr_tamam=; Path=/; Max-Age=0'; }
  } catch { /* depolama kapalı */ }
  const taslak = (form, L) => {
    const key = (el) => 'taslak:' + location.pathname + ':' + (el.closest('.cform') ? el.id : el.name);
    const yaz = (el) => { try { el.value ? localStorage.setItem(key(el), el.value) : localStorage.removeItem(key(el)); } catch { /* depolama kapalı */ } };
    L.forEach((el) => {
      let old; try { old = localStorage.getItem(key(el)); } catch { /* depolama kapalı */ }
      if (old && old !== el.value && (!el.value || bek.includes(key(el)))) { el.value = old; const d = el.closest('details'); if (d) d.open = true; if (el.matches('[data-grow]')) grow(el); say('Yarım kalan metnin geri getirildi.'); }
      el.addEventListener('input', () => yaz(el));
    });
    form.addEventListener('submit', () => { L.forEach(yaz); try { sessionStorage.setItem(BEK, JSON.stringify(L.map(key))); } catch { /* depolama kapalı */ } });
  };
  $$('form').forEach((f) => { const md = $$('textarea[data-md]', f), L = md.length ? [...$$('input[name=title]', f), ...md] : f.matches('.cform') ? $$('textarea', f) : []; if (L.length) taslak(f, L); });

  // Metin düzenleyici araç çubuğu
  const staff = !!document.querySelector('.pnav');
  $$('textarea[data-md]').forEach((ta) => {
    const bar = document.createElement('div'), prev = document.createElement('div');
    bar.className = 'mdbar'; prev.className = 'mdprev md prose'; prev.hidden = true;
    const wrap = (a, b, ph) => { const { selectionStart: s, selectionEnd: e, value: v } = ta, t = v.slice(s, e) || ph; ta.setRangeText(a + t + b, s, e, 'end'); ta.setSelectionRange(s + a.length, s + a.length + t.length); ta.focus(); ta.dispatchEvent(new Event('input', { bubbles: true })); };
    const line = (p) => { const s = ta.value.lastIndexOf('\n', ta.selectionStart - 1) + 1; ta.setRangeText(p, s, s, 'end'); ta.focus(); };
    const add = (label, title, fn) => { const b = document.createElement('button'); b.type = 'button'; b.textContent = label; b.title = title; b.addEventListener('click', () => fn(b)); bar.append(b); };
    add('Kalın', 'Seçili metni kalın yapar', () => wrap('**', '**', 'kalın metin'));
    add('Eğik', 'Seçili metni eğik yapar', () => wrap('*', '*', 'eğik metin'));
    if (staff) add('Başlık', 'Ara başlık', () => line('## '));
    add('Liste', 'Madde işaretli satır', () => line('- '));
    add('Alıntı', 'Alıntı satırı', () => line('> '));
    add('Bağlantı', 'Bağlantı ekler', () => wrap('[', '](https://)', 'bağlantı metni'));
    if (staff) {
      add('Görsel', 'Görsel yükler', () => {
        const f = document.createElement('input'); f.type = 'file'; f.accept = 'image/jpeg,image/png,image/webp,image/gif';
        f.addEventListener('change', async () => {
          if (!f.files[0]) return;
          const d = new FormData(); d.append('image', await shrink(f.files[0], 1600));
          try { const j = await post('/panel/gorsel', d); wrap('![', `](${j.url})`, 'görsel açıklaması'); } catch (x) { say(x.message); }
        });
        f.click();
      });
      add('Ön izleme', 'Yayındaki görünümü gösterir', async (b) => {
        if (prev.hidden) { try { const j = await post('/panel/onizle', new URLSearchParams({ body: ta.value })); prev.innerHTML = j.html; } catch (x) { return say(x.message); } }
        prev.hidden = !prev.hidden; ta.hidden = !prev.hidden; b.textContent = prev.hidden ? 'Ön izleme' : 'Yazmaya dön';
      });
    }
    ta.before(bar); ta.after(prev);
  });
}
