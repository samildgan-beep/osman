// Sahnelerin ortak çizim araçları. Yükseklik her zaman 1000 birim, genişlik ekran oranına göre değişir.
// Bütün hareketler zamandan (t, saniye) ve bekleyişin ilerleyişinden (p, 0-1) hesaplanır; durum tutulmaz.
(() => {
  const TAU = Math.PI * 2, H = 1000;
  const sin = Math.sin, cos = Math.cos, abs = Math.abs, min = Math.min, max = Math.max;
  const lerp = (a, b, k) => a + (b - a) * k;
  const kis = (x, a = 0, b = 1) => min(b, max(a, x));
  const yum = (x, a = 0, b = 1) => { const k = kis((x - a) / (b - a)); return k * k * (3 - 2 * k); };
  const mod = (a, n) => ((a % n) + n) % n;
  function zar(s) { let a = (s * 2654435761) >>> 0 || 1; return (x = 1, y) => { a = (a + 0x6d2b79f5) | 0; let t = Math.imul(a ^ (a >>> 15), 1 | a); t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t; const v = ((t ^ (t >>> 14)) >>> 0) / 4294967296; return y === undefined ? v * x : x + v * (y - x); }; }
  function dalga(seed) { const r = zar(seed), v = Array.from({ length: 256 }, () => r()); return (x) => { const i = Math.floor(x), f = x - i, u = f * f * (3 - 2 * f); return lerp(v[i & 255], v[(i + 1) & 255], u) * 2 - 1; }; }
  const rgb = (h) => { h = h.slice(1); if (h.length === 3) h = [...h].map((c) => c + c).join(''); const n = parseInt(h, 16); return [n >> 16, (n >> 8) & 255, n & 255]; };
  const say = (h, a) => `rgba(${rgb(h)},${a})`;
  const hsl = (h) => { const [r, g, b] = rgb(h).map((v) => v / 255), M = max(r, g, b), m = min(r, g, b), l = (M + m) / 2, d = M - m; if (!d) return [0, 0, l]; return [(M === r ? ((g - b) / d + 6) % 6 : M === g ? (b - r) / d + 2 : (r - g) / d + 4) * 60, d / (1 - abs(2 * l - 1) || 1), l]; };
  const hex = (h, s, l) => { const a = s * min(l, 1 - l), f = (n) => { const k = (n + h / 30) % 12; return Math.round(255 * kis(l - a * max(-1, min(k - 3, 9 - k, 1)))).toString(16).padStart(2, '0'); }; return '#' + f(0) + f(8) + f(4); };
  /** İki rengi karıştırır. Karşıt renklerin ortası griye düşmesin diye ton çemberinde yürür, yeşilin üstünden geçmemeye çalışır. */
  const kar = (a, b, k) => {
    if (k <= 0) return a; if (k >= 1) return b; let [h1, s1, l1] = hsl(a), [h2, s2, l2] = hsl(b); if (s1 < 0.06) h1 = h2; if (s2 < 0.06) h2 = h1;
    let f = mod(h2 - h1 + 180, 360) - 180; const yesil = (h) => h > 75 && h < 165; if (abs(f) > 60 && !yesil(h1) && !yesil(h2)) { const y = mod(120 - h1, 360); if (f > 0 ? y < f : y - 360 > f) f += f > 0 ? -360 : 360; }
    return hex(mod(h1 + f * k, 360), lerp(s1, s2, k), lerp(l1, l2, k));
  };
  /** İki renk takımının tam ortasındaki takım. */
  const orta = (A, B) => (typeof A === 'string' ? (A[0] === '#' && B[0] === '#' ? kar(A, B, 0.5) : A) : Array.isArray(A) ? A.map((v, i) => orta(v, B[i])) : A && typeof A === 'object' ? Object.fromEntries(Object.keys(A).map((k) => [k, orta(A[k], B[k])])) : A);

  /** Tek bir ekran boyutu için tuval ölçüleri ve önceden boyanmış katmanlar. */
  class Zemin {
    constructor(pw, ph) { this.pw = pw; this.ph = ph; this.s = ph / H; this.W = pw / this.s; this.k = kis(this.W / 1500, 0.62, 1.1); this.dik = this.W < 800; }
    katman(boya) {
      const cv = document.createElement('canvas'); cv.width = this.pw; cv.height = this.ph;
      const c = cv.getContext('2d'); c.scale(this.s, this.s); boya(c);
      const f = (d, a = 1) => { if (a <= 0) return; d.globalAlpha = a; d.drawImage(cv, 0, 0, this.W, H); d.globalAlpha = 1; };
      f.cv = cv; return f;
    }
    /** Aynı resmi iki renk takımıyla boyar; p ilerledikçe birinden ötekine geçer. */
    gecis(boya, A, B) {
      const a = this.katman((c) => boya(c, A)), o = this.katman((c) => boya(c, orta(A, B))), b = this.katman((c) => boya(c, B));
      const f = (d, p) => { if (p < 0.5) { a(d); o(d, p * 2); } else { if (p < 1) o(d); b(d, p * 2 - 1); } };
      f.a = a; f.o = o; f.b = b; return f;
    }
    /** Suya yansıma: üstteki katmanı ince şeritlerle ters çevirir, şeritleri dalgalandırır. */
    yansi(c, k, y0, boy, t, p = 0, { a = 0.6, guc = 1, oran = 1, adim = 7, son = 0.45 } = {}) {
      const ciz = (f, al) => {
        const cv = f.cv, s = this.s; adim = max(1, Math.round(adim * s)) / s; y0 = Math.round(y0 * s) / s;
        for (let y = 0; y < boy; y += adim) {
          const d = y / boy, src = y0 - (y + adim) * oran; if (src < 0) break;
          const dx = (sin(t * 1.1 + y * 0.09) * 5 + sin(t * 0.7 + y * 0.031) * 9) * guc * (0.15 + d);
          c.globalAlpha = al * lerp(1, son, d);
          c.drawImage(cv, 0, src * s, cv.width, max(1, adim * oran * s), dx, y0 + y, this.W, adim);
        }
      };
      if (k.a) { if (p < 0.5) { ciz(k.a, a); if (p > 0) ciz(k.o, a * p * 2); } else { if (p < 1) ciz(k.o, a); if (p > 0.5) ciz(k.b, a * (p * 2 - 1)); } } else ciz(k, a);
      c.globalAlpha = 1;
    }
  }

  const grad = (c, y0, y1, st, x0 = 0, x1 = 0) => { const g = c.createLinearGradient(x0, y0, x1, y1); st.forEach((s, i) => (Array.isArray(s) ? g.addColorStop(s[0], s[1]) : g.addColorStop(i / (st.length - 1), s))); return g; };
  const dolu = (c, W, y0, y1, st) => { c.fillStyle = grad(c, y0, y1, st); c.fillRect(-20, y0, W + 40, y1 - y0); };

  // Renk geçişlerinde bant oluşmasın diye ince kum.
  let kumDoku;
  function kumla(c, W, a = 0.05) {
    if (!kumDoku) { kumDoku = document.createElement('canvas'); kumDoku.width = kumDoku.height = 256; const d = kumDoku.getContext('2d'), im = d.createImageData(256, 256), r = zar(7); for (let i = 0; i < im.data.length; i += 4) { const v = r() < 0.5 ? 0 : 255; im.data[i] = im.data[i + 1] = im.data[i + 2] = v; im.data[i + 3] = r() * 255; } d.putImageData(im, 0, 0); }
    c.save(); c.globalAlpha = a; c.fillStyle = c.createPattern(kumDoku, 'repeat'); c.fillRect(0, 0, W, H); c.restore();
  }

  const isikler = new Map();
  /** Yumuşak ışık lekesi. */
  function isik(c, x, y, r, renk, a = 1, ry = r) {
    let s = isikler.get(renk);
    if (!s) { s = document.createElement('canvas'); s.width = s.height = 128; const d = s.getContext('2d'), g = d.createRadialGradient(64, 64, 0, 64, 64, 64); g.addColorStop(0, say(renk, 1)); g.addColorStop(0.2, say(renk, 0.62)); g.addColorStop(0.5, say(renk, 0.2)); g.addColorStop(1, say(renk, 0)); d.fillStyle = g; d.fillRect(0, 0, 128, 128); isikler.set(renk, s); }
    if (a <= 0) return; c.globalAlpha = min(1, a); c.drawImage(s, x - r, y - ry, r * 2, ry * 2); c.globalAlpha = 1;
  }
  const daire = (c, x, y, r, renk) => { c.fillStyle = renk; c.beginPath(); c.arc(x, y, max(0, r), 0, TAU); c.fill(); };
  const oval = (c, x, y, rx, ry, renk, d = 0) => { c.fillStyle = renk; c.beginPath(); c.ellipse(x, y, max(0, rx), max(0, ry), d, 0, TAU); c.fill(); };
  function gunes(c, x, y, r, renk, hale = renk, a = 1) { isik(c, x, y, r * 5.5, hale, 0.55 * a); isik(c, x, y, r * 2.4, hale, 0.75 * a); c.globalAlpha = a; daire(c, x, y, r, renk); c.globalAlpha = 1; }
  function ay(c, x, y, r, renk = '#fff6df', golge = '#e6d3ea', a = 1) {
    isik(c, x, y, r * 4.5, renk, 0.35 * a); c.save(); c.globalAlpha = a; daire(c, x, y, r, renk); c.clip();
    [[-0.35, -0.2, 0.26], [0.3, 0.25, 0.34], [0.12, -0.45, 0.15], [-0.25, 0.45, 0.18], [0.55, -0.2, 0.13]].forEach(([a1, b, q]) => { c.fillStyle = golge; c.beginPath(); c.arc(x + a1 * r, y + b * r, q * r, 0, TAU); c.fill(); }); c.restore();
  }
  /** Titreyen yıldızlar. */
  function yildizlar(W, n, y1, seed, renk = '#fff') {
    const r = zar(seed), L = Array.from({ length: n }, () => [r(W), r() ** 1.3 * y1, r(0.7, 2.3), r(TAU), r(0.4, 1.6)]);
    return (c, t, a = 1) => { if (a <= 0) return; c.fillStyle = renk; for (const [x, y, b, f, h] of L) { c.globalAlpha = a * (0.35 + 0.65 * (0.5 + 0.5 * sin(t * h + f))) * (1 - y / y1 * 0.6); c.beginPath(); c.arc(x, y, b, 0, TAU); c.fill(); } c.globalAlpha = 1; };
  }

  /** Yumuşak tepe çizgisi. Dönen fonksiyon verilen x'teki yüksekliği söyler. */
  function tepeY(y, amp, f, seed) { const n = dalga(seed); return (x) => y - amp * (n(x * f) * 0.62 + n(x * f * 2.3 + 40) * 0.28 + n(x * f * 5.1 + 9) * 0.1); }
  function tepe(c, W, yf, renk, alt = H + 10) { c.fillStyle = Array.isArray(renk) ? grad(c, renk[2] ?? 300, renk[3] ?? alt, renk.slice(0, 2)) : renk; c.beginPath(); c.moveTo(-20, alt); for (let x = -20; x <= W + 20; x += 8) c.lineTo(x, yf(x)); c.lineTo(W + 20, alt); c.closePath(); c.fill(); }
  /** Köşeli dağ sırası: bir yüzü aydınlık, isteğe göre karlı. */
  function dag(c, W, { y, amp, gen = 260, seed, koyu, acik, kar: krl, alt = H, yon = 1, karPay = 0.42 }) {
    const r = zar(seed), T = []; let x = -gen * r(0.2, 0.9);
    while (x < W + gen) { T.push([x, y - amp * r(0.55, 1)]); x += gen * r(0.55, 1.05); }
    T.sort((a, b) => b[1] - a[1]);
    // Geridekiler önce: alçak doruklar öne düşer.
    T.reverse();
    for (const [px, py] of T) {
      const h = alt - py, g = gen * 1.05 * ((y - py) / amp + 0.35), q = zar(px * 13 + seed);
      const sol = [[px, py]], sag = [[px, py]], orta = [[px, py]];
      for (let i = 1; i <= 7; i++) { const k = i / 7, yy = py + (y - py + amp * 0.25) * k; sol.push([px - g * k * 0.8 - q(-14, 14) * (i < 7), yy + q(-8, 8)]); sag.push([px + g * k * 0.8 + q(-14, 14) * (i < 7), yy + q(-8, 8)]); orta.push([px + yon * g * (0.05 + 0.16 * k) * (i % 2 ? 1 : 0.1) , yy]); }
      const yol = (L, R) => { c.beginPath(); L.forEach(([a, b], i) => (i ? c.lineTo(a, b) : c.moveTo(a, b))); c.lineTo(L[7][0], alt); c.lineTo(R[7][0], alt); [...R].reverse().forEach(([a, b]) => c.lineTo(a, b)); c.closePath(); };
      yol(sol, sag); c.fillStyle = koyu; c.fill(); yol(yon > 0 ? sol : orta, yon > 0 ? orta : sag); c.fillStyle = acik; c.fill();
      if (krl) {
        const n = 3 + (karPay > 0.5), L = sol.slice(0, n), R = sag.slice(0, n), b = L[n - 1], d = R[n - 1];
        const alti = []; for (let i = 0; i <= 8; i++) { const k = i / 8; alti.push([lerp(b[0], d[0], k), lerp(b[1], d[1], k) + (i % 2 ? 1 : -1) * h * 0.022 * q(0.5, 1.6)]); }
        c.beginPath(); L.forEach(([a, z], i) => (i ? c.lineTo(a, z) : c.moveTo(a, z))); alti.forEach(([a, z]) => c.lineTo(a, z)); [...R].reverse().forEach(([a, z]) => c.lineTo(a, z)); c.closePath(); c.fillStyle = krl[1]; c.fill();
        c.save(); c.clip(); yol(yon > 0 ? sol : orta, yon > 0 ? orta : sag); c.fillStyle = krl[0]; c.fill(); c.restore();
      }
    }
  }
  /** Çam ağacı; x dipte ortası, y tabanı. */
  function cam(c, x, y, h, renk, kar2, r = zar(x * 7 + h)) {
    const g = h * r(0.36, 0.46), n = 6; c.fillStyle = renk; c.fillRect(x - h * 0.02, y - h * 0.12, h * 0.04, h * 0.13);
    c.beginPath(); c.moveTo(x, y - h);
    const sag = [], sol = [];
    for (let i = 1; i <= n; i++) { const k = i / n, w = (g / 2) * k ** 0.9, yy = y - h + h * 0.92 * k; sag.push([x + w * r(0.85, 1.1), yy], [x + w * 0.45, yy - h * 0.035]); sol.push([x - w * r(0.85, 1.1), yy], [x - w * 0.45, yy - h * 0.035]); }
    sag.forEach(([a, b]) => c.lineTo(a, b)); sol.reverse().forEach(([a, b]) => c.lineTo(a, b)); c.closePath(); c.fill();
    if (kar2) { c.fillStyle = kar2; for (let i = 1; i <= n; i++) { const k = i / n, w = (g / 2) * k ** 0.9, yy = y - h + h * 0.92 * k; c.beginPath(); c.moveTo(x - w * 0.05, yy - h * 0.13); c.quadraticCurveTo(x - w * 0.5, yy - h * 0.06, x - w * 0.95, yy - h * 0.005); c.quadraticCurveTo(x - w * 0.35, yy - h * 0.03, x + w * 0.25, yy - h * 0.045); c.closePath(); c.fill(); } }
  }
  function camlar(c, W, yf, n, h0, h1, renk, seed, kar2, secim = () => true) { const r = zar(seed), L = Array.from({ length: n }, (_, i) => [((i + r(0.1, 0.9)) / n) * (W + 60) - 30, r(h0, h1)]).filter(([x]) => secim(x)); for (const [x, h] of L) cam(c, x, yf(x) + 8, h, renk, kar2); }

  /** Üst üste binen kabartılardan bulut. */
  function bulut(c, x, y, g, ust, altR, seed, basik = 0.32) {
    const r = zar(seed), h = g * basik, n = 7; c.fillStyle = grad(c, y - h, y + h * 0.35, [ust, altR]); c.beginPath();
    for (let i = 0; i < n; i++) { const k = (i + 0.5) / n, q = sin(k * Math.PI), rr = h * (0.3 + 0.5 * q) * r(0.75, 1.15); const cx = x + (k - 0.5) * g * 0.86, cy = y - rr * 0.55 * q; c.moveTo(cx + rr, cy); c.arc(cx, cy, rr, 0, TAU); }
    c.moveTo(x + g / 2, y); c.ellipse(x, y, g / 2, h * 0.24, 0, 0, TAU); c.fill();
  }
  /** Yana doğru ağır ağır süzülen bulutlar. */
  function bulutlar(z, L, boya) {
    const S = L.map(([x, y, g, hiz, seed]) => { const k = document.createElement('canvas'), o = z.s; k.width = g * 1.15 * o; k.height = g * 0.62 * o; const c = k.getContext('2d'); c.scale(o, o); boya(c, g * 0.575, g * 0.42, g, seed); return { k, x: x * z.W, y, g, hiz }; });
    return (c, t, a = 1) => { c.globalAlpha = a; for (const b of S) { const w = b.g * 1.15, x = mod(b.x + t * b.hiz + w, z.W + w * 2) - w; c.drawImage(b.k, x - w / 2, b.y - b.g * 0.42, w, b.g * 0.62); } c.globalAlpha = 1; };
  }

  /** Su yüzeyinde yatay parıltılar. x: ışığın izi (yoksa her yere dağılır). */
  function piril(W, y0, y1, n, seed) {
    const r = zar(seed), L = Array.from({ length: n }, () => { const d = r() ** 1.5; return [r(-1, 1), y0 + 3 + d * (y1 - y0), d, r(TAU), r(0.5, 1.6), r()]; });
    return (c, t, renk, { x = null, gen = 60, a = 0.8, boy = 1 } = {}) => {
      c.fillStyle = renk;
      for (const [u, y, d, f, h, q] of L) {
        const al = a * kis(0.5 + 0.7 * sin(t * h + f)) * (x === null ? 0.7 : 1 - abs(u) * 0.75); if (al < 0.03) continue;
        const X = x === null ? (u + 1) / 2 * W + sin(t * 0.2 + f) * 12 : x + u * (gen * (0.35 + d * 2.1)) + sin(t * 0.5 + f) * 5 * d, w = (8 + 46 * d) * boy * (0.5 + q), h2 = 1 + d * 3.2;
        c.globalAlpha = al; c.beginPath(); c.ellipse(X, y, w, h2, 0, 0, TAU); c.fill();
      }
      c.globalAlpha = 1;
    };
  }
  /** Öndeki otlar: rüzgâr soldan sağa bir dalga hâlinde geçer. */
  function otlar(W, { n, yf, h0, h1, renkler, seed, kal = 3.2, guc = 1 }) {
    const r = zar(seed), G = renkler.map(() => []);
    for (let i = 0; i < n; i++) { const x = (i + r()) / n * (W + 40) - 20; G[i % renkler.length].push([x, r(h0, h1), r(TAU), r(-0.2, 0.2), r(0.6, 1.3)]); }
    const f = (c, t, p = 0, rr = renkler) => {
      G.forEach((L, i) => {
        c.fillStyle = Array.isArray(rr[i]) ? kar(rr[i][0], rr[i][1], p) : rr[i]; c.beginPath();
        for (const [x, h, q, e, w] of L) { const y = yf(x), b = f.egim(x, t, q, guc) + e, tx = x + h * b, ty = y - h * (1 - b * b * 0.28), k = kal * w; c.moveTo(x - k, y); c.quadraticCurveTo(x - k * 0.6 + h * b * 0.22, y - h * 0.55, tx, ty); c.quadraticCurveTo(x + k * 0.6 + h * b * 0.32, y - h * 0.5, x + k, y); }
        c.fill();
      });
    };
    f.egim = (x, t, q = 0, g = 1) => g * (0.12 + 0.3 * max(0, sin(x * 0.0042 - t * 0.62)) ** 2 + 0.05 * sin(t * 1.7 + q) + 0.05 * sin(x * 0.011 - t * 1.1));
    return f;
  }
  /** Havada sürüklenen parçacıklar: ciz(c, x, y, i, açı, boy) her biri için çağrılır. */
  function ucus(W, n, seed, { vx = 10, vy = 20, sal = 20, b0 = 3, b1 = 7, y0 = -40, y1 = H + 40 } = {}, ciz) {
    const r = zar(seed), L = Array.from({ length: n }, () => [r(W + 120), r(y1 - y0), r(TAU), r(0.6, 1.4), r(b0, b1)]);
    return (c, t, oran = 1) => { const m = n * oran; for (let i = 0; i < m && i < n; i++) { const [x, y, f, h, b] = L[i]; ciz(c, mod(x + t * vx * h, W + 120) - 60 + sin(t * 0.8 * h + f) * sal, y0 + mod(y + t * vy * h, y1 - y0), i, t * h + f, b); } };
  }
  /** Yukarıdan ya da yandan süzülen ışık demetleri. */
  function demetler(c, W, t, { x = 0.5, y = -420, n = 7, renk = '#ffffff', a = 0.16, boy = 1480, ac = 0.9, don = 0, gen = 0.05 }) {
    c.save(); c.globalCompositeOperation = 'lighter'; c.translate(W * x, y);
    for (let i = 0; i < n; i++) { const k = (i + 0.5) / n - 0.5, u = don + k * ac + sin(t * 0.13 + i * 1.9) * 0.03, w = gen * (0.6 + 0.5 * sin(i * 2.7) ** 2); c.save(); c.rotate(u); c.fillStyle = grad(c, 0, boy, [say(renk, a * (0.55 + 0.45 * sin(t * 0.31 + i * 2.1))), say(renk, 0)]); c.beginPath(); c.moveTo(-6, 0); c.lineTo(6, 0); c.lineTo(boy * w, boy); c.lineTo(-boy * w, boy); c.closePath(); c.fill(); c.restore(); }
    c.restore();
  }
  /** Yatay sis şeritleri. */
  function sis(c, W, t, L, renk) { for (const [y, h, a, v, f] of L) for (let i = 0; i < 4; i++) isik(c, mod(f * 300 + i * W * 0.42 + t * v, W * 1.7) - W * 0.35, y, W * 0.42, renk, a, h); }
  const petal = (c, x, y, b, a, renk) => { c.save(); c.translate(x, y); c.rotate(a); c.scale(1, 0.45 + 0.4 * abs(sin(a * 1.3))); c.fillStyle = renk; c.beginPath(); c.moveTo(-b, 0); c.quadraticCurveTo(0, -b, b, 0); c.quadraticCurveTo(0, b * 0.9, -b, 0); c.fill(); c.restore(); };
  /** Dallanan ağaç: dal uçlarını döndürür. */
  function agac(c, x, y, boy, aci, kal, renk, seed, kat = 7, ac = 0.42) {
    const r = zar(seed), uc = []; c.strokeStyle = renk; c.lineCap = 'round';
    (function dal(x0, y0, b, a, k, d) { const x1 = x0 + cos(a) * b, y1 = y0 + sin(a) * b, m = r(-0.16, 0.16); c.lineWidth = k; c.beginPath(); c.moveTo(x0, y0); c.quadraticCurveTo((x0 + x1) / 2 + cos(a + 1.57) * b * m, (y0 + y1) / 2 + sin(a + 1.57) * b * m, x1, y1); c.stroke(); if (d < 4) uc.push([x1, y1, d]); if (!d) return; const n = r() < 0.28 && d < kat - 1 ? 3 : 2; for (let i = 0; i < n; i++) dal(x1, y1, b * r(0.68, 0.86), a + (n === 2 ? (i ? 1 : -1) : i - 1) * ac * r(0.6, 1.35) + r(-0.1, 0.1), k * 0.68, d - 1); })(x, y, boy, aci, kal, kat);
    return uc;
  }

  /** Küçük bir resmi bir kez boyar, sonra istenen yere, boyda ve açıda basar. Ortası (0, 0) noktasıdır. */
  function damga(z, w, h, boya) {
    const o = z.s * 1.25, cv = document.createElement('canvas'); cv.width = max(2, Math.ceil(w * o)); cv.height = max(2, Math.ceil(h * o)); const c = cv.getContext('2d'); c.scale(o, o); c.translate(w / 2, h / 2); boya(c);
    return (d, x, y, b = 1, a = 1, r = 0) => { if (a <= 0 || b <= 0) return; d.globalAlpha = min(1, a); const W = w * b, Y = h * b; if (r) { d.save(); d.translate(x, y); d.rotate(r); d.drawImage(cv, -W / 2, -Y / 2, W, Y); d.restore(); } else d.drawImage(cv, x - W / 2, y - Y / 2, W, Y); d.globalAlpha = 1; };
  }
  /** Yana doğru sonsuza kadar kayan katman; resim g genişliğinde kendini yineler. */
  function kayan(z, g, boya) {
    const cv = document.createElement('canvas'); cv.width = Math.round(g * z.s); cv.height = z.ph; const c = cv.getContext('2d'); c.scale(cv.width / g, z.s); boya(c);
    return (d, x) => { const X = mod(-x, g); d.drawImage(cv, X - g, 0, g + 1, H); d.drawImage(cv, X, 0, g + 1, H); };
  }
  /** Tek alev dili: dibi (x, y), ucu yukarıda ve sürekli kıpırdar. */
  function alev(c, x, y, w, h, t, n, renk, a = 1) {
    const S = [], N = 16; for (let i = 0; i <= N; i++) { const k = i / N; S.push([x + (sin(t * 2.1 - k * 3.2) * 0.2 + n(t * 1.3 - k * 2.4) * 0.34) * w * k ** 1.3, y - h * k, w * 0.5 * (k < 0.3 ? 0.55 + 0.45 * sin(k / 0.3 * 1.57) : ((1 - k) / 0.7) ** 0.85 * (1 + 0.12 * sin(k * 9 - t * 3)))]); }
    c.globalAlpha = a; c.fillStyle = renk; c.beginPath(); S.forEach(([X, Y, b], i) => (i ? c.lineTo(X - b, Y) : c.moveTo(X - b, Y))); S.reverse().forEach(([X, Y, b]) => c.lineTo(X + b, Y)); c.quadraticCurveTo(x, y + w * 0.16, S[N][0] - S[N][2], y); c.fill(); c.globalAlpha = 1;
  }

  window.F = { damga, kayan, alev, TAU, H, sin, cos, abs, min, max, lerp, kis, yum, mod, zar, dalga, say, kar, Zemin, grad, dolu, kumla, isik, daire, oval, gunes, ay, yildizlar, tepeY, tepe, dag, cam, camlar, bulut, bulutlar, piril, otlar, ucus, demetler, sis, petal, agac };
})();
