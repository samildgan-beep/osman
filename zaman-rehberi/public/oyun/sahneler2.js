// 11-20. sahneler.
(() => {
  const { TAU, H, sin, cos, abs, min, max, lerp, kis, yum, mod, zar, dalga, say, kar, grad, dolu, kumla, isik, daire, oval, gunes, ay, yildizlar, tepeY, tepe, dag, camlar, cam, bulut, bulutlar, piril, otlar, ucus, demetler, sis, petal, agac } = F;
  const ekle = (o) => SAHNELER.push(o);

  ekle({
    ad: 'Lavanta Tarlası', odak: 'Sıraların birleştiği nokta', ders: 'Gözünü uzaktaki noktaya koy. Yakındakiler sallanırken sen orada kal.', iz: 'Sarı gök mora döndü.',
    ses: 'bahce', canli: ['kelebek', 'tavsan', 'ugur', 'balon', 'kirpi', 'ucurtma', 'salyangoz'], bolge: { g: [[0.08, 0.08, 0.92, 0.32]], k: [[0.12, 0.6, 0.88, 0.76]] },
    kur(z) {
      const { W, k } = z, U = 455, vx = W * 0.5;
      const ark = z.gecis((c, q) => {
        dolu(c, W, 0, U + 40, q.g); kumla(c, W); tepe(c, W, tepeY(420, 90, 0.0028, 41), q.t[0], 620); tepe(c, W, tepeY(448, 46, 0.004, 44), q.t[1], 620);
        c.fillStyle = q.y; c.fillRect(0, U, W, H); const N = 13, r = zar(5);
        for (let y = U + 3; y < H + 60; ) {
          const d = (y - U) / (H - U), b = 3 + d * 44; for (let i = -N; i <= N; i++) { const x = vx + i * (6 + d * W * (z.dik ? 0.3 : 0.17)); if (x < -120 || x > W + 120) continue; const g = 4 + d * W * (z.dik ? 0.105 : 0.06);
            c.fillStyle = q.l[0]; c.beginPath(); c.ellipse(x, y, g, b * 0.8, 0, 0, TAU); c.fill(); c.fillStyle = q.l[1]; c.beginPath(); c.ellipse(x - g * 0.12, y - b * 0.32, g * 0.84, b * 0.52, 0, 0, TAU); c.fill();
            for (let j = 0; j < 9; j++) { c.fillStyle = q.l[2 + (j % 2)]; const s = 0.8 + d * 5.5; c.beginPath(); c.ellipse(x + r(-1, 1) * g * 0.86, y - b * r(0.15, 0.95), s * 0.6, s, 0, 0, TAU); c.fill(); } }
          y += b * 0.52;
        }
        c.fillStyle = grad(c, U - 6, U + 70, [say(q.g[2], 0.75), say(q.g[2], 0)]); c.fillRect(0, U - 6, W, 76);
      }, { g: ['#ffc83d', '#ffb469', '#ff9ea0'], t: ['#7aa7d9', '#4d78bd'], y: '#3f7d5e', l: ['#5b2fb0', '#8a4fe0', '#b98aff', '#e2b6ff'] }, { g: ['#3a2a9c', '#b0489c', '#ff8f7a'], t: ['#5a4aa8', '#3a2f88'], y: '#243f5e', l: ['#31188a', '#5a2fb8', '#8a5ae6', '#c98aff'] });
      const ev = z.katman((c) => { const m = max(0.7, k), x = W * 0.76, y = 462; c.fillStyle = '#fff0dc'; c.fillRect(x, y - 46 * m, 88 * m, 48 * m); c.fillStyle = '#e8c3b0'; c.fillRect(x + 60 * m, y - 46 * m, 28 * m, 48 * m); c.fillStyle = '#e2563c'; c.beginPath(); c.moveTo(x - 9 * m, y - 44 * m); c.lineTo(x + 14 * m, y - 74 * m); c.lineTo(x + 76 * m, y - 74 * m); c.lineTo(x + 97 * m, y - 44 * m); c.fill(); c.fillStyle = '#4a3a8a'; c.fillRect(x + 14 * m, y - 32 * m, 11 * m, 15 * m); c.fillRect(x + 38 * m, y - 32 * m, 11 * m, 34 * m); for (const [dx, h] of [[-34, 120], [-58, 92], [122, 132], [146, 100]]) { c.fillStyle = '#2a5a6e'; c.beginPath(); c.ellipse(x + dx * m, y - h * m * 0.5, 12 * m, h * m * 0.54, 0, 0, TAU); c.fill(); } });
      const r = zar(9), dal = Array.from({ length: Math.round(W / 26) }, () => [r(W), r(170, 350) * max(0.7, k), r(TAU), r(-0.18, 0.18)]).sort((a, b) => b[1] - a[1]);
      const egim = otlar(W, { n: 1, yf: () => 0, h0: 1, h1: 2, renkler: ['#000'], seed: 1 }).egim;
      const bl = bulutlar(z, [[0.2, 130, 380 * k, 5, 4], [0.7, 210, 300 * k, 6, 9]], (c, x, y, g, s) => bulut(c, x, y, g, '#fff3d6', say('#ffd9b0', 0.12), s, 0.22));
      return (c, t, p) => {
        ark(c, p); if (p < 1) bl(c, t, 0.75 - p * 0.4); ev(c);
        for (const [x, h, f, e] of dal) { const b = egim(x, t, f) * 0.62 + e, tx = x + h * b, ty = H + 24 - h; c.strokeStyle = '#2f7a5c'; c.lineWidth = 3.4; c.beginPath(); c.moveTo(x, H + 20); c.quadraticCurveTo(x + h * b * 0.3, H - h * 0.5, tx, ty); c.stroke();
          for (let j = 0; j < 10; j++) { const q = j / 10, X = lerp(tx, x + h * b * 0.52, q * 0.75), Y = lerp(ty, H - h * 0.55, q * 0.75), g = 7 + q * 6; c.fillStyle = j % 2 ? kar('#7a3fe0', '#4a22a8', p) : kar('#a873ff', '#7440d8', p); c.beginPath(); c.ellipse(X - g * 0.7, Y, g, g * 0.62, 0.5, 0, TAU); c.ellipse(X + g * 0.7, Y, g, g * 0.62, -0.5, 0, TAU); c.fill(); } daire(c, tx, ty - 5, 5.5, kar('#e3c2ff', '#b98aff', p)); }
      };
    },
  });

  ekle({
    ad: 'Ateş Böcekleri', odak: 'Seçtiğin tek ışık', ders: 'Bir ateş böceği seç. Söndüğünde yerini koru; yeniden yandığında onu orada bul.', iz: 'Ormandaki ışıklar çoğaldı.',
    ses: 'gece', canli: ['baykus', 'geyik', 'kirpi', 'mantar', 'tilki', 'fener', 'salyangoz'], bolge: { k: [[0.12, 0.66, 0.88, 0.82]] },
    kur(z) {
      const { W, k } = z, m = max(0.72, k);
      const govde = (c, n, seed, renk, w0, w1, isikR) => { const r = zar(seed); for (let i = 0; i < n; i++) { const x = (i + r(0.15, 0.85)) / n * W, w = r(w0, w1) * m, e = r(-26, 26); c.fillStyle = renk; c.beginPath(); c.moveTo(x - w, H); c.quadraticCurveTo(x - w * 0.5, 760, x - w * 0.5 + e, -10); c.lineTo(x + w * 0.5 + e, -10); c.quadraticCurveTo(x + w * 0.5, 760, x + w, H); c.fill(); if (isikR) { c.fillStyle = isikR; c.beginPath(); c.moveTo(x + w * 0.55 + e * 0.2, 820); c.quadraticCurveTo(x + w * 0.42, 500, x + w * 0.4 + e, -10); c.lineTo(x + w * 0.5 + e, -10); c.quadraticCurveTo(x + w * 0.5, 760, x + w * 0.8, 880); c.fill(); }
        c.strokeStyle = renk; c.lineCap = 'round'; for (let j = 0; j < 3; j++) { const y = r(60, 460), yon = r() < 0.5 ? -1 : 1; c.lineWidth = w * 0.24; c.beginPath(); c.moveTo(x, y + 40); c.quadraticCurveTo(x + yon * 60 * m, y + 8, x + yon * r(90, 190) * m, y - r(30, 90)); c.stroke(); } } };
      const ark = z.gecis((c, q) => { dolu(c, W, 0, H, q); isik(c, W * 0.52, 430, 620, '#7dffd2', 0.5); isik(c, W * 0.52, 360, 280, '#f2ffd9', 0.55); kumla(c, W, 0.05); govde(c, Math.round(W / 88), 3, say('#17706f', 0.55), 12, 24); }, ['#0b3f52', '#1a8a83', '#0d4a52', '#061d30'], ['#14134a', '#3a3f9c', '#1c2a6a', '#070b2a']);
      const orta = z.katman((c) => { govde(c, Math.round(W / 190), 8, '#0a4350', 24, 40, '#1a7a78'); tepe(c, W, tepeY(780, 50, 0.005, 5), ['#0c4a50', '#062430', 740, H]); });
      const on = z.katman((c) => { govde(c, Math.max(2, Math.round(W / 560)), 21, '#04161f', 52, 78, '#0d3d48'); const y = tepeY(890, 44, 0.006, 12); tepe(c, W, y, '#04161f'); const r = zar(7); for (let i = 0; i < W / 34; i++) { const x = r(W), h = r(70, 170) * m; for (let j = -4; j <= 4; j++) { c.strokeStyle = j % 2 ? '#062b33' : '#0a3a40'; c.lineWidth = 5; c.lineCap = 'round'; c.beginPath(); c.moveTo(x, y(x) + 24); c.quadraticCurveTo(x + j * 11, y(x) - h * 0.75, x + j * 25, y(x) - h * 0.6 + abs(j) * 16); c.stroke(); } } });
      const r = zar(4), B = Array.from({ length: 84 }, () => [r(0.03, 0.97) * W, r(330, 930), r(TAU), r(TAU), r(0.5, 1.2), r(5, 11), r(0.35, 0.8)]);
      const boc = (c, t, n, q) => { for (let i = q; i < n; i += 2) { const [x, y, f, g, h, b, v] = B[i], X = x + sin(t * 0.21 * h + f) * 70 + sin(t * 0.53 + g) * 18, Y = y + cos(t * 0.17 * h + g) * 46 + sin(t * 0.7 + f) * 8, a = yum(sin(t * v + f), -0.1, 0.75); if (a < 0.02) continue; isik(c, X, Y, b * 6.5, i % 5 ? '#d8ff4a' : '#ffd23f', a * 0.8); daire(c, X, Y, b * 0.36, `rgba(255,255,220,${a})`); } };
      return (c, t, p) => { ark(c, p); sis(c, W, t, [[640, 110, 0.3, 7, 0.4], [760, 80, 0.28, -9, 1.3]], '#7fe8d8'); const n = lerp(16, 84, p); boc(c, t, n, 0); orta(c); boc(c, t, n, 1); on(c); };
    },
  });

  ekle({
    ad: 'Buzul Körfezi', odak: 'Yavaşça geçen buzdağı', ders: 'Buzdağı hareket ediyor ama göremiyorsun. Zaman da çoğu gün böyle geçer: fark edilmeden.', iz: 'Buzdağı körfezi baştan başa geçti.',
    ses: 'deniz', canli: ['penguen', 'fok', 'yunus', 'ayi', 'marti', 'gemi'], bolge: { g: [[0.1, 0.1, 0.9, 0.32]], s: [[0.08, 0.68, 0.92, 0.86]], k: [[0.42, 0.6, 0.62, 0.7]] },
    kur(z) {
      const { W, k } = z, U = 580, m = max(0.68, k);
      const gok = z.gecis((c, q) => { dolu(c, W, 0, U + 2, q.g); kumla(c, W); dag(c, W, { y: 560, amp: 190, gen: 330 * m, seed: 44, koyu: q.d[0], acik: q.d[1], kar: q.d[2], alt: U, karPay: 0.6 }); }, { g: ['#ffb4a8', '#ffc9d6', '#fff0dc'], d: ['#a78fe0', '#c9b1f2', ['#ffffff', '#ddd0ff']] }, { g: ['#7a6be8', '#ff9ec9', '#ffd8b8'], d: ['#6a5ac8', '#9a86e6', ['#ffe9f2', '#c0aef5']] });
      const buz = (g, h, s) => { const cv = document.createElement('canvas'), o = z.s; cv.width = g * 1.1 * o; cv.height = h * 1.75 * o; const c = cv.getContext('2d'); c.scale(o, o); const X = g * 0.55, Y = h * 1.05, r = zar(s), n = 6, UST = [];
        for (let i = 0; i <= n; i++) { const q = i / n; UST.push([X - g / 2 + q * g, Y - h * (0.16 + 0.84 * sin(q * Math.PI) ** 0.8 * r(0.55, 1)) * (i && i < n ? 1 : 0)]); }
        const zirve = UST.reduce((a, b) => (b[1] < a[1] ? b : a));
        c.fillStyle = grad(c, Y, Y + h * 0.68, [say('#1fd3e0', 0.7), say('#1fd3e0', 0)]); c.beginPath(); c.moveTo(X - g / 2, Y); c.lineTo(X - g * 0.33, Y + h * 0.4); c.lineTo(X - g * 0.05, Y + h * 0.66); c.lineTo(X + g * 0.27, Y + h * 0.42); c.lineTo(X + g / 2, Y); c.fill();
        c.fillStyle = '#e9fbff'; c.beginPath(); UST.forEach(([a, b]) => c.lineTo(a, b)); c.closePath(); c.fill();
        for (let i = 0; i < n; i++) { const [x0, y0] = UST[i], [x1, y1] = UST[i + 1], o2 = [lerp(x0, x1, r(0.3, 0.7)) + g * 0.04, Y - h * r(0.04, 0.2)]; c.fillStyle = ['#ffffff', '#c4f0fb', '#8fdcf2', '#5cc0ea', '#d9f7ff', '#7ccdf0'][(i + s) % 6]; c.beginPath(); c.moveTo(x0, y0); c.lineTo(x1, y1); c.lineTo(o2[0], o2[1]); c.fill(); c.fillStyle = ['#a9e6f8', '#6cc9ee', '#eefcff'][(i + s) % 3]; c.beginPath(); c.moveTo(x1, y1); c.lineTo(o2[0], o2[1]); c.lineTo(min(X + g / 2, x1 + g * 0.05), Y); c.lineTo(o2[0] - g * 0.12, Y); c.fill(); }
        c.fillStyle = 'rgba(255,190,190,.42)'; c.beginPath(); c.moveTo(zirve[0], zirve[1]); c.lineTo(zirve[0] - g * 0.13, Y - h * 0.32); c.lineTo(zirve[0] + g * 0.03, Y - h * 0.4); c.fill(); return [cv, g * 1.1, h * 1.75, Y]; };
      const B = [[buz(250 * m, 120 * m, 4), 0.12, 618, 0.1], [buz(330 * m, 180 * m, 9), 0.86, 655, -0.12], [buz(620 * m, 370 * m, 3), 0.02, 740, 0.92], [buz(170 * m, 60 * m, 6), 0.55, 850, 0.16], [buz(240 * m, 76 * m, 12), 0.9, 905, -0.2]];
      const pr = piril(W, U, 1000, 160, 5), izi = piril(W, U, 1000, 150, 15);
      return (c, t, p) => { gok(c, p); gunes(c, W * 0.66, lerp(250, 420, p), 46 * m, '#fff8e0', '#ffc0b0'); c.fillStyle = grad(c, U, H, [kar('#ffc9d2', '#ffa9b8', p), kar('#4fc6dc', '#6a78e0', p), kar('#1480b8', '#2a3fae', p)]); c.fillRect(0, U, W, H - U); z.yansi(c, gok, U, 220, t, p, { a: 0.55, son: 0 }); pr(c, t, '#ffffff', { a: 0.55 }); izi(c, t, '#fff3da', { x: W * 0.66, gen: 60, a: 0.8 });
        for (const [[cv, g, h, Y], x, y, v] of B) { const X = (x + p * v) * W, dy = sin(t * 0.55 + x * 9) * 5; c.drawImage(cv, X - g / 2, y - Y + dy, g, h); c.fillStyle = 'rgba(255,255,255,.7)'; c.beginPath(); c.ellipse(X, y + dy + 2, g * 0.46, 3.4, 0, 0, TAU); c.fill(); } };
    },
  });

  ekle({
    ad: 'Sonbahar Irmağı', odak: 'Akıntıdaki yapraklar', ders: 'Bir düşünce geldiğinde onu bir yaprağa koy, bırak aksın. Kovalamana da itmene de gerek yok.', iz: 'Gün altın rengine döndü.',
    ses: 'dere', canli: ['sincap', 'tilki', 'geyik', 'kirpi', 'mantar', 'gemi', 'baykus'], bolge: { k: [[0.04, 0.8, 0.14, 0.9], [0.66, 0.84, 0.95, 0.92]], s: [[0.36, 0.76, 0.6, 0.9]] },
    kur(z) {
      const { W, k } = z, U = 410, mer = (y) => { const d = (y - U) / (H - U); return W * (0.52 + 0.13 * sin(d * 5.2 + 0.4) * (0.3 + d)); }, gen = (y) => { const d = (y - U) / (H - U); return 10 + d ** 1.25 * W * (z.dik ? 0.36 : 0.25); };
      const irm = (c) => { c.beginPath(); for (let y = U; y <= H + 10; y += 10) c.lineTo(mer(y) - gen(y), y); for (let y = H + 10; y >= U; y -= 10) c.lineTo(mer(y) + gen(y), y); c.closePath(); };
      const ark = z.gecis((c, q) => {
        dolu(c, W, 0, U + 30, q.g); kumla(c, W); isik(c, W * 0.54, 330, 460, q.i, 0.8); dag(c, W, { y: 400, amp: 190, gen: 420 * max(0.7, k), seed: 52, koyu: q.d[0], acik: q.d[1], alt: U + 20 });
        c.fillStyle = grad(c, U, H, q.c); c.fillRect(0, U, W, H); irm(c); c.fillStyle = grad(c, U, H, q.s); c.fill(); c.save(); irm(c); c.clip(); c.strokeStyle = q.k; c.lineWidth = 16; irm(c); c.stroke(); c.restore();
        const r = zar(33), A = []; for (let i = 0; i < (z.dik ? 58 : 100); i++) { const y = U + 6 + r() ** 1.7 * 470, d = (y - U) / (H - U), yon = r() < 0.5 ? -1 : 1, x = mer(y) + yon * (gen(y) + (24 + d * 110) + r() ** 1.2 * W * 0.62); if (x > -80 && x < W + 80) A.push([x, y, d]); } A.sort((a, b) => a[1] - b[1]);
        for (const [x, y, d] of A) { const h = (46 + d * 430) * r(0.75, 1.15) * max(0.72, k), R = q.y[Math.floor(r(q.y.length))]; oval(c, x + h * 0.1, y + 3, h * 0.32, h * 0.05, 'rgba(40,10,40,.25)'); c.fillStyle = q.gv; c.fillRect(x - h * 0.022, y - h * 0.42, h * 0.044, h * 0.43); const n = 7; for (let kt = 0; kt < 3; kt++) { c.fillStyle = R[kt]; c.beginPath(); for (let j = 0; j < n; j++) { const a = j / n * TAU + kt, b = h * (0.21 - kt * 0.045), X = x + cos(a) * h * (0.17 - kt * 0.03) - kt * h * 0.03, Y = y - h * 0.62 + sin(a) * h * (0.23 - kt * 0.05) - kt * h * 0.045; c.moveTo(X + b, Y); c.arc(X, Y, b * r(0.75, 1.1), 0, TAU); } c.fill(); } }
      }, { g: ['#1f9fae', '#8ed8c8', '#fff0c0'], i: '#fff3b8', d: ['#5aa0b0', '#7fc0c0'], c: ['#e0a040', '#b0622a', '#5a2530'], s: ['#d9f5e0', '#2fa9b5', '#0d5f86'], k: 'rgba(255,240,200,.4)', gv: '#4a1f2a', y: [['#b8261f', '#e8482a', '#ff7a3d'], ['#d9731a', '#ff9d1f', '#ffc83d'], ['#c99a10', '#f2c81f', '#ffe96b'], ['#8a1a44', '#c22d5a', '#f0587a']] }, { g: ['#5a4aa8', '#f08a6a', '#ffdf8f'], i: '#ffd76b', d: ['#8a5a94', '#c07a90'], c: ['#d9862f', '#8a3f2a', '#3f1830'], s: ['#ffe2a0', '#e07a5a', '#5a3a86'], k: 'rgba(255,220,150,.4)', gv: '#35121f', y: [['#8f1a22', '#c9382a', '#f5683d'], ['#b8561a', '#ef861f', '#ffb83d'], ['#a87a10', '#dfae1f', '#ffdc5a'], ['#6a1440', '#a02556', '#d84a74']] });
      const r = zar(6), yap = Array.from({ length: 34 }, () => [r(), r(-0.75, 0.75), r(0.8, 1.25), r(TAU), r(8, 14), Math.floor(r(4))]), R = ['#ff7a3d', '#ffd23f', '#e8344a', '#ffa21f'];
      const diz = Array.from({ length: 70 }, () => [r(), r(-0.9, 0.9), r(0.7, 1.3), r(TAU)]);
      const hav = ucus(W, 34, 9, { vx: 22, vy: 58, sal: 52, b0: 7, b1: 13 }, (c, x, y, i, a, b) => petal(c, x, y, b, a, R[i % 4]));
      return (c, t, p) => { ark(c, p); c.strokeStyle = '#fff'; c.lineCap = 'round'; for (const [q, u, h, f] of diz) { const e = mod(q + t * 0.02 * h, 1), y = U + 8 + e * e * 600, d = (y - U) / (H - U), x = mer(y) + u * gen(y); c.globalAlpha = 0.5 * (0.5 + 0.5 * sin(t + f)); c.lineWidth = 1 + d * 3; c.beginPath(); c.moveTo(x - 4 - d * 20, y); c.lineTo(x + 4 + d * 20, y + d * 3); c.stroke(); } c.globalAlpha = 1;
        for (const [q, u, h, f, b, i] of yap) { const e = mod(q + t * 0.017 * h, 1), y = U + 10 + e * e * 640, d = (y - U) / (H - U), x = mer(y) + (u + 0.1 * sin(t * 0.4 + f)) * gen(y) * 0.92, s = b * (0.22 + d * 1.25); c.globalAlpha = kis(e * 8); oval(c, x + 2, y + s * 0.3, s * 0.95, s * 0.35, 'rgba(20,30,70,.3)'); petal(c, x, y, s, 0.5 * sin(t * 0.3 + f) + f, R[i]); } c.globalAlpha = 1; hav(c, t); };
    },
  });

  ekle({
    ad: 'Bulut Denizi', odak: 'Bulutların kıyıya vurması', ders: 'Yükseğe çıkınca her şey yavaşlar. Omuzlarını bırak, çeneni gevşet, bak.', iz: 'Güneş indi, yıldızlar göründü.',
    ses: 'ruzgar', canli: ['kartal', 'balon', 'ucurtma', 'kelebek', 'fener', 'marti'], bolge: { g: [[0.08, 0.08, 0.92, 0.48]] },
    kur(z) {
      const { W, k } = z, m = max(0.7, k);
      const gok = z.gecis((c, q) => { dolu(c, W, 0, 700, q); kumla(c, W); }, ['#3fa0e8', '#a8a0f0', '#ffb8c0', '#ffe6a8'], ['#140f4a', '#4a2a94', '#c94f94', '#ff9a6b']), yl = yildizlar(W, 240, 480, 14);
      const sira = (y, b, ust, alt, seed) => { const g = W + 600, cv = document.createElement('canvas'), o = z.s; cv.width = Math.ceil(g * o); cv.height = 420 * o; const c = cv.getContext('2d'); c.scale(o, o); const r = zar(seed), n = Math.round(g / (b * 0.62)), D = Array.from({ length: n }, (_, i) => [i / n * g, r(0.62, 1.25) * b, r(-0.3, 0.3) * b]); c.fillStyle = grad(c, 20, 360, [ust, alt]); c.beginPath(); for (const [x, q, dy] of D) for (const X of [x - g, x, x + g]) { c.moveTo(X + q, 150 + dy); c.arc(X, 150 + dy, q, 0, TAU); } c.rect(0, 150, g, 280); c.fill(); for (let i = 0; i < n * 2; i++) { const [x, q, dy] = D[i % n], X = x + r(-30, 30), Y = 150 + dy + (i < n ? q * 0.5 : q * 1.25), R = q * r(0.5, 0.85); c.fillStyle = grad(c, Y - R, Y + R * 0.6, [say(ust, 0.75), say(ust, 0)]); c.beginPath(); c.arc(X, Y, R, 0, TAU); c.fill(); } return (c2, t, v, dy) => { const X = mod(t * v, g); c2.drawImage(cv, X - g, y - 150 + dy, g, 420); c2.drawImage(cv, X, y - 150 + dy, g, 420); }; };
      const S = [[600, 46, '#fff0dc', '#f0b8d8', '#f58fa0', '#9a4fa8', 3], [668, 62, '#ffe6ea', '#c8a8ec', '#d8709c', '#6a3a9c', 5], [750, 84, '#ffffff', '#a99aec', '#a85aa8', '#452a86', 7], [846, 96, '#f7eeff', '#a49cee', '#8a4ea6', '#3a2278', 9], [946, 104, '#ffffff', '#8a86e4', '#6a3f9c', '#20155a', 12]].map(([y, b, a1, a2, b1, b2, s]) => [sira(y, b, a1, a2, s), sira(y, b, b1, b2, s)]);
      const ada = [[0.23, 520, 230, 170, 61], [0.77, 600, 330, 250, 65], [0.44, 700, 150, 120, 71]].map(([x, y, h, g, s]) => z.gecis((c, q) => { const r = zar(s), X = x * W, G = g * m, Y0 = y - h * m, Y1 = y + 230; [[0.62, 0.42, -0.62], [0.7, 0.34, 0.68], [1.1, 1, 0]].forEach(([gg, hh, dx]) => { const cx = X + dx * G, ty = lerp(y + 40, Y0, hh), w = G * gg, L = [], R = [], O = []; for (let i = 0; i <= 8; i++) { const e = i / 8, yy = lerp(ty, Y1, e); L.push([cx - w * e ** 0.85 - (i ? r(-12, 14) : 0), yy]); R.push([cx + w * e ** 0.85 + (i ? r(-12, 14) : 0), yy]); O.push([cx + (i % 2 ? 0.17 : 0.02) * w * e, yy]); } const yol = (A, B) => { c.beginPath(); A.forEach(([a, b]) => c.lineTo(a, b)); [...B].reverse().forEach(([a, b]) => c.lineTo(a, b)); c.closePath(); }; yol(L, R); c.fillStyle = q[0]; c.fill(); yol(L, O); c.fillStyle = q[1]; c.fill(); const kn = hh === 1 ? 3 : 2, kr = (A, B, renk) => { c.beginPath(); A.slice(0, kn).forEach(([a, b]) => c.lineTo(a, b)); const [a0, b0] = A[kn - 1], [a1, b1] = B[kn - 1]; for (let i = 1; i < 5; i++) c.lineTo(lerp(a0, a1, i / 5), lerp(b0, b1, i / 5) + (i % 2 ? 24 : -9) * m); B.slice(0, kn).reverse().forEach(([a, b]) => c.lineTo(a, b)); c.closePath(); c.fillStyle = renk; c.fill(); }; kr(O, R, q[3]); kr(L, O, q[2]); }); }, ['#6a5ac0', '#9a80dc', '#ffffff', '#d5c5f5'], ['#2c1a66', '#5a2f8c', '#ffc0c8', '#a070c0']));
      return (c, t, p) => { gok(c, p); yl(c, t, yum(p, 0.5, 1)); gunes(c, W * 0.5, lerp(330, 640, p), 66 * m, '#fff7d0', '#ffb36b');
        const ka = (i, v, dy) => { S[i][0](c, t, v, dy); if (p > 0) { c.globalAlpha = p; S[i][1](c, t, v, dy); c.globalAlpha = 1; } };
        ka(0, 6, sin(t * 0.21) * 6); ada[0](c, p); ka(1, -9, sin(t * 0.17 + 1) * 9); ada[1](c, p); ka(2, 13, sin(t * 0.19 + 2) * 12); ada[2](c, p); ka(3, -19, sin(t * 0.15 + 3) * 13); ka(4, 26, sin(t * 0.13 + 4) * 15); };
    },
  });

  ekle({
    ad: 'Bambu Ormanı', odak: 'Gövdelerin arasından süzülen ışık', ders: 'Bambular esner ama yerinden kalkmaz. Kıpırdama isteği gelirse esnet, kalkma.', iz: 'Işık bir yandan ötekine geçti.',
    ses: 'ruzgar', canli: ['kelebek', 'kurbaga', 'fener', 'salyangoz', 'tavsan', 'ugur', 'semsiye'], bolge: { g: [[0.3, 0.2, 0.7, 0.55]], k: [[0.22, 0.76, 0.78, 0.88]] },
    kur(z) {
      const { W, k } = z, m = max(0.7, k);
      const ark = z.gecis((c, q) => { dolu(c, W, 0, H, q); kumla(c, W); }, ['#f2ffb0', '#a5f08a', '#3fcf96', '#0c6a63'], ['#ffe08a', '#ffb45a', '#d98a4a', '#5a4a4a']);
      const sap = (n, w0, w1, R, seed, ort = 0) => { const r = zar(seed), L = []; for (let i = 0; i < n; i++) { const u = (i + r(0.15, 0.85)) / n; if (ort && abs(u - 0.5) < ort) continue; L.push([u * W, r(w0, w1) * m, r(TAU), r(-0.02, 0.02), r(100, 170) * m, r()]); }
        return L.map(([x, w, f, e, bog, q]) => { const g = 330 * m, o = z.s, cv = document.createElement('canvas'); cv.width = g * o; cv.height = 1080 * o; const c = cv.getContext('2d'); c.scale(o, o); const X = g / 2; c.fillStyle = grad(c, 0, 0, [R[1], R[0], R[2]], X - w, X + w); c.fillRect(X - w, 0, w * 2, 1080); for (let y = bog * q; y < 1080; y += bog) { c.fillStyle = R[2]; c.fillRect(X - w * 1.13, y, w * 2.26, max(3, w * 0.22)); c.fillStyle = R[1]; c.fillRect(X - w * 1.13, y + max(3, w * 0.22), w * 2.26, max(2, w * 0.12)); }
          const r2 = zar(x + seed); for (let j = 0; j < 4; j++) { const y = r2(20, 620), yon = r2() < 0.5 ? -1 : 1; c.strokeStyle = R[2]; c.lineWidth = max(1.5, w * 0.14); const ex = X + yon * r2(60, 120) * m, ey = y - r2(20, 60) * m; c.beginPath(); c.moveTo(X + yon * w, y); c.lineTo(ex, ey); c.stroke(); for (let a = 0; a < 6; a++) { const lx = lerp(X + yon * w, ex, 0.4 + a * 0.12), ly = lerp(y, ey, 0.4 + a * 0.12), u = (yon > 0 ? 0 : Math.PI) + (a % 2 ? 0.75 : -0.1) * yon + r2(-0.2, 0.2), b = r2(34, 62) * m; c.fillStyle = [R[3], R[1], R[0]][a % 3]; c.save(); c.translate(lx, ly); c.rotate(u); c.beginPath(); c.moveTo(0, 0); c.quadraticCurveTo(b * 0.4, -b * 0.16, b, 0); c.quadraticCurveTo(b * 0.4, b * 0.16, 0, 0); c.fill(); c.restore(); } }
          return (d, t) => { d.save(); d.translate(x, 1040); d.rotate(e + sin(t * 0.4 + f) * 0.009 + sin(t * 0.23 + x * 0.003) * 0.008); d.drawImage(cv, -g / 2, -1080, g, 1080); d.restore(); }; }); };
      const K1 = sap(Math.round(W / 62), 7, 12, ['#8fe08a', '#c4f5a0', '#5fc488', '#b2ee8a'], 3), K2 = sap(Math.round(W / 120), 14, 22, ['#35b56a', '#8fe36b', '#14805c', '#6fd45f'], 5, 0.07), K3 = sap(Math.round(W / 190), 28, 42, ['#0d6a4c', '#2fa866', '#053b38', '#1f8f5c'], 8, 0.24);
      const yer = z.katman((c) => { const y = tepeY(905, 40, 0.006, 3); tepe(c, W, y, ['#0c5a48', '#042a2c', 860, H]); const r = zar(2); for (let i = 0; i < 130; i++) { const x = r(W); petal(c, x, y(x) + r(14, 90), r(8, 16), r(TAU), ['#7fd45f', '#d6e85a', '#2f9c66'][i % 3]); } });
      const yap = ucus(W, 26, 5, { vx: 12, vy: 42, sal: 60, b0: 9, b1: 16 }, (c, x, y, i, a, b) => petal(c, x, y, b, a, ['#e6f76b', '#8fe05f', '#fff3a0'][i % 3]));
      return (c, t, p) => { ark(c, p); isik(c, W * lerp(0.25, 0.75, p), 150, 560, '#ffffe0', 0.8); K1.forEach((f) => f(c, t)); demetler(c, W, t, { x: lerp(0.1, 0.9, p), n: 8, renk: kar('#fbffc0', '#ffdc90', p), a: 0.5, ac: 0.75, don: lerp(-0.42, 0.42, p) }); K2.forEach((f) => f(c, t)); yer(c); demetler(c, W, t + 40, { x: lerp(0.1, 0.9, p), n: 5, renk: '#fff6b0', a: 0.22, ac: 0.6, don: lerp(-0.42, 0.42, p) }); yap(c, t); K3.forEach((f) => f(c, t)); };
    },
  });

  ekle({
    ad: 'Gelgit', odak: 'Köpüğün kumda durduğu çizgi', ders: 'Dalga gelir, durur, çekilir. En çok o durduğu ana bak. Zamanın nefes aldığı yer orası.', iz: 'Deniz yükseldi, kumsal daraldı.',
    ses: 'deniz', canli: ['yengec', 'yildiz', 'kaplumbaga', 'semsiye', 'marti', 'kum', 'fok'], bolge: { k: [[0.08, 0.72, 0.92, 0.9]], g: [[0.08, 0.1, 0.92, 0.3]] },
    kur(z) {
      const { W } = z, n1 = dalga(4), n2 = dalga(9), n3 = dalga(15);
      const kum = z.katman((c) => { dolu(c, W, 0, H, ['#ffb49a', '#ffc9a0', '#ffe0b0']); const r = zar(7); for (let i = 0; i < 1500; i++) { c.globalAlpha = r(0.15, 0.5); daire(c, r(W), r(300, H), r(0.8, 2.4), ['#e08a70', '#fff4d9', '#c9709a'][i % 3]); } c.globalAlpha = 1; for (let i = 0; i < 22; i++) isik(c, r(W), r(500, H), r(90, 240), i % 2 ? '#ffd0c0' : '#f59a94', 0.35, r(16, 44)); kumla(c, W, 0.05); });
      const den = z.katman((c) => { dolu(c, W, 0, H, ['#0b3f9c', '#0f86c4', '#1fc4c8', '#5ce6cf']); kumla(c, W, 0.04); });
      const egri = (x, t, s) => 34 * n1(x * 0.0042 + s) + 17 * n2(x * 0.011 + s * 3 + t * 0.03) + 6 * n3(x * 0.03 - t * 0.1 + s);
      const serit = (c, y, t, s, alt) => { c.beginPath(); c.moveTo(-10, alt); for (let x = -10; x <= W + 10; x += 9) c.lineTo(x, y + egri(x, t, s)); c.lineTo(W + 10, alt); c.closePath(); };
      const r = zar(8), kop = Array.from({ length: 520 }, () => [r(W), r(), r(1.5, 7), r(TAU)]), ag = Array.from({ length: 80 }, () => [r(W), r(-60, 400), r(36, 120), r(TAU), r(0.5, 1.2)]);
      return (c, t, p) => {
        kum(c); const T = 11, u = mod(t / T, 1), git = 0.5 - 0.5 * cos(u * TAU), taban = lerp(395, 610, p), y = taban + git * 115 - 58, islak = taban + 57 + 8 * sin(t * 0.1), s = Math.floor(t / T + 0.0) * 0;
        serit(c, islak + 16, t * 0.2, s, -10); c.fillStyle = 'rgba(190,96,110,.38)'; c.fill(); if (u > 0.5) { serit(c, lerp(islak, y, 0.45), t * 0.4, s + 0.2, -10); c.fillStyle = 'rgba(255,226,214,.32)'; c.fill(); }
        c.save(); serit(c, y, t, s, -10); c.clip(); den(c); c.fillStyle = grad(c, y - 210, y + 40, [say('#8ff5dc', 0), say('#b5ffe8', 0.75)]); c.fillRect(0, y - 210, W, 300);
        c.strokeStyle = '#c9fff0'; c.lineWidth = 2; for (const [x, yy, b, f, h] of ag) { const Y = yy * (taban / 400), a = 0.16 + 0.14 * sin(t * 0.5 * h + f); if (a <= 0) continue; c.globalAlpha = a; c.beginPath(); for (let i = 0; i <= 30; i++) { const q = i / 30 * TAU; c.lineTo(x + cos(q) * b * (1 + 0.24 * sin(q * 3 + f + t * 0.3)) + sin(t * 0.2 + f) * 16, Y + sin(q) * b * 0.42 * (1 + 0.24 * cos(q * 2 + f + t * 0.25))); } c.stroke(); } c.globalAlpha = 1;
        for (let i = 1; i <= 3; i++) { const v = mod(u + i / 3, 1), Y = lerp(taban - 330, y - 26, v), a = sin(v * Math.PI) * 0.85; c.globalAlpha = a; c.strokeStyle = '#fff'; c.lineWidth = 3 + 11 * v; c.beginPath(); for (let x = -10; x <= W + 10; x += 9) c.lineTo(x, Y + egri(x, t, s + i) * (0.7 + v * 0.3)); c.stroke(); c.globalAlpha = a * 0.28; c.lineWidth = 34 * v; c.stroke(); } c.globalAlpha = 1; c.restore();
        c.strokeStyle = '#ffffff'; c.lineJoin = 'round'; c.lineWidth = 13 - git * 5; c.globalAlpha = 0.95; c.beginPath(); for (let x = -10; x <= W + 10; x += 9) c.lineTo(x, y - 5 + egri(x, t, s)); c.stroke(); c.fillStyle = '#fff';
        for (const [x, q, b, f] of kop) { c.globalAlpha = 0.85 * (0.45 + 0.55 * sin(t * 0.8 + f)) * (1 - q * 0.8); if (c.globalAlpha < 0.02) continue; c.beginPath(); c.arc(x, y - 8 + egri(x, t, s) - q * q * 95 * (0.4 + git), b * (1 - q * 0.5), 0, TAU); c.fill(); } c.globalAlpha = 1;
      };
    },
  });

  ekle({
    ad: 'Günebakanlar', odak: 'Güneşe dönen başlar', ders: 'Çiçeklerin döndüğünü göremezsin, ama dönerler. On sekiz dakika sonra bunu kendi gözünle bileceksin.', iz: 'Bütün başlar öteki yana döndü.',
    ses: 'bahce', canli: ['ugur', 'kelebek', 'balon', 'ucurtma', 'tavsan', 'leylek', 'kirpi'], bolge: { g: [[0.1, 0.1, 0.9, 0.36]], k: [[0.1, 0.5, 0.9, 0.6]] },
    kur(z) {
      const { W, k } = z, U = 500, m = max(0.7, k);
      const ark = z.katman((c) => { dolu(c, W, 0, U + 40, ['#2f6bf0', '#7ab6ff', '#ffd9ea', '#fff0d0']); kumla(c, W); tepe(c, W, tepeY(480, 80, 0.003, 71), '#8f8fe6', 640); tepe(c, W, tepeY(502, 40, 0.004, 76), '#5f9fc0', 640); c.fillStyle = grad(c, U + 10, H, ['#7ac04a', '#1f7a4a', '#0b3f3a']); c.fillRect(0, U + 14, W, H); const r = zar(4); for (let y = U + 18; y < 800;) { const d = (y - U) / 300, s = 3 + d * 24; for (let x = r(-s * 2, 0); x < W + s; x += s * 2.05) { const X = x + r(-s, s) * 0.5; c.fillStyle = d > 0.35 ? '#2c8a48' : '#5aac48'; c.beginPath(); c.ellipse(X, y + s * 1.2, s * 0.9, s * 1.1, 0, 0, TAU); c.fill(); c.fillStyle = ['#ffb81f', '#ffd23f', '#ff9d1f'][Math.floor(r(3))]; c.beginPath(); c.ellipse(X, y, s, s * 0.88, 0, 0, TAU); c.fill(); c.fillStyle = '#6a2a2a'; c.beginPath(); c.ellipse(X, y, s * 0.42, s * 0.38, 0, 0, TAU); c.fill(); } y += s * 1.05; } });
      const r = zar(17), F2 = []; const n = z.dik ? 5 : 9; for (let i = 0; i < n; i++) { const on = i % 2; F2.push({ x: (i + 0.5 + r(-0.2, 0.2)) / n * W, y: on ? r(745, 820) : r(590, 680), b: (on ? r(98, 122) : r(66, 84)) * m, f: r(TAU), on }); } F2.sort((a, b) => a.y - b.y);
      const bl = bulutlar(z, [[0.1, 180, 420 * k, 6, 3], [0.55, 110, 520 * k, 4.5, 8], [0.85, 270, 280 * k, 7, 13]], (c, x, y, g, s) => bulut(c, x, y, g, '#ffffff', say('#ffe6f2', 0.25), s, 0.27));
      const cicek = (c, { x, y, b, f }, t, yon) => {
        const sal = sin(t * 0.6 + f) * 9, X = x + sal, Y = y + sin(t * 0.5 + f) * 3; c.strokeStyle = '#1c7a42'; c.lineWidth = b * 0.17; c.lineCap = 'round'; c.beginPath(); c.moveTo(x, H + 30); c.quadraticCurveTo(x - sal, (Y + H) / 2, X, Y); c.stroke(); c.lineWidth = b * 0.05; c.strokeStyle = '#4fc05a'; c.beginPath(); c.moveTo(x - b * 0.04, H + 30); c.quadraticCurveTo(x - sal - b * 0.04, (Y + H) / 2, X - b * 0.04, Y); c.stroke();
        [[1, 0.52], [-1, 0.72]].forEach(([s, q]) => { const ly = lerp(Y, H + 40, q); c.fillStyle = s > 0 ? '#2fa352' : '#1f8a4a'; c.save(); c.translate(x - sal * 0.5, ly); c.rotate(s * (0.35 + sin(t * 0.6 + f + s) * 0.05)); c.beginPath(); c.moveTo(0, 0); c.quadraticCurveTo(s * b * 0.5, -b * 0.62, s * b * 1.35, -b * 0.12); c.quadraticCurveTo(s * b * 0.6, b * 0.42, 0, 0); c.fill(); c.restore(); });
        const ez = 1 - abs(yon) * 0.34, dx = yon * b * 0.2; c.save(); c.translate(X, Y); c.rotate(yon * 0.14); c.scale(ez, 1);
        for (let kt = 0; kt < 2; kt++) for (let i = 0; i < 20; i++) { const a = (i + kt * 0.5) / 20 * TAU, g = b * (kt ? 0.94 : 1.1) * (1 + 0.05 * sin(i * 7.3)); c.fillStyle = kt ? (i % 3 ? '#ffd42a' : '#ffe45c') : i % 2 ? '#ff9a14' : '#ffad1f'; c.save(); c.rotate(a); c.beginPath(); c.moveTo(b * 0.3, -b * 0.1); c.quadraticCurveTo(g * 0.75, -b * 0.21, g, 0); c.quadraticCurveTo(g * 0.75, b * 0.21, b * 0.3, b * 0.1); c.fill(); c.restore(); }
        daire(c, dx, 0, b * 0.5, '#4a1a26'); daire(c, dx * 1.2, 0, b * 0.42, '#7a3020'); c.fillStyle = '#c9702a'; for (let i = 0; i < 70; i++) { const a = i * 2.39996, q = Math.sqrt(i / 70) * b * 0.4; c.beginPath(); c.arc(dx * 1.2 + cos(a) * q, sin(a) * q, b * 0.021, 0, TAU); c.fill(); } daire(c, dx * 1.35, 0, b * 0.13, '#3a1420'); c.restore();
      };
      return (c, t, p) => { ark(c); const sx = lerp(0.08, 0.92, p) * W, sy = 330 - sin(p * Math.PI) * 215; gunes(c, sx, sy, 58 * m, '#fffbe0', '#ffe08a'); bl(c, t, 0.9); if (p < 0.25) isik(c, 0, 400, W * 0.7, '#ffb27a', (0.25 - p) * 1.6); if (p > 0.72) isik(c, W, 400, W * 0.8, '#ff7a6b', (p - 0.72) * 1.9); for (const f of F2) cicek(c, f, t, kis((sx - f.x) / (W * 0.45), -1, 1)); };
    },
  });

  ekle({
    ad: 'Derin Deniz', odak: 'Karanlıkta atan ışık', ders: 'Burada saat yok, gün yok. Yine de bir ritim var: ışığın atışı. Nefesini ona bırak.', iz: 'Mavi ışık pembeye döndü.',
    ses: 'derin', canli: ['denizanasi', 'balik', 'ahtapot', 'kaplumbaga', 'denizati', 'yildiz'], bolge: { d: [[0.1, 0.14, 0.9, 0.56]] },
    kur(z) {
      const { W, k } = z, m = max(0.7, k), r = zar(23);
      const ark = z.katman((c) => { dolu(c, W, 0, H, ['#0a2a78', '#0c1458', '#120a3c', '#0a0422']); isik(c, W * 0.5, -120, W * 0.7, '#2f8fff', 0.5, 430); kumla(c, W, 0.05); tepe(c, W, tepeY(800, 190, 0.0035, 6), '#0d0b40'); tepe(c, W, tepeY(880, 130, 0.006, 9), '#0a062e'); });
      const on = z.katman((c) => { tepe(c, W, tepeY(955, 50, 0.007, 18), '#05021a'); });
      const pl = Array.from({ length: 230 }, () => [r(W), r(H), r(0.8, 3), r(TAU), r(0.4, 1.4)]);
      const boru = Array.from({ length: Math.round(W / 74) }, (_, i) => ({ x: (i + r(0.1, 0.9)) * 74, h: r(110, 330) * m, w: r(9, 17) * m, f: r(TAU), q: i % 3 }));
      const lif = Array.from({ length: Math.round(W / 250) + 1 }, (_, i) => ({ x: (i + 0.5) / (Math.round(W / 250) + 1) * W + r(-50, 50), y: 965, n: 13, b: r(130, 210) * m, f: r(TAU) }));
      const R0 = ['#2af5ff', '#4d8bff', '#38ffc0'], R1 = ['#ff4fd0', '#a64dff', '#ff8a5f'];
      return (c, t, p) => {
        ark(c); const nab = 0.5 + 0.5 * sin(t * TAU / 9), ren = [0, 1, 2].map((i) => kar(R0[i], R1[i], p)); isik(c, W * 0.5, 900, W * 0.75, ren[1], 0.3 + 0.3 * nab, 400);
        c.save(); c.globalCompositeOperation = 'lighter'; for (const [x, y, b, f, h] of pl) { const X = mod(x + sin(t * 0.11 * h + f) * 50, W), Y = mod(y - t * 5 * h, H), a = 0.35 + 0.65 * sin(t * h + f) ** 2; isik(c, X, Y, b * 5, ren[0], a * 0.7); } c.restore();
        for (const { x, h, w, f, q } of boru) { const a = 0.35 + 0.65 * (0.5 + 0.5 * sin(t * TAU / 9 - x * 0.004)), N = 9, S = []; for (let i = 0; i <= N; i++) { const e = i / N; S.push([x + sin(t * 0.5 + f + e * 2.4) * 26 * e * e, 975 - h * e]); } c.lineCap = 'round'; c.strokeStyle = kar('#101048', ren[q], 0.25 + 0.2 * a); c.lineWidth = w; c.beginPath(); S.forEach(([X, Y]) => c.lineTo(X, Y)); c.stroke(); S.forEach(([X, Y], i) => { if (i > 1) { const u = 0.5 + 0.5 * sin(t * 1.4 - i * 0.7 + f); isik(c, X, Y, w * 1.9, ren[q], a * u * 0.9); daire(c, X, Y, w * 0.2, `rgba(255,255,255,${a * u})`); } }); const [X, Y] = S[N]; isik(c, X, Y, w * 6, ren[q], a * 0.8); daire(c, X, Y, w * 0.62, ren[q]); daire(c, X, Y, w * 0.3, '#fff'); }
        for (const { x, y, n, b, f } of lif) { const a = 0.4 + 0.6 * (0.5 + 0.5 * sin(t * TAU / 9 - x * 0.004)); isik(c, x, y - b * 0.4, b * 1.5, ren[2], a * 0.5); for (let i = 0; i < n; i++) { const u = -1.57 + (i - (n - 1) / 2) * 0.17, s = sin(t * 0.7 + f + i * 0.5) * 0.16, ex = x + cos(u + s) * b, ey = y + sin(u + s) * b; c.strokeStyle = ren[(i % 2) * 2]; c.globalAlpha = 0.35 + 0.55 * a; c.lineWidth = 5 * m; c.beginPath(); c.moveTo(x + (i - n / 2) * 5, y + 20); c.quadraticCurveTo(x + cos(u) * b * 0.55, y + sin(u) * b * 0.6, ex, ey); c.stroke(); c.globalAlpha = 1; isik(c, ex, ey, 24 * m, ren[(i % 2) * 2], a); daire(c, ex, ey, 4.4 * m, '#fff'); } } on(c);
      };
    },
  });

  ekle({
    ad: 'Kar Ormanı', odak: 'Pencerenin ışığı', ders: 'Karın sesi yoktur. Yirmi dakika boyunca sen de hiçbir şey söyleme, kendi içinden bile.', iz: 'Gece bitti, sabah pembesi geldi.',
    ses: 'gece', canli: ['tilki', 'geyik', 'baykus', 'tavsan', 'penguen', 'fener', 'ayi'], bolge: { k: [[0.08, 0.72, 0.92, 0.86]] },
    kur(z) {
      const { W, k } = z, m = max(0.72, k), ex = W * (z.dik ? 0.56 : 0.6), ey = 706;
      const ark = z.gecis((c, q) => { dolu(c, W, 0, 720, q.g); kumla(c, W); dag(c, W, { y: 560, amp: 260, gen: 400 * m, seed: 83, koyu: q.d[0], acik: q.d[1], kar: [q.d[2], q.d[3]], alt: 720 }); const y1 = tepeY(600, 60, 0.004, 21); camlar(c, W, y1, 46, 60, 150, q.c[0], 9); tepe(c, W, y1, q.k[0]); const y2 = tepeY(675, 44, 0.004, 25); camlar(c, W, y2, 24, 130, 260, q.c[1], 14, q.k[1], (x) => abs(x - ex) > 150 * m); tepe(c, W, y2, [q.k[1], q.k[2], 620, 900]); }, { g: ['#0d1450', '#2b3a94', '#7a6ad0'], d: ['#25307e', '#3b49a4', '#a9b8f5', '#5f70c8'], c: ['#1a2470', '#111a58'], k: ['#4a5cc0', '#8fa3f0', '#5a6cd0'] }, { g: ['#6aa8f0', '#f5a8c8', '#ffe0b8'], d: ['#8a80cc', '#b8a4e0', '#fff0f2', '#d0c0ee'], c: ['#5a5aa8', '#33408c'], k: ['#c4b8f0', '#fff0f5', '#cdbcf0'] });
      const ev = z.katman((c) => { c.save(); c.translate(ex, ey); c.scale(m, m); c.fillStyle = grad(c, -90, 0, ['#7a3a3a', '#4a2038']); c.fillRect(-92, -86, 184, 96); c.strokeStyle = 'rgba(30,8,30,.4)'; c.lineWidth = 3; for (let i = 0; i < 6; i++) { c.beginPath(); c.moveTo(-92, -74 + i * 15); c.lineTo(92, -74 + i * 15); c.stroke(); } c.fillStyle = '#5a2a3a'; c.fillRect(38, -196, 26, 80); c.fillStyle = '#3a1838'; c.beginPath(); c.moveTo(-118, -76); c.lineTo(0, -168); c.lineTo(118, -76); c.fill(); c.fillStyle = '#eef2ff'; c.beginPath(); c.moveTo(-126, -78); c.quadraticCurveTo(-60, -140, 0, -186); c.quadraticCurveTo(60, -140, 126, -78); c.quadraticCurveTo(100, -84, 84, -92); c.quadraticCurveTo(40, -118, 0, -152); c.quadraticCurveTo(-44, -116, -84, -92); c.quadraticCurveTo(-104, -84, -126, -78); c.fill(); c.fillRect(34, -204, 34, 11); c.fillStyle = '#ffd35a'; c.fillRect(-66, -62, 42, 38); c.fillRect(26, -62, 42, 38); c.fillStyle = '#3a1838'; c.fillRect(-47, -62, 4, 38); c.fillRect(-66, -45, 42, 4); c.fillRect(45, -62, 4, 38); c.fillRect(26, -45, 42, 4); c.fillStyle = '#2f1230'; c.fillRect(-15, -58, 30, 68); c.restore(); });
      const on = z.gecis((c, q) => { const y = tepeY(800, 44, 0.0035, 33), y2 = tepeY(925, 34, 0.004, 37); tepe(c, W, y, [q[0], q[1], 760, 980]); camlar(c, W, y2, 11, 330 * m, 520 * m, q[2], 41, q[0], (x) => abs(x / W - 0.55) > 0.3); tepe(c, W, y2, [q[0], q[1], 880, 1080]); }, ['#c4d0ff', '#6f82de', '#0a1040'], ['#ffffff', '#e0c8f0', '#28306e']);
      const kr = [[1.6, 3, 30, 90], [2.8, 5, 52, 80], [4.5, 8.5, 86, 46]].map(([b0, b1, vy, n], i) => ucus(W, n, 40 + i, { vx: 12 + i * 8, vy, sal: 26, b0, b1 }, (c, x, y, j, a, b) => { c.moveTo(x + b, y); c.arc(x, y, b, 0, TAU); }));
      return (c, t, p) => { ark(c, p); const kat = (i, a) => { c.fillStyle = '#fff'; c.globalAlpha = a; c.beginPath(); kr[i](c, t); c.fill(); c.globalAlpha = 1; }; kat(0, 0.6);
        for (let i = 0; i < 14; i++) { const u = mod(i / 14 + t * 0.028, 1); isik(c, ex + 51 * m + sin(u * 5 + t * 0.2) * 26 * u + u * 70, ey - 204 * m - u * 280, 14 + u * 66, kar('#b8bff5', '#ffffff', p), 0.4 * (1 - u)); } ev(c);
        const s = (0.85 + 0.1 * sin(t * 2.3) + 0.05 * sin(t * 5.1)) * lerp(1, 0.45, p); [-45, 47].forEach((d) => isik(c, ex + d * m, ey - 43 * m, 130 * m, '#ffc23f', 0.62 * s)); isik(c, ex, ey + 46 * m, 260 * m, '#ffc55a', 0.5 * s, 60 * m); kat(1, 0.8); on(c, p); kat(2, 0.92); };
    },
  });
})();
