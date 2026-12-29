// Bekle ve Gör: oyunun akışı.
(() => {
  const $ = (id) => document.getElementById(id), N = SAHNELER.length;
  // Adım kaç dakika sürer? 1. adım 1, 2. adım 2 ... 60. adım 60 dakika.
  const dakika = (n) => n;
  const KAC = 3;          // her adımda beliren şey sayısı
  const OMUR = 2.15;      // birinin ekranda kaldığı saniye; belirme ve solma dahil, yani 2 saniye net görünür
  const CIKIS = 2;        // bir adımda tam ekrandan en çok bu kadar çıkılabilir; fazlasında adım baştan başlar
  const SITE = document.documentElement.dataset.site === '1';
  const CEVRIMDISI = document.documentElement.dataset.cevrimdisi === '1', SONUYE = 'zr-oyun-uye';
  /** Çevrimdışı kopya kimin açtığını bilmez: bu tarayıcıda en son oynayan üyenin kaydından sürer, bağlantı gelince siteye yollar. */
  const sonUye = () => { try { const u = JSON.parse(localStorage.getItem(SONUYE)); if (!u) return null; const k = JSON.parse(localStorage.getItem('zr-bekle-ve-gor:' + u.id)) || {}; return { ...u, yonetici: false, yeni: false, adim: Object.keys(k.gecti || {}).length, saniye: Math.max(0, (k.toplam || 0) - (k.bekleyen || 0)), his: [] }; } catch { return null; } };
  const UYE = !SITE ? null : CEVRIMDISI ? sonUye() : JSON.parse(document.documentElement.dataset.uye || 'null'); // { id, ad, kullanici, yonetici, yeni, adim, saniye, his }
  // Sitede inceleme modunu yalnızca yöneticiler açabilir; yoksa adımların sırası atlanabilirdi.
  const INCELE = new URLSearchParams(location.search).has('inceleme') && (!SITE || !!(UYE && UYE.yonetici));
  const sureSn = (n) => (INCELE ? 15 : dakika(n) * 60);

  // Yazı tipleri oyunu bekletmesin: internet yavaşsa ya da yoksa oyun yine anında açılır.
  document.head.append(Object.assign(document.createElement('link'), { rel: 'stylesheet', href: 'https://fonts.googleapis.com/css2?family=Archivo:wdth,wght@100..125,500..800&family=Inter:wght@400;500;600&display=swap' }));

  // ---- kayıt ----
  if (SITE && !CEVRIMDISI) try { UYE ? localStorage.setItem(SONUYE, JSON.stringify({ id: UYE.id, ad: UYE.ad, kullanici: UYE.kullanici })) : localStorage.removeItem(SONUYE); } catch {}
  // Üyenin kaydı sitede durur; tarayıcıdaki kopya yarım kalan bekleyiş ve bağlantı koptuğunda bekleyen kayıt içindir.
  const MISAFIR = 'zr-bekle-ve-gor', YER = MISAFIR + (UYE ? ':' + UYE.id : '');
  const oku = (k = YER) => { try { return JSON.parse(localStorage.getItem(k)) || {}; } catch { return {}; } };
  const kayit = { gecti: {}, toplam: 0, ses: true, yarim: null, bekleyen: 0, ...oku() };
  const yaz = () => { if (INCELE) return; try { localStorage.setItem(YER, JSON.stringify(kayit)); } catch {} };
  const kacAdim = (k) => Object.keys((k && k.gecti) || {}).length;
  const adimEkle = (kac) => { for (let i = 1; i <= Math.min(kac, N); i++) if (!kayit.gecti[i]) kayit.gecti[i] = { deneme: 1 }; };
  let kayitDurum = '', gidiyor = false, yeniden = false;
  /** Üyenin ilerlemesini siteye yollar. Ulaşmazsa tarayıcıda bekler, sonra yeniden denenir. */
  async function gonder() {
    if (!UYE || INCELE) return; if (gidiyor) { yeniden = true; return; } gidiyor = true; const sn = Math.round(kayit.bekleyen);
    try {
      const r = await fetch('/oyun/kayit', { method: 'POST', headers: { accept: 'application/json' }, body: new URLSearchParams({ uye: UYE.id, adim: kacAdim(kayit), saniye: sn, his: (kayit.his || []).join(',') }) });
      if (!r.ok) kayitDurum = r.status === 401 || r.status === 409 ? 'oturum' : 'bekliyor';
      else { const y = await r.json(); kayit.bekleyen = Math.max(0, kayit.bekleyen - sn); kayit.toplam = y.saniye + kayit.bekleyen; adimEkle(y.adim); kayitDurum = ''; yaz(); }
    } catch { kayitDurum = 'bekliyor'; }
    gidiyor = false; if (durum === 'ana') ozetYaz(); if (yeniden) { yeniden = false; gonder(); }
  }
  /** Üye olmadan oynanan adımları hesaba taşır. */
  const misafir = UYE && !INCELE ? oku(MISAFIR) : {};
  function tasi() {
    adimEkle(kacAdim(misafir)); kayit.bekleyen += misafir.toplam || 0; kayit.toplam += misafir.toplam || 0; if (!kayit.yarim) kayit.yarim = misafir.yarim || null; if (!(kayit.his || []).length) kayit.his = misafir.his;
    yaz(); try { localStorage.removeItem(MISAFIR); } catch {} misafir.gecti = {}; gonder();
  }
  if (UYE && !INCELE) {
    const onde = kacAdim(kayit) > UYE.adim || kayit.bekleyen > 0; adimEkle(UYE.adim); kayit.toplam = UYE.saniye + kayit.bekleyen; if (UYE.his.length) kayit.his = UYE.his;
    if (UYE.yeni && (misafir.toplam || misafir.yarim)) setTimeout(tasi); else if (onde) setTimeout(gonder);
    addEventListener('online', gonder);
  }
  const acik = (n) => INCELE || n === 1 || !!kayit.gecti[n - 1] || !!kayit.gecti[n];
  const siradaki = () => { for (let n = 1; n <= N; n++) if (!kayit.gecti[n]) return n; return N; };
  const bitti = () => Object.keys(kayit.gecti).length >= N;

  const rast = (a, b) => a + Math.random() * (b - a), sec = (L) => L[Math.floor(Math.random() * L.length)];
  const karistir = (L) => { L = [...L]; for (let i = L.length - 1; i > 0; i--) { const j = Math.floor(Math.random() * (i + 1)); [L[i], L[j]] = [L[j], L[i]]; } return L; };
  const saat = (sn) => `${Math.floor(sn / 60)}.${String(Math.floor(sn % 60)).padStart(2, '0')}`;
  const uzun = (sn) => { const d = Math.round(sn / 60), s = Math.floor(d / 60); return s ? `${s} saat${d % 60 ? ` ${d % 60} dakika` : ''}` : `${d} dakika`; };
  const el = (tag, sinif, metin) => { const e = document.createElement(tag); if (sinif) e.className = sinif; if (metin !== undefined) e.textContent = metin; return e; };
  const resim = (ad, px) => { const o = Canlilar.resim(ad, Math.round(px * 2 / 1.28), 'rgba(255,255,255,.55)'), c = el('canvas'); c.width = o.width; c.height = o.height; c.getContext('2d').drawImage(o, 0, 0); return c; };
  const IK = { ses: '<svg viewBox="0 0 24 24"><path d="M4 9.5v5h3.5L12 19V5L7.500 9.500zM15.500 9a4.200 4.200 0 0 1 0 6M18 6.500a8 8 0 0 1 0 11"/></svg>', sessiz: '<svg viewBox="0 0 24 24"><path d="M4 9.500v5h3.500L12 19V5L7.500 9.500zM16 10l5 5M21 10l-5 5"/></svg>', tik: '<svg viewBox="0 0 24 24"><path d="M5 12.500l4.500 4.500L19 7.500"/></svg>' };

  // ---- sahne çizimi ----
  const tuval = $('sahne'), ctx = tuval.getContext('2d', { alpha: false });
  let durum = 'ana', no = 1, zemin, ciz, kalite = 1, sahT = 0, sahP = 0.3, son = 0, yavas = 0, kareSay = 0;
  function sahneKur(n) {
    no = n; const o = Math.min(window.devicePixelRatio || 1, 1.75), g = innerWidth, y = innerHeight; let k = o * kalite; const enCok = 2.7e6 * kalite; if (g * y * k * k > enCok) k = Math.sqrt(enCok / (g * y));
    const pw = Math.max(2, Math.round(g * k)), ph = Math.max(2, Math.round(y * k)); if (tuval.width !== pw || tuval.height !== ph) { tuval.width = pw; tuval.height = ph; }
    zemin = new F.Zemin(pw, ph); ciz = SAHNELER[n - 1].kur(zemin);
  }
  function kare() { ctx.setTransform(zemin.s, 0, 0, zemin.s, 0, 0); ctx.globalAlpha = 1; ctx.globalCompositeOperation = 'source-over'; ctx.lineCap = 'butt'; ctx.lineJoin = 'miter'; ciz(ctx, sahT, sahP); }

  // ---- bekleyiş ----
  let b = null; // { n, sure, gecen, olaylar, cikis }
  const tamMi = () => !!(document.fullscreenElement || document.webkitFullscreenElement);
  const yarimYaz = (tam = tamMi()) => { kayit.yarim = { n: b.n, gecen: b.gecen, sure: b.sure, olaylar: b.olaylar, cikis: b.cikis, tam, zaman: Date.now() }; yaz(); };
  function olaylariKur(n, sure) {
    const s = SAHNELER[n - 1], L = [], kisa = sure < 60, ara = Math.min(Math.max(kisa ? 2.5 : 7, sure * 0.06), 75), bas = kisa ? 2 : 6, bit = sure - (kisa ? 2.5 : 5);
    // Zamanlar rastgele; yalnızca üst üste binmesinler ve ilk/son saniyelere denk gelmesinler.
    const bos = bit - bas - ara * (KAC - 1), z = Array.from({ length: KAC }, () => Math.random() * bos).sort((a, c) => a - c).map((v, i) => bas + v + i * ara);
    const T = []; for (let i = 0; i < KAC; i++) T.push(i && Math.random() < 0.2 ? sec(T) : sec(s.canli.filter((k) => !T.includes(k))));
    const K = karistir(T);
    for (let i = 0; i < KAC; i++) {
      const ad = K[i], uyan = [...Canlilar.yer(ad)].filter((y) => s.bolge[y]), dipte = uyan.length === 2 && uyan.includes('k') && uyan.includes('d') && ad !== 'kaplumbaga', yer = dipte ? ['k'] : uyan.length ? uyan : Object.keys(s.bolge); let x, y, dene = 0;
      do { const [x0, y0, x1, y1] = sec(s.bolge[sec(yer)]); x = rast(x0, x1); y = rast(y0, y1); } while (L.some((o) => Math.hypot(o.x - x, o.y - y) < 0.22) && ++dene < 30);
      L.push({ ad, x, y, t: z[i], yon: Math.random() < 0.5 ? -1 : 1 });
    }
    return L;
  }
  const olc = document.createElement('canvas'); olc.width = olc.height = 4; const olcC = olc.getContext('2d', { willReadFrequently: true });
  /** Belireceği yer aydınlıksa koyu, karanlıksa açık bir hale: her sahnede aynı zorlukta görünsün. */
  function hale(o) {
    if (o.hale) return o.hale; const b = 60 * zemin.s; let l = 0.5; try { olcC.drawImage(tuval, F.kis(o.x * tuval.width - b, 0, tuval.width - 2 * b), F.kis(o.y * 1000 * zemin.s - b, 0, tuval.height - 2 * b), 2 * b, 2 * b, 0, 0, 4, 4); const v = olcC.getImageData(0, 0, 4, 4).data; l = 0; for (let i = 0; i < 64; i += 4) l += (v[i] * 0.3 + v[i + 1] * 0.59 + v[i + 2] * 0.11) / 4080; } catch {}
    return (o.hale = l > 0.58 ? 'rgba(24,8,54,.8)' : 'rgba(255,255,255,.8)');
  }
  function canliCiz(o, u) {
    const W = zemin.W, boy = Math.max(46 * 1000 / innerHeight, F.lerp(84, 62, Math.min(1, (b.n - 1) / 29))) , px = Math.max(24, Math.round(boy * zemin.s)), q = u / OMUR, al = Math.min(1, u / 0.13, (OMUR - u) / 0.15); if (al <= 0) return;
    const r = Canlilar.resim(o.ad, px, hale(o)), g = r.width / zemin.s, tur = Canlilar.gel(o.ad); let x = o.x * W, y = o.y * 1000, ol = 1, don = 0;
    if (tur === 'ucar') { x += o.yon * (q - 0.5) * boy * 1.9; y += Math.sin(q * 3.14) * -boy * 0.25; don = Math.sin(q * 6) * 0.06; } else if (tur === 'yuzer') { x += o.yon * (q - 0.5) * boy * 1.1; y += Math.sin(q * 6.28) * boy * 0.07; } else if (tur === 'ziplar') y -= Math.abs(Math.sin(q * 9.42)) * boy * 0.28; else ol = 0.75 + 0.25 * Math.min(1, u / 0.2);
    x = F.kis(x, g / 2, W - g / 2); ctx.save(); ctx.globalAlpha = al; ctx.translate(x, y); ctx.rotate(don); ctx.scale(o.yon * ol, ol); ctx.drawImage(r, -g / 2, -g / 2, g, g); ctx.restore();
  }

  // Bir karede en çok 0,1 saniye ilerler: sayfa arkada kalıp çizim durursa bekleyiş de durur.
  function dongu(z) { requestAnimationFrame(dongu); const dt = Math.min(0.1, (z - son) / 1000 || 0); son = z; ilerle(dt); }
  function ilerle(dt) {
    if (!ciz || durum === 'mola') return;
    const oT = sahT; sahT += dt;
    if (durum === 'bekleyis' && b) {
      b.gecen += dt; sahP = b.his ? 0.3 + b.gecen / 600 : Math.min(1, b.gecen / b.sure); const y = b.sozler.find((o) => b.gecen >= o.t && b.gecen < o.t + o.sur), f = $('fisilti'); if (y && f.textContent !== y.m) f.textContent = y.m; f.classList.toggle('var', !!y);
      const v = SAHNELER[no - 1].vurus || (no === 25 && [7, 1.1, 'damla']); if (v && Math.floor((sahT - v[1]) / v[0]) !== Math.floor((oT - v[1]) / v[0])) Ses[v[2]](); // sahnedeki harekete bağlı ses
      if (!b.his && b.gecen - b.yazildi > 4) { b.yazildi = b.gecen; yarimYaz(); }
    } else if (durum === 'ana' || durum === 'hazirlik') sahP = 0.32 + 0.3 * Math.sin(sahT * 0.05);
    kare();
    if (durum === 'bekleyis' && b) { for (const o of b.olaylar) if (b.gecen >= o.t && b.gecen < o.t + OMUR) canliCiz(o, b.gecen - o.t); if (b.gecen >= b.sure) b.his ? hisBitir() : bitir(); }
    // Bilgisayar yetişemiyorsa çözünürlüğü sessizce düşür.
    if (dt > 0 && dt < 0.1) { kareSay++; yavas = yavas * 0.97 + dt * 0.03; if (kareSay > 150 && yavas > 0.03 && kalite > 0.5) { kalite *= 0.8; kareSay = 0; yavas = 0; sahneKur(no); } }
  }

  // ---- ekranlar ----
  const EKR = ['ana', 'hazirlik', 'bekleyis', 'mola', 'bozuldu', 'soru', 'sonuc'];
  function goster(d) { durum = d; document.body.dataset.durum = d; EKR.forEach((k) => { $(k).hidden = k !== d; }); const h = $(d).querySelector('h2'); if (h) h.focus({ preventScroll: true }); $(d).scrollTop = 0; }
  const tamEkran = () => { const e = document.documentElement, f = e.requestFullscreen || e.webkitRequestFullscreen; if (f && !(document.fullscreenElement || document.webkitFullscreenElement)) try { const s = f.call(e, { navigationUI: 'hide' }); if (s && s.catch) s.catch(() => {}); } catch {} };
  const tamCik = () => { if (document.fullscreenElement) document.exitFullscreen().catch(() => {}); };
  let kilit = null; const uyanik = async (d) => { try { if (d) { if (navigator.wakeLock && (!kilit || kilit.released)) kilit = await navigator.wakeLock.request('screen'); } else if (kilit) { await kilit.release(); kilit = null; } } catch {} };
  const karart = (f) => { $('ortu').classList.add('kapali'); setTimeout(() => { f(); setTimeout(() => $('ortu').classList.remove('kapali'), 60); }, 520); };

  function anaEkran() {
    b = null; Ses.sus(1); uyanik(false); const n = INCELE ? no : siradaki(); if (no !== n || !ciz) sahneKur(n); sahT = 20;
    const kac = Object.keys(kayit.gecti).length;
    $('girisYazi').textContent = bitti() ? 'Altmış adımı da tamamladın. İstediğin sahneye dönüp yeniden bekleyebilirsin.' : kac ? 'Kaldığın yer seni bekliyor. Yalnızca bak; üç küçük şey belirecek, her biri iki saniye kalacak.' : 'Altmış sahne. İlkinde bir dakika beklersin, sonuncusunda altmış. Beklerken üç küçük şey belirir ve her biri iki saniye kalır. Bakıyorsan görürsün.';
    $('basla').textContent = bitti() ? `${n}. adımı yeniden bekle` : `${n}. adım: ${dakika(n)} dakika bekle`; $('basla').onclick = () => hazirla(n);
    ozetYaz(); const fazla = kacAdim(misafir), t = $('tasi'); t.hidden = !(fazla > kac); if (!t.hidden) { t.textContent = `Bu tarayıcıdaki ${fazla} adımı hesabıma ekle`; t.onclick = () => { tasi(); anaEkran(); }; }
    const y = kayit.yarim, d = $('devamKayit'); d.hidden = !(y && !INCELE && acik(y.n) && Date.now() - y.zaman < 864e5 && y.gecen > 20 && y.gecen < y.sure - 5); if (!d.hidden) { d.textContent = `${y.n}. adıma kaldığın yerden dön (${saat(y.gecen)})`; d.onclick = () => basla(y.n, y); }
    seritYaz(); goster('ana');
  }

  const HOS = document.documentElement.dataset.mesaj || '';
  function ozetYaz() {
    const kac = kacAdim(kayit), ne = kac ? `${kac} adım tamam. Şimdiye kadar ${uzun(kayit.toplam)} bekledin.` : '';
    $('ozet').textContent = INCELE ? 'İnceleme modu: bütün adımlar açık, her biri 15 saniye, sonuçlar kaydedilmez.' : [HOS, ne, !SITE ? '' : !UYE ? (kac ? 'Kaydın şimdilik yalnızca bu tarayıcıda. Kaydolursan hesabına taşınır.' : '') : kayitDurum === 'oturum' ? 'Oturumun kapanmış. Yeniden giriş yaptığında son ilerlemen hesabına eklenecek.' : kayitDurum ? 'Son ilerlemen siteye ulaşmadı. Bağlantı gelince yeniden denenecek.' : 'Kaldığın yer hesabında saklanıyor.'].filter(Boolean).join(' ');
  }

  // ---- alttaki 60 sahne ----
  // Küçük resimler yalnızca göründükleri zaman çizilir; sahne sayısı açılışı yavaşlatmaz.
  const kucuk = new Map(); let sira = []; const gorur = new IntersectionObserver((L) => { for (const g of L) { const n = +g.target.dataset.n; if (g.isIntersecting && !kucuk.has(n) && !sira.includes(n)) sira.push(n); if (!g.isIntersecting) sira = sira.filter((x) => x !== n); } kucukCiz(); }, { root: $('serit'), rootMargin: '0px 400px' });
  function seritYaz() {
    const s = $('serit'); s.textContent = ''; gorur.disconnect(); sira = [];
    SAHNELER.forEach((q, i) => { const n = i + 1, a = acik(n), d = el('button', 'adim' + (n === no ? ' simdi' : '')); d.type = 'button'; d.disabled = !a; const r = el('span', 'res'); if (kucuk.has(n)) r.append(kucuk.get(n)); r.dataset.n = n; if (!kucuk.has(n)) gorur.observe(r); r.append(el('span', 'no', n)); if (kayit.gecti[n]) { const t = el('span', 'tik'); t.innerHTML = IK.tik; r.append(t); } d.append(r, el('span', 'ad', a ? q.ad : 'Kapalı'), el('small', '', `${dakika(n)} dakika`)); d.setAttribute('aria-label', `${n}. adım, ${a ? q.ad : 'kapalı'}, ${dakika(n)} dakika${kayit.gecti[n] ? ', tamamlandı' : ''}`); d.onclick = () => hazirla(n); s.append(d); });
    const c = s.querySelector('.simdi'); if (c) requestAnimationFrame(() => { s.scrollLeft = c.offsetLeft - 24; });
  }
  let ciziyor = false;
  function kucukCiz() {
    if (ciziyor || !sira.length) return; ciziyor = true;
    setTimeout(() => { ciziyor = false; if (durum !== 'ana') return; const n = sira.shift(), z = new F.Zemin(312, 184), c = el('canvas'); c.width = 312; c.height = 184; const x = c.getContext('2d'); x.scale(z.s, z.s); SAHNELER[n - 1].kur(z)(x, 26, 0.36); kucuk.set(n, c); const r = $('serit').querySelector(`[data-n="${n}"]`); if (r) r.prepend(c); kucukCiz(); }, 45);
  }

  function hazirla(n) {
    const s = SAHNELER[n - 1]; if (no !== n) { sahneKur(n); sahT = 20; }
    $('hzNo').textContent = `${n}. adım`; $('hzAd').textContent = s.ad; $('hzDers').textContent = s.ders; $('hzOdak').textContent = s.odak; $('hzSure').textContent = INCELE ? '15 saniye (inceleme)' : `${dakika(n)} dakika`;
    $('hzNot').textContent = n < 4 ? 'Üç kez küçük bir şey belirecek, sonunda neler gördüğünü soracağım. Ekran tam boy açılır ve saat görünmez. Duraklatmak için fareyi oynat ya da ekrana dokun. Tam ekrandan en çok iki kez çıkabilirsin; üçüncüde adım baştan başlar.' : 'Tam ekrandan en çok iki kez çıkabilirsin; üçüncüde adım baştan başlar.'; let sn = 0; const F0 = $('hzSureler'); F0.hidden = INCELE || !kayit.gecti[n]; if (!F0.hidden) { const k = F0.querySelector('div'); k.textContent = ''; [...new Set([1, 3, 5, 10, 15, 20, 30, ...(n > 30 ? [45] : []), dakika(n)])].sort((x, y) => x - y).forEach((m) => { const d = el('button', '', `${m} dk`); d.type = 'button'; d.setAttribute('aria-pressed', m === dakika(n)); d.onclick = () => { sn = m * 60; $('hzSure').textContent = `${m} dakika`; [...k.children].forEach((x) => x.setAttribute('aria-pressed', x === d)); }; k.append(d); }); }
    $('hzBasla').onclick = () => basla(n, null, sn); goster('hazirlik'); Ses.hazirla(s.ses); $('hzBasla').focus({ preventScroll: true });
  }

  // Her bekleyişin başında bir kısa yönlendirme çıkar; ilk on adımda ortada da bir iki tane. Sonra susar. Canlıların belirdiği anlara denk gelmez.
  const YON = {
    durus: ['Omuzlarını kulaklarından uzaklaştır.', 'Omurganı uzat, sonra yumuşa.', 'Ayak tabanların yere değsin.', 'Çeneni bırak, dişlerin ayrılsın.', 'Başının tepesi yukarı uzansın.', 'Avuçlarını dizlerine bırak.', 'Kaşlarının arasını gevşet.', 'Dilin damağından insin.', 'Bırak, sandalye seni taşısın.', 'Ellerin bu süre boş kalsın.', 'Yüzün yumuşasın.', 'Karnını sıkma, bırak.', 'Boynunun arkası uzasın.', 'Ekrandan biraz geri çekil.', 'Gözlerini yumuşat, kırpmayı unutma.', 'Parmaklarını aç, sonra bırak.', 'İki yanına eşit otur.', 'Göğsün açık, sırtın rahat.', 'Bacaklarının ağırlığını yere ver.', 'Dik otur, ama kasılma.'],
    nefes: ['Dört sayıda al, altıda ver.', 'Burnundan al, ağzından usulca ver.', 'Nefes karnını yükseltsin.', 'Verirken biraz daha yavaşla.', 'Nefesini düzeltme, yalnızca duy.', 'Nefesin nerede başlıyor?', 'Alırken serin, verirken ılık.', 'Verişin sonunda biraz dur.', 'Kaburgaların yana açılsın.', 'Bir nefes de omuzların için.', 'Kendin bile duymayacak kadar sessiz al.', 'On nefes say, sonra saymayı bırak.', 'Nefesi göğsünden karnına indir.', 'Üç derin nefes, sonra kendi hâline bırak.', 'Verirken çenen de gevşesin.', 'Yeni nefesi çağırma, kendi gelir.', 'Burnunun ucundaki serinliği bul.', 'Kısa al, uzun ver.', 'Sırtına doğru nefes al.', 'Nefes geldi. Nefes gitti.'],
    dikkat: ['Düşünce geldi, geçsin.', 'Adını koy: düşünmek. Sonra dön.', 'Değiştirme, yalnızca bak.', 'En uzaktaki sesi duy.', 'Şu an ne hissediyorsun?', 'Aklın gittiyse geri getir, o kadar.', 'Sıkıntı da bir his. Ona da bak.', 'Bakışın bir yere konsun.', 'Saati merak ettin mi? Bırak geçsin.', 'Bir renk seç, onunla kal.', 'Kıpırdamayan ne var?', 'Acele bedeninin neresinde?', 'Bütün ekranı aynı anda gör.', 'Sonrası daha gelmedi.', 'En yavaş olanı bul.', 'Sesler gelsin, ad verme.', 'Bedenini baştan ayağa dolaş.', 'Kalkmak istiyorsan bunu da izle.', 'Buradasın. Bu yeter.', 'Geri dönmek de sayılır.'],
  };
  /** Bir türdeki yazıların hepsi çıkmadan hiçbiri yinelenmez; sıra kayıtta tutulur. */
  const sozAl = (tur) => { const S = (kayit.soz = kayit.soz || {}); if (!(S[tur] || []).length) S[tur] = karistir(YON[tur].map((_, i) => i)); return YON[tur][S[tur].pop()] || YON[tur][0]; };
  function sozKur(n, sure, olaylar) {
    const T = karistir(['nefes', 'dikkat']), L = [{ t: 0.8, sur: INCELE ? 2.2 : 4.2, m: sozAl(n % 2 ? 'durus' : 'nefes') }]; if (sure < 60 || n > 10) return L;
    for (const yer of n < 4 ? [0.36, 0.7] : [0.5]) for (let k = 0; k < 24; k++) { const t = sure * yer + k * 1.5; if (t < sure - 10 && !olaylar.some((o) => t > o.t - 6 && t < o.t + 4)) { L.push({ t, sur: 3.6, m: sozAl(T.pop()) }); break; } }
    return L;
  }
  const yeniB = (n, sure, olaylar, y) => ({ n, sure, gecen: y ? y.gecen : 0, olaylar, sozler: sozKur(n, sure, olaylar), cikis: (y && y.cikis) || 0, yazildi: 0 });
  function basla(n, y, sn) {
    tamEkran(); uyanik(true); if (no !== n) sahneKur(n); gonder();
    karart(() => {
      const sure = y ? y.sure : sn || sureSn(n); b = yeniB(n, sure, y ? y.olaylar.map((o) => ({ ...o, hale: '' })) : olaylariKur(n, sure), y); sahT = y ? y.gecen : 0; sahP = b.gecen / sure; kareSay = 0; yavas = 0; goster('bekleyis'); aracGizle(); Ses.cal(SAHNELER[n - 1].ses); Ses.can(1);
    });
  }

  // ---- bir dakikayı hisset ----
  function hisBasla() {
    const n = no; tamEkran(); uyanik(true);
    karart(() => { b = { ...yeniB(n, 180, []), his: true, sozler: [{ t: 0.6, sur: 5, m: 'Bir dakika dolduğunu hissettiğinde ekrana dokun.' }] }; sahT = 0; kareSay = 0; yavas = 0; goster('bekleyis'); aracGizle(); Ses.cal(SAHNELER[n - 1].ses); Ses.can(1); });
  }
  function hisBitir() {
    if (!b || !b.his || b.gecen < 6) return; const sn = Math.round(b.gecen); b = null; Ses.can(1.5); Ses.sus(4); uyanik(false); durum = 'gecis'; if (!INCELE) { kayit.his = [...(kayit.his || []), sn].slice(-12); yaz(); gonder(); } const L = INCELE ? [sn] : kayit.his, fark = sn - 60;
    karart(() => {
      $('snNo').textContent = 'Bir dakikayı hisset'; $('snAd').textContent = `${sn} saniye`;
      $('snYazi').textContent = Math.abs(fark) <= 2 ? 'Tam bir dakikada dokundun.' : fark < 0 ? `Bir dakikaya ${-fark} saniye vardı. Zaman sana olduğundan uzun geldi.` : `Bir dakikayı ${fark} saniye geçtin. Zaman sana olduğundan kısa geldi.`;
      const X = (v) => 4 + Math.min(v, 120) / 120 * 92, c = $('cizgi'); c.className = 'his'; c.setAttribute('aria-label', `Denemelerin: ${L.join(', ')} saniye`); c.innerHTML = `<svg viewBox="0 0 100 96" preserveAspectRatio="none"><path d="M4 90H96" stroke="rgba(255,255,255,.35)" stroke-width="2" vector-effect="non-scaling-stroke"/><path d="M50 4V90" stroke="#f4ee2a" stroke-width="2" vector-effect="non-scaling-stroke"/>${L.map((v, i) => `<path d="M${X(v)} ${84 - (L.length - 1 - i) * 6.5}h.01" stroke="${i === L.length - 1 ? '#fff' : 'rgba(200,170,255,.75)'}" stroke-width="${i === L.length - 1 ? 15 : 9}" stroke-linecap="round" vector-effect="non-scaling-stroke"/>`).join('')}</svg><span style="left:50%">1 dakika</span><span style="left:4%;transform:none">0</span><span style="left:96%;transform:translateX(-100%)">2 dakika</span>`;
      $('snIz').hidden = L.length < 3; if (L.length >= 3) $('snIz').textContent = `Son ${L.length} denemede bir dakikan ortalama ${Math.round(L.reduce((a, v) => a + v, 0) / L.length)} saniye sürdü.`;
      const P = $('snDugme'); P.textContent = ''; dugme('Bir daha dene', hisBasla, 1); dugme('Bütün adımlar', () => { tamCik(); karart(anaEkran); }); goster('sonuc');
    });
  }
  const dugme = (m, f, y) => { const d = el('button', 'd ' + (y ? 'd-y' : 'd-s'), m); d.type = 'button'; d.onclick = f; $('snDugme').append(d); return d; };
  $('hisset').onclick = hisBasla;
  function dur(neden) { if (durum !== 'bekleyis') return; $('mlYazi').textContent = `${neden ? neden + ' ' : ''}${!b.his && b.gecen >= 60 ? `Şimdiye kadar ${Math.floor(b.gecen / 60)} dakika bekledin.` : 'Bekleyiş bıraktığın yerden sürer.'}${!b.his && tamMi() ? ' Adımdan çıkarsan bu da bir tam ekran çıkışı sayılır.' : ''}`; goster('mola'); $('mlDevam').focus({ preventScroll: true }); Ses.dur(); uyanik(false); }
  $('mlDevam').onclick = () => { tamEkran(); uyanik(true); Ses.surdur(); son = performance.now(); goster('bekleyis'); aracGizle(); };
  $('mlCik').onclick = () => { Ses.surdur(); if (b && !b.his) { if (tamMi() && ++b.cikis > CIKIS) return boz(b); yarimYaz(false); } b = null; tamCik(); anaEkran(); };
  /** Tam ekrandan çıkış sayılır. İkiye kadar bekleyiş kaldığı yerden sürer; üçüncüde adım biter ve nedeni söylenir. */
  function tamdanCikti() {
    if (!b || (durum !== 'bekleyis' && durum !== 'mola')) return; if (b.his) return dur('Tam ekrandan çıktın.');
    if (++b.cikis > CIKIS) return boz(b); if (durum === 'bekleyis') dur(''); yarimYaz(false);
    $('mlYazi').textContent = `Tam ekrandan ${b.cikis === 1 ? 'bir' : 'iki'} kez çıktın. ${b.cikis < CIKIS ? 'Bekleyiş bıraktığın yerden sürer. Üçüncü çıkışta bu adım baştan başlar.' : 'Bekleyiş bıraktığın yerden sürer, ama bir kez daha çıkarsan bu adım baştan başlar.'}`;
  }
  function boz({ n, gecen, sure }) {
    b = null; kayit.yarim = null; yaz(); Ses.surdur(); Ses.sus(1); uyanik(false); tamCik(); if (no !== n) sahneKur(n); const g = Math.floor(gecen / 60), s = Math.floor(gecen % 60);
    $('bzNo').textContent = `${n}. adım, ${SAHNELER[n - 1].ad}`; $('bzYazi').textContent = `Tam ekrandan üç kez çıktın. Bir adımda en çok iki çıkış var, çünkü her çıkış bekleyişi böler. ${[g ? g + ' dakika' : '', s ? s + ' saniye' : ''].filter(Boolean).join(' ') || '0 saniye'} beklemiştin; bu süre silindi. Geçtiğin öteki adımlar duruyor.`;
    $('bzBasla').onclick = () => basla(n, null, sure); goster('bozuldu'); $('bzBasla').focus({ preventScroll: true });
  }
  $('bzCik').onclick = anaEkran;

  let aracS; const aracGizle = () => { clearTimeout(aracS); document.body.dataset.arac = '0'; }, aracAc = () => { if (durum !== 'bekleyis') return; document.body.dataset.arac = '1'; $('tam').hidden = !!document.fullscreenElement || !document.fullscreenEnabled; clearTimeout(aracS); aracS = setTimeout(aracGizle, 2200); };
  let mx = 0, my = 0; addEventListener('pointermove', (e) => { if (Math.hypot(e.clientX - mx, e.clientY - my) > 6) { mx = e.clientX; my = e.clientY; aracAc(); } }); addEventListener('pointerdown', (e) => { if (durum === 'bekleyis' && b && b.his && !e.target.closest('#arac')) hisBitir(); else aracAc(); });
  $('durdur').onclick = () => dur(''); $('tam').onclick = () => { tamEkran(); $('tam').hidden = true; }; $('hzGeri').onclick = anaEkran;
  addEventListener('keydown', (e) => { if (e.key === 'Escape') { if (durum === 'bekleyis') dur(''); else if (durum === 'hazirlik') anaEkran(); } else if (e.key === ' ' && durum === 'bekleyis' && e.target === document.body) { e.preventDefault(); if (b.his) hisBitir(); else dur(''); } });
  document.addEventListener('visibilitychange', () => { if (document.hidden) dur('Sayfadan ayrıldın.'); });
  let tamdi = false; document.addEventListener('fullscreenchange', () => { const t = tamMi(); if (tamdi && !t) tamdanCikti(); tamdi = t; });

  // ---- soru ----
  function bitir() {
    Ses.can(1.5); Ses.sus(5); uyanik(false); kayit.yarim = null; durum = 'gecis';
    karart(() => soruSor());
  }
  function soruSor() {
    const s = SAHNELER[b.n - 1], gelen = [...new Set(b.olaylar.map((o) => o.ad))]; let L = [...gelen, ...karistir(s.canli.filter((k) => !gelen.includes(k)))]; const T = new Set(s.canli.flatMap((k) => [...Canlilar.yer(k)]));
    L = L.concat(karistir(Canlilar.hepsi.filter((k) => !L.includes(k) && [...Canlilar.yer(k)].some((y) => T.has(y))))).slice(0, 8); L = karistir(L); const cevap = [], k = $('secenek'); k.textContent = '';
    const tazele = () => {
      [...k.children].forEach((d) => { const m = cevap.filter((x) => x === d.dataset.ad).length; d.classList.toggle('var', m > 0); d.querySelector('b').hidden = !m; d.querySelector('b').textContent = m; d.setAttribute('aria-label', `${Canlilar.ad(d.dataset.ad)}${m ? `, ${m} kez seçildi` : ''}`); });
      const y = $('yuvalar'); y.textContent = ''; for (let i = 0; i < KAC; i++) { const d = el('button', 'yuva' + (cevap[i] ? ' dolu' : '')); d.type = 'button'; if (cevap[i]) { d.append(resim(cevap[i], 46)); d.setAttribute('aria-label', `${Canlilar.ad(cevap[i])} seçimini kaldır`); d.onclick = () => { cevap.splice(i, 1); tazele(); }; } else { d.disabled = true; d.textContent = i + 1; } y.append(d); }
      y.append(el('span', '', cevap.length < KAC ? (cevap.length ? `${KAC - cevap.length} seçim daha` : 'Gördüklerine dokun') : 'Değiştirmek için seçtiğine dokun')); $('srTamam').disabled = cevap.length < KAC;
    };
    L.forEach((ad) => { const d = el('button', 'sec'); d.type = 'button'; d.dataset.ad = ad; const r = el('b'); r.hidden = true; d.append(resim(ad, 72), r, document.createTextNode(Canlilar.ad(ad))); d.onclick = () => { if (cevap.length < KAC) { cevap.push(ad); tazele(); } }; k.append(d); });
    $('srTamam').onclick = () => sonuc(cevap); tazele(); goster('soru');
  }

  function sonuc(cevap) {
    const sure0 = b.sure, kalan = [...cevap], D = b.olaylar.map((o) => { const i = kalan.indexOf(o.ad); if (i < 0) return false; kalan.splice(i, 1); return true; }), dogru = D.filter(Boolean).length, tamam = dogru === KAC, n = b.n, s = SAHNELER[n - 1], ilk = tamam && !kayit.gecti[n];
    if (!INCELE) { kayit.toplam += b.sure; if (UYE) kayit.bekleyen += b.sure; if (tamam) { const e = kayit.gecti[n] || { deneme: 0 }; kayit.gecti[n] = { deneme: e.deneme + 1, zaman: Date.now() }; } } yaz(); gonder();
    const sonuncu = tamam && n === N;
    $('snNo').textContent = `${n}. adım, ${s.ad}`; $('snAd').textContent = sonuncu ? 'Beklemeyi biliyorsun' : tamam ? 'Üçünü de gördün' : dogru === 2 ? 'Biri kaçtı' : dogru === 1 ? 'Yalnızca birini yakaladın' : 'Bu kez üçü de kaçtı';
    $('snYazi').textContent = sonuncu ? `Altmış adım tamam. Toplam ${uzun(kayit.toplam)} boyunca yalnızca baktın.` : tamam ? (INCELE ? 'İnceleme modunda sonuç kaydedilmez.' : `${uzun(b.sure)} boyunca oradaydın.${ilk && n < N ? ` ${n + 1}. sahne açıldı.` : ''}`) : 'Aklın bir yere gitmiş olabilir, bu olur. Aşağıda ne zaman geldiklerini görebilirsin. Yeniden beklediğinde başka anlarda, başka yerlerde belirecekler.';
    const c = $('cizgi'); c.className = 'cizgi'; c.textContent = ''; c.setAttribute('aria-label', b.olaylar.map((o, i) => `${saat(o.t)} ${Canlilar.ad(o.ad)}${D[i] ? '' : ', kaçtı'}`).join('; ')); const olay = b.olaylar, sure = b.sure; b = null; goster('sonuc');
    // Yakın anlarda gelenlerin resimleri üst üste binmesin: resimler yana açılır, çizgi gerçek ana iner.
    const en = c.clientWidth, X = olay.map((o) => o.t / sure * en), Y = [...X]; for (let i = 1; i < Y.length; i++) Y[i] = Math.max(Y[i], Y[i - 1] + 62); for (let i = Y.length - 1, sag = en; i >= 0; i--) { Y[i] = Math.min(Y[i], sag); sag = Y[i] - 62; }
    const ns = 'http://www.w3.org/2000/svg', g = document.createElementNS(ns, 'svg'); c.append(g); olay.forEach((o, i) => { const d = el('div', 'olay' + (D[i] ? '' : ' kacti')); d.style.left = Y[i] + 'px'; d.append(resim(o.ad, 56), document.createTextNode(saat(o.t))); c.append(d); const l = document.createElementNS(ns, 'path'); l.setAttribute('d', `M${Y[i]} 60V66L${X[i]} 78V92`); if (!D[i]) l.setAttribute('class', 'kacti'); g.append(l); });
    $('snIz').textContent = s.iz; $('snIz').hidden = !tamam; const P = $('snDugme'); P.textContent = ''; const dg = dugme, toplam = sure0;
    if (tamam && n < N) dg(`${n + 1}. adıma geç`, () => karart(() => hazirla(n + 1)), 1); else if (!tamam) dg('Yeniden bekle', () => karart(() => hazirla(n)), 1);
    dg('Bütün adımlar', () => { tamCik(); karart(anaEkran); }); if (tamam) dg('Resmini indir', () => kartIndir(n, toplam, sonuncu));
    if (SITE && tamam && !UYE) { const a = el('a', 'd d-s', 'Kaydol, ilerlemen saklansın'); a.href = '/kayit?next=/oyun'; P.append(a); }
    if (UYE && tamam) { const a = el('a', 'd d-s', 'Toplulukta anlat'); a.href = `/topluluk/yeni?${new URLSearchParams({ kategori: 'deneyim', baslik: `Bekle ve Gör, ${n}. adım: ${dakika(n)} dakika bekledim` })}`; P.append(a); }
  }

  /** Paylaşmalık resim: sahnenin son hâli, adım ve süre. */
  async function kartIndir(n, sn, hepsi) {
    const c = el('canvas'); c.width = 1080; c.height = 1350; const x = c.getContext('2d'), z = new F.Zemin(1080, 1350); try { await document.fonts.load('800 80px Archivo'); } catch {}
    x.save(); x.scale(z.s, z.s); SAHNELER[n - 1].kur(z)(x, 40, hepsi ? 0.4 : 0.92); x.restore();
    const g = x.createLinearGradient(0, 560, 0, 1350); g.addColorStop(0, 'rgba(20,6,46,0)'); g.addColorStop(0.62, 'rgba(20,6,46,.82)'); g.addColorStop(1, 'rgba(20,6,46,.94)'); x.fillStyle = g; x.fillRect(0, 560, 1080, 790);
    try { x.fontStretch = 'expanded'; } catch {} x.textBaseline = 'alphabetic'; x.fillStyle = '#fff'; x.font = '800 78px Archivo, Arial'; const S = hepsi ? ['Altmış adımın', 'hepsini bekledim'] : [`${uzun(sn)}`, 'yalnızca baktım']; S.forEach((m, i) => x.fillText(m, 80, 1040 + i * 90));
    x.font = '500 36px Inter, Arial'; x.fillStyle = '#cfc3e6'; x.fillText(hepsi ? `Toplam ${uzun(kayit.toplam)}` : `${n}. adım, ${SAHNELER[n - 1].ad}`, 80, 1200); x.fillStyle = '#f4ee2a'; x.font = '700 34px Archivo, Arial'; x.fillText('Bekle ve Gör, Zaman Rehberi', 80, 1270);
    c.toBlob((bl) => { const a = el('a'); a.href = URL.createObjectURL(bl); a.download = `bekle-ve-gor-${n}-adim.png`; a.click(); setTimeout(() => URL.revokeObjectURL(a.href), 5000); }, 'image/png');
  }

  // ---- ses düğmeleri, ekran boyu, başlangıç ----
  const sesYaz = () => ['ses1', 'ses2'].forEach((i) => { $(i).innerHTML = kayit.ses ? IK.ses : IK.sessiz; $(i).setAttribute('aria-pressed', kayit.ses); $(i).setAttribute('aria-label', kayit.ses ? 'Sesi kapat' : 'Sesi aç'); });
  ['ses1', 'ses2'].forEach((i) => { $(i).onclick = () => { kayit.ses = !kayit.ses; Ses.ac(kayit.ses); sesYaz(); yaz(); }; }); Ses.ac(kayit.ses); sesYaz();
  let boyS; addEventListener('resize', () => { clearTimeout(boyS); boyS = setTimeout(() => sahneKur(no), 180); });
  if (SITE) {
    const kur = document.documentElement.dataset.kur; if (kur && /Windows/.test(navigator.userAgent)) { $('kur').querySelector('a').href = kur; $('kur').hidden = false; }
    $('marka').href = '/'; const k = $('uye'), bag = (m, href, sinif) => { const a = el('a', sinif); a.href = href; a.append(el('span', '', m)); k.append(a); }; k.hidden = false;
    if (UYE) bag(UYE.ad, '/uye/' + UYE.kullanici, 'profil'); else if (!CEVRIMDISI) { bag('Giriş yap', '/giris?next=/oyun', 'gir'); bag('Kaydol', '/kayit?next=/oyun', 'kayit'); }
  }
  if (INCELE) window.__oyun = { ilerle, olaylariKur, sozKur, kartIndir, get b() { return b; }, get durum() { return durum; }, get kalite() { return kalite; }, get kare() { return yavas; } };
  // Bekleyiş sürerken sayfa yenilendi ya da kapandıysa bu da tam ekrandan çıkmaktır.
  const y0 = kayit.yarim; let bozuk = false; if (y0 && y0.tam && !INCELE) { y0.tam = false; y0.cikis = (y0.cikis || 0) + 1; bozuk = y0.cikis > CIKIS; yaz(); }
  anaEkran(); if (bozuk) boz(y0); requestAnimationFrame(dongu);
})();
