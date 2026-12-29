// 21-30. sahneler.
(() => {
  const { TAU, H, sin, cos, abs, min, max, lerp, kis, yum, mod, zar, dalga, say, kar, grad, dolu, kumla, isik, daire, oval, gunes, ay, yildizlar, tepeY, tepe, dag, camlar, cam, bulut, bulutlar, piril, otlar, ucus, demetler, sis, petal, agac } = F;
  const ekle = (o) => SAHNELER.push(o);

  ekle({
    ad: 'Uyuyan Yanardağ', odak: 'Lavın nabzı', ders: 'Sıkılma da lav gibidir: yükselir, parlar, sonra soğur. Yükselince kaçma, soğumasını izle.', iz: 'Lav yamaçtan göle kadar indi.',
    ses: 'derin', canli: ['kartal', 'balon', 'kum', 'kaplumbaga', 'tilki', 'fener', 'ucurtma'], bolge: { g: [[0.06, 0.1, 0.32, 0.42], [0.68, 0.1, 0.94, 0.42]], k: [[0.06, 0.84, 0.94, 0.93]] },
    kur(z) {
      const { W, k } = z, U = 690, X = W * 0.5, Y = 285, g = min(W * 0.62, 640), sagY = (e) => Y + (U - Y) * e, yari = (e) => 62 + g * (0.16 * e + 0.84 * e ** 1.9);
      const ark = z.gecis((c, q) => {
        dolu(c, W, 0, U + 4, q); isik(c, X, Y, 620, '#ff5a3d', 0.75, 420); kumla(c, W, 0.05); dag(c, W, { y: 670, amp: 170, gen: 300 * max(0.7, k), seed: 90, koyu: '#3a1052', acik: '#5c1a63', alt: U + 2 });
        c.fillStyle = grad(c, Y, U, ['#6d1f5c', '#36104f', '#1f0a3d']); c.beginPath(); c.moveTo(X - 62, Y); for (let i = 0; i <= 5; i++) c.lineTo(X - 62 + i * 24.8, Y + (i % 2 ? 10 : 0) + (i === 0 || i === 5 ? 0 : 6)); const r = zar(6); for (let i = 1; i <= 14; i++) c.lineTo(X + yari(i / 14) + r(-7, 7), sagY(i / 14)); for (let i = 14; i >= 1; i--) c.lineTo(X - yari(i / 14) + r(-7, 7), sagY(i / 14)); c.fill();
        c.fillStyle = 'rgba(255,120,130,.17)'; c.beginPath(); c.moveTo(X - 62, Y); for (let i = 1; i <= 14; i++) c.lineTo(X - yari(i / 14), sagY(i / 14)); for (let i = 14; i >= 1; i--) c.lineTo(X - yari(i / 14) * 0.62 + r(-26, 26), sagY(i / 14)); c.fill();
        c.strokeStyle = 'rgba(15,4,40,.35)'; c.lineWidth = 4; for (let i = 0; i < 26; i++) { const e = r(0.15, 0.85), x = X + r(-0.85, 0.85) * yari(e); c.beginPath(); c.moveTo(x, sagY(e)); c.quadraticCurveTo(x + (x - X) * 0.09, sagY(e + 0.06), x + (x - X) * 0.2, sagY(e + 0.13)); c.stroke(); }
      }, ['#12083d', '#5a1158', '#d42f55', '#ff9a4a'], ['#050524', '#25104f', '#7a1f63', '#e8553f']);
      const yl = yildizlar(W, 170, 380, 3), r = zar(31);
      const kol = [[0.05, 1.05, 11], [-0.34, 0.8, 8], [0.42, 0.7, 7]].map(([e, son, w]) => { const P = []; let s = e * 60; for (let i = 0; i <= 30; i++) { const q = i / 30; s += r(-9, 9) + e * 12 * (1 + q * 1.8); P.push([X + s, Y + 10 + (U + 10 - Y) * q]); } return { P, son, w }; });
      const kiv = ucus(W, 60, 12, { vx: 5, vy: -48, sal: 38, b0: 1.5, b1: 3.8, y0: 60, y1: 800 }, (c, x, y, i, a, b) => { const q = kis(1 - abs(x - X) / (W * 0.42)) * kis((y - 60) / 300); if (q > 0.03) { isik(c, x, y, b * 6, '#ff8a3d', q * (0.5 + 0.5 * sin(a * 3))); daire(c, x, y, b * 0.7, `rgba(255,235,170,${q})`); } });
      const on = z.katman((c) => { tepe(c, W, (x) => 915 - 90 * abs(x / W - 0.5) + 12 * sin(x * 0.02) + 7 * sin(x * 0.051), '#0f0528'); });
      return (c, t, p) => {
        ark(c, p); yl(c, t, 0.3 + p * 0.6); const nab = 0.6 + 0.4 * sin(t * TAU / 8);
        for (let i = 0; i < 26; i++) { const u = mod(i / 26 + t * 0.011, 1), x = X + u * u * W * 0.36 + sin(i * 2.4 + t * 0.12) * 40 * (0.3 + u), y = Y - 12 - u * 270; isik(c, x, y, 48 + u * 175, kar(kar('#ff7a5a', '#8a3a86', kis(u * 2.2)), '#4a2a74', p * 0.6), 0.5 * (1 - u) ** 0.8, 40 + u * 95); }
        isik(c, X, Y + 4, 190, '#ffb03d', 0.9 * nab, 90); c.lineCap = c.lineJoin = 'round'; oval(c, X, Y + 6, 56, 9, '#ffe27a');
        for (const { P, son, w } of kol) { const boy = kis(lerp(0.3, son, p)) * 30, L = P.slice(0, Math.ceil(boy) + 1); [[w * 3.4, 'rgba(255,70,40,.28)'], [w * 1.7, '#ff4a26'], [w * 0.9, '#ff9a2a'], [w * 0.38, '#fff0a0']].forEach(([lw, renk], i) => { c.strokeStyle = renk; c.globalAlpha = i ? 0.75 + 0.25 * nab : nab; c.lineWidth = lw * (0.9 + 0.15 * nab); c.beginPath(); L.forEach(([a, b]) => c.lineTo(a, b)); c.stroke(); }); c.globalAlpha = 1; for (let i = 0; i < 5; i++) { const u = mod(i / 5 + t * 0.045, 1) * (L.length - 1), [a, b] = L[Math.floor(u)]; isik(c, a, b, w * 4.5, '#ffd45a', 0.55); } }
        c.fillStyle = grad(c, U, H, ['#a02a58', '#3a1258', '#0f0630']); c.fillRect(0, U, W, H - U); z.yansi(c, ark, U, 280, t, p, { a: 0.62, oran: 1.45, son: 0.15 }); for (let i = 0; i < 24; i++) { const y = U + 5 + i * 9, a = (0.75 - i * 0.026) * nab; c.globalAlpha = max(0, a); c.fillStyle = i % 3 ? '#ff7a35' : '#ffd05a'; c.beginPath(); c.ellipse(X + sin(t * 0.9 + i * 1.3) * (6 + i * 1.7), y, (26 + 30 * abs(sin(i * 2.1 + t * 0.3))) * (1 + i * 0.05), 2.4 + i * 0.09, 0, 0, TAU); c.fill(); } c.globalAlpha = 1; kiv(c, t); on(c);
      };
    },
  });

  ekle({
    ad: 'Açılan Nilüfer', odak: 'Çiçeğin ortası', ders: 'Bir çiçeği çekerek açamazsın. Yalnızca orada olursun ve o açılır.', iz: 'Kapalı tomurcuk sonuna kadar açıldı.',
    ses: 'gol', canli: ['kurbaga', 'ugur', 'kelebek', 'kaplumbaga', 'gemi', 'balik', 'salyangoz'], bolge: { s: [[0.06, 0.16, 0.26, 0.84], [0.74, 0.16, 0.94, 0.84]], g: [[0.06, 0.1, 0.94, 0.2]] },
    kur(z) {
      const { W, k } = z, X = W * 0.5, Y = 560, B = min(330, W * 0.46);
      const su = z.gecis((c, q) => { c.fillStyle = q[2]; c.fillRect(0, 0, W, H); isik(c, X, Y - 60, max(W * 0.7, 700), q[0], 1, 760); isik(c, W * 0.12, 120, 500, q[1], 0.6); isik(c, W * 0.9, 900, 560, q[1], 0.6); kumla(c, W, 0.05); }, ['#157a86', '#3a2f94', '#07243f'], ['#ff9a8a', '#a23f9e', '#3a1f6e']);
      const yp = z.katman((c) => { const r = zar(16); for (let i = 0; i < (z.dik ? 12 : 20); i++) { const a = i / (z.dik ? 12 : 20) * TAU, x = X + cos(a) * (B * 1.25 + r(0, W * 0.36)), y = Y + sin(a) * (B * 0.95 + r(0, 230)), b = r(60, 135) * max(0.7, k); oval(c, x + 8, y + 12, b, b * 0.62, 'rgba(3,10,40,.4)'); c.save(); c.translate(x, y); c.scale(1, 0.62); c.rotate(r(TAU)); c.fillStyle = grad(c, -b, b, [['#1fae8a', '#0c5a6a'], ['#5fd28a', '#1a7a6e'], ['#8a5ac8', '#3a2a86']][i % 3]); c.beginPath(); c.moveTo(0, 0); c.arc(0, 0, b, 0.2, TAU - 0.2); c.fill(); c.strokeStyle = 'rgba(255,255,255,.2)'; c.lineWidth = 2; for (let j = 1; j < 12; j++) { const u = 0.2 + j / 12 * (TAU - 0.4); c.beginPath(); c.moveTo(0, 0); c.lineTo(cos(u) * b * 0.92, sin(u) * b * 0.92); c.stroke(); } c.restore(); } });
      const toz = ucus(W, 70, 5, { vx: 5, vy: -11, sal: 30, b0: 1.4, b1: 4 }, (c, x, y, i, a, b) => isik(c, x, y, b * 4.5, '#ffe9a0', 0.35 + 0.35 * sin(a * 2)));
      const KAT = [[15, 1.08, ['#d81f7e', '#ff6fb0'], 0], [13, 0.93, ['#ee3f94', '#ff94c6'], 0.16], [11, 0.76, ['#ff66ac', '#ffb9dc'], 0.32], [9, 0.58, ['#ff94c8', '#ffd9ec'], 0.48], [7, 0.4, ['#ffc0de', '#fff3f9'], 0.62]];
      return (c, t, p) => {
        su(c, p); c.strokeStyle = '#d6fff6'; for (let i = 0; i < 7; i++) { const u = mod(t * 0.045 + i / 7, 1); c.globalAlpha = 0.4 * (1 - u); c.lineWidth = 3 * (1 - u) + 0.6; c.beginPath(); c.ellipse(X, Y + 60, B * (0.6 + u * 2.2), B * (0.36 + u * 1.35), 0, 0, TAU); c.stroke(); } c.globalAlpha = 1; yp(c); oval(c, X, Y + B * 0.42, B * 1.02, B * 0.36, 'rgba(4,10,50,.42)');
        const nef = sin(t * TAU / 10) * 0.025;
        KAT.forEach(([n, uz, [r0, r1], gec], kt) => {
          const ac = kis(yum(p, gec * 0.75, 0.42 + gec * 0.92) * 0.94 + 0.06 + nef), P = []; for (let i = 0; i < n; i++) { const a = -Math.PI + (i + 0.5) / n * TAU + kt * 0.3; P.push(a); } P.sort((a, b) => sin(a) - sin(b));
          const on = kt; for (const a of P) {
            // Kapalıyken yapraklar dik durur, açıldıkça yana yatar.
            const ya = cos(a), de = sin(a), yat = ac * (1 - kt * 0.09), ux = X + ya * B * uz * lerp(0.14, 1, yat), uy = Y + 90 - on * 9 - B * uz * lerp(1.12, 0.32, yat) + de * B * uz * lerp(0.06, 0.52, yat), kx = X + ya * B * 0.1, ky = Y + 92 - on * 13 + de * B * 0.07, w = B * uz * lerp(0.24, 0.23, yat), dx = ux - kx, dy = uy - ky, L = Math.hypot(dx, dy) || 1, nx = -dy / L * w, ny = dx / L * w, sis2 = lerp(0.12, 0.05, yat) * L;
            c.fillStyle = grad(c, ky, uy, [kar('#c21a72', r0, yat), kar('#ff7ab8', r1, yat * 0.85 + 0.15)], kx, ux); c.beginPath(); c.moveTo(kx, ky); c.bezierCurveTo(kx + dx * 0.25 + nx * 1.15 + ya * sis2, ky + dy * 0.2 + ny * 1.15, kx + dx * 0.72 + nx + ya * sis2, ky + dy * 0.72 + ny, ux, uy); c.bezierCurveTo(kx + dx * 0.72 - nx + ya * sis2, ky + dy * 0.72 - ny, kx + dx * 0.25 - nx * 1.15 + ya * sis2, ky + dy * 0.2 - ny * 1.15, kx, ky); c.fill();
            c.strokeStyle = 'rgba(160,10,90,.28)'; c.lineWidth = 1.6; c.stroke(); c.strokeStyle = 'rgba(255,255,255,.26)'; c.beginPath(); c.moveTo(kx + dx * 0.2, ky + dy * 0.2); c.quadraticCurveTo(kx + dx * 0.6 + ya * sis2, ky + dy * 0.6, kx + dx * 0.88, ky + dy * 0.88); c.stroke();
          }
          if (kt === 3) { const g = yum(p, 0.42, 0.95); if (g > 0) { isik(c, X, Y + 10, B * 0.75, '#ffd23f', 0.75 * g); for (let i = 0; i < 34; i++) { const a = i * 2.4, q = Math.sqrt(i / 34) * B * 0.2 * g, x = X + cos(a) * q, y = Y + 34 + sin(a) * q * 0.55; c.strokeStyle = '#ffb000'; c.lineWidth = 3; c.globalAlpha = g; c.beginPath(); c.moveTo(X + cos(a) * q * 0.5, Y + 52); c.lineTo(x, y - 20 * g); c.stroke(); daire(c, x, y - 20 * g, 5, '#ffe45c'); } c.globalAlpha = 1; } }
        });
        toz(c, t);
      };
    },
  });

  ekle({
    ad: 'Yel Değirmenleri', odak: 'Dönen kanatlar', ders: 'Kanat aynı yere hep döner ama hiçbir tur ötekinin aynısı değildir. Tekrarın içindeki farkı ara.', iz: 'Bulutların gölgesi tarlaları geçti.',
    ses: 'ruzgar', canli: ['leylek', 'ucurtma', 'tavsan', 'balon', 'kelebek', 'semsiye', 'ugur'], bolge: { g: [[0.08, 0.08, 0.92, 0.3]], k: [[0.08, 0.72, 0.92, 0.88]] },
    kur(z) {
      const { W, k } = z, U = 560, m = max(0.68, k);
      const ark = z.gecis((c, q) => {
        dolu(c, W, 0, U + 10, q.g); kumla(c, W); tepe(c, W, tepeY(548, 46, 0.004, 93), q.t, 700); c.fillStyle = q.c; c.fillRect(0, U, W, H); const r = zar(5), S = q.s; let y = U + 6, i = 0;
        while (y < H + 40) { const d = (y - U) / (H - U), h = 9 + d * 74; c.fillStyle = grad(c, y, y + h, [S[i % S.length][0], S[i % S.length][1]]); c.beginPath(); c.moveTo(-10, y + h); for (let x = -10; x <= W + 10; x += 12) c.lineTo(x, y + 10 * d * sin(x * 0.006 + i) + r(-1, 1) * (1 + d * 3)); c.lineTo(W + 10, y + h); c.fill(); const s = 1.6 + d * 11, n = Math.floor(W / (s * 1.7)); for (let j = 0; j < n; j++) { const x = r(W), yy = y + r(0, h * 0.8); c.fillStyle = r() < 0.4 ? '#ffffff55' : S[i % S.length][r() < 0.5 ? 0 : 1]; c.beginPath(); c.moveTo(x - s * 0.55, yy - s * 0.5); c.quadraticCurveTo(x - s * 0.55, yy + s * 0.5, x, yy + s * 0.55); c.quadraticCurveTo(x + s * 0.55, yy + s * 0.5, x + s * 0.55, yy - s * 0.5); c.lineTo(x + s * 0.24, yy - s * 0.15); c.lineTo(x, yy - s * 0.62); c.lineTo(x - s * 0.24, yy - s * 0.15); c.fill(); } y += h * 0.92; i++; if (i % 2) { c.fillStyle = q.c; c.fillRect(-10, y, W + 20, 2 + d * 9); y += 2 + d * 7; } }
      }, { g: ['#19b5c9', '#8fe6da', '#fdf6d0'], t: '#4fae9a', c: '#2a9a5a', s: [['#ff4f6d', '#d42a55'], ['#ffd23f', '#f2a91f'], ['#ff8fd0', '#e052a8'], ['#8a5cf0', '#5a34c0'], ['#ff8a3d', '#e85f1f']] }, { g: ['#4a4ac8', '#f58ab8', '#ffd9a0'], t: '#6a6ab8', c: '#2a6a6a', s: [['#e03a6d', '#a51f58'], ['#ffb23f', '#e0801f'], ['#f070c0', '#b83a98'], ['#7048d8', '#4424a0'], ['#ff7040', '#c84524']] });
      const D = [[0.2, 640, 1.15, 0.42, 0], [0.55, 585, 0.62, 0.5, 1.1], [0.83, 605, 0.85, 0.37, 2.2]].filter((_, i) => !z.dik || i !== 1);
      const gov = (c, b) => { c.fillStyle = grad(c, 0, 0, ['#fff3e0', '#f0cfc0', '#a87aa8'], -46 * b, 46 * b); c.beginPath(); c.moveTo(-46 * b, 0); c.lineTo(-27 * b, -210 * b); c.lineTo(27 * b, -210 * b); c.lineTo(46 * b, 0); c.fill(); c.fillStyle = '#c2354a'; c.beginPath(); c.moveTo(-34 * b, -206 * b); c.quadraticCurveTo(-26 * b, -262 * b, 0, -266 * b); c.quadraticCurveTo(26 * b, -262 * b, 34 * b, -206 * b); c.fill(); c.fillStyle = '#4a3a8a'; c.fillRect(-10 * b, -160 * b, 20 * b, 26 * b); c.fillRect(-8 * b, -96 * b, 16 * b, 22 * b); c.beginPath(); c.moveTo(-14 * b, 0); c.lineTo(-14 * b, -40 * b); c.arc(0, -40 * b, 14 * b, Math.PI, 0); c.lineTo(14 * b, 0); c.fill(); };
      const bl = bulutlar(z, [[0.05, 200, 560 * k, 9, 2], [0.42, 120, 420 * k, 7, 7], [0.72, 290, 340 * k, 11, 12], [0.95, 160, 480 * k, 8, 17]], (c, x, y, g, s) => bulut(c, x, y, g, '#ffffff', say('#ffe0ea', 0.22), s, 0.28));
      return (c, t, p) => { ark(c, p); bl(c, t, 0.92); for (let i = 0; i < 3; i++) isik(c, mod(i * W * 0.55 + t * 12, W * 1.8) - W * 0.4, 760 + i * 60, W * 0.34, '#1a1458', 0.26, 90);
        for (const [x, y, s, h, f] of D) { const b = s * m; c.save(); c.translate(x * W, y); oval(c, 60 * b, 2, 130 * b, 9 * b, 'rgba(20,10,60,.25)'); gov(c, b); c.translate(0, -214 * b); c.rotate(t * h * (0.85 + 0.15 * sin(t * 0.07 + f)) * 0.7 + f); for (let i = 0; i < 4; i++) { c.rotate(TAU / 4); c.fillStyle = '#5a3a3a'; c.fillRect(-3.5 * b, 0, 7 * b, 178 * b); c.fillStyle = 'rgba(255,250,235,.93)'; c.fillRect(3.5 * b, 38 * b, 34 * b, 138 * b); c.strokeStyle = '#b06a6a'; c.lineWidth = 2.2 * b; c.beginPath(); for (let j = 0; j <= 6; j++) { c.moveTo(3.5 * b, (38 + j * 23) * b); c.lineTo(37.5 * b, (38 + j * 23) * b); } c.moveTo(20 * b, 38 * b); c.lineTo(20 * b, 176 * b); c.moveTo(37.5 * b, 38 * b); c.lineTo(37.5 * b, 176 * b); c.stroke(); } daire(c, 0, 0, 12 * b, '#4a2a3a'); c.restore(); } };
    },
  });

  ekle({
    ad: 'Yıldız İzleri', odak: 'Kıpırdamayan yıldız', ders: 'Bütün gökyüzü tek bir noktanın çevresinde döner. O noktayı bul ve gözünü orada dinlendir.', iz: 'Noktalar uzun yaylara dönüştü.',
    ses: 'gece', canli: ['baykus', 'tilki', 'deve', 'fener', 'kirpi', 'kartal', 'kum'], bolge: { k: [[0.08, 0.76, 0.92, 0.88]], g: [[0.08, 0.14, 0.92, 0.5]] },
    kur(z) {
      const { W, k } = z, X = W * 0.42, Y = 380, m = max(0.72, k);
      const gok = z.katman((c) => { dolu(c, W, 0, 860, ['#060b38', '#132a7a', '#2a6a9e', '#6fd0b8']); isik(c, W * 0.7, 780, W * 0.5, '#ffd08a', 0.55, 180); kumla(c, W, 0.05); });
      const r = zar(24), R = ['#ffffff', '#a8d8ff', '#ffd9a0', '#ffb0d0', '#b8fff0', '#c9b0ff'], Y2 = Array.from({ length: 400 }, (_, i) => [24 + Math.sqrt(r()) * max(W, 1100) * 0.86, r(TAU), r(0.8, 2.5), Math.floor(r(R.length)), r(TAU)]);
      const yer = z.katman((c) => {
        dag(c, W, { y: 800, amp: 130, gen: 260 * m, seed: 96, koyu: '#1c2a6e', acik: '#2c4590', alt: 880 });
        const kay = (x, y, g, h, s) => { const q = zar(s); c.fillStyle = grad(c, 0, 0, ['#a8506a', '#5a2458', '#2a1244'], x - g / 2, x + g / 2); c.beginPath(); c.moveTo(x - g * 0.62, y); for (let i = 0; i <= 6; i++) c.lineTo(x - g / 2 + q(-9, 9) + i * g * 0.018, y - h * i / 6); c.lineTo(x + g * 0.34, y - h + q(-8, 8)); for (let i = 6; i >= 0; i--) c.lineTo(x + g / 2 + q(-9, 9) - i * g * 0.018, y - h * i / 6); c.lineTo(x + g * 0.62, y); c.fill(); c.strokeStyle = 'rgba(255,170,150,.2)'; c.lineWidth = 5; for (let i = 1; i < 6; i++) { c.beginPath(); c.moveTo(x - g * 0.47, y - h * i / 6 + q(-6, 6)); c.lineTo(x + g * 0.42, y - h * i / 6 + q(-6, 6)); c.stroke(); } };
        kay(W * 0.87, 850, 210 * m, 330 * m, 3); kay(W * 0.75, 855, 110 * m, 190 * m, 8); kay(W * 0.07, 850, 160 * m, 210 * m, 5);
        tepe(c, W, tepeY(835, 40, 0.003, 14), ['#4a1f5e', '#170a34', 800, H]); tepe(c, W, tepeY(925, 40, 0.005, 19), '#0f0626');
      });
      const cx = W * (z.dik ? 0.5 : 0.52), cy = 868;
      return (c, t, p) => {
        gok(c); const a0 = -(t * 0.004 + p * 1.2), iz = lerp(0.012, 1.15, p); c.lineCap = 'round'; for (const [b, a, w, i, f] of Y2) { const al = 0.4 + 0.5 * (0.5 + 0.5 * sin(t * 1.1 + f)) * (1 - p) + 0.42 * p, u = a + a0; c.strokeStyle = R[i]; c.globalAlpha = al * 0.55; c.lineWidth = w; c.beginPath(); c.arc(X, Y, b, u, u + iz); c.stroke(); c.globalAlpha = al; daire(c, X + cos(u) * b, Y + sin(u) * b, w * 0.95, R[i]); } c.globalAlpha = 1;
        isik(c, X, Y, 60, '#fff6c9', 0.55 + 0.2 * sin(t * 0.8)); daire(c, X, Y, 4.4, '#fff'); yer(c);
        const s = 0.8 + 0.12 * sin(t * 1.7) + 0.06 * sin(t * 4.3); isik(c, cx, cy - 30 * m, 300 * m, '#ff9d3d', 0.55 * s, 130 * m); c.save(); c.translate(cx, cy); c.scale(m, m); c.fillStyle = '#ffb347'; c.beginPath(); c.moveTo(-88, 0); c.lineTo(-6, -104); c.lineTo(76, 0); c.fill(); c.fillStyle = '#e8623d'; c.beginPath(); c.moveTo(-6, -104); c.lineTo(76, 0); c.lineTo(112, -14); c.lineTo(36, -100); c.fill(); c.fillStyle = '#fff1b8'; c.beginPath(); c.moveTo(-34, 0); c.lineTo(-6, -78); c.lineTo(20, 0); c.fill(); c.fillStyle = '#7a2a4a'; c.beginPath(); c.moveTo(-6, -78); c.lineTo(-30, 0); c.lineTo(-52, 0); c.fill(); c.restore();
      };
    },
  });

  ekle({
    ad: 'Kristal Mağara', odak: 'Tavandan düşen damla', ders: 'Bir damla, sonra uzun bir sessizlik. Arayı doldurmaya çalışma; sessizlik de sahnenin parçası.', iz: 'Kristaller turkuazdan pembeye döndü.',
    ses: 'magara', canli: ['kurbaga', 'gemi', 'balik', 'mantar', 'fener', 'kaplumbaga', 'salyangoz'], bolge: { s: [[0.2, 0.72, 0.42, 0.86], [0.58, 0.72, 0.8, 0.86]], k: [[0.24, 0.72, 0.42, 0.84], [0.58, 0.72, 0.76, 0.84]] },
    kur(z) {
      const { W, k } = z, U = 650, m = max(0.68, k), X = W * 0.5;
      const ark = z.gecis((c, q) => { dolu(c, W, 0, U + 4, q.g); isik(c, X, 470, min(520, W * 0.6), q.i, 0.95, 360); isik(c, X, 470, 230, '#ffffff', 0.7); kumla(c, W, 0.05); const r = zar(7); [[0.62, 380, q.k[0]], [0.44, 270, q.k[1]]].forEach(([a, y, renk], j) => [-1, 1].forEach((s) => { c.fillStyle = renk; c.beginPath(); c.moveTo(X + s * W * 0.7, U + 5); c.lineTo(X + s * W * 0.7, -10); c.lineTo(X, -10); for (let i = 0; i <= 14; i++) { const u = i / 14; c.lineTo(X + s * (u ** 0.7 * W * a * 0.86 + r(-12, 12)), 90 + j * -46 + u ** 1.9 * (U - 60) + (i % 2 ? r(20, 80) : 0)); } c.fill(); })); }, { g: ['#0a4a6a', '#1fb0b8', '#8ff5e0'], i: '#a8fff0', k: ['#0f4f78', '#123066'] }, { g: ['#4a1a6a', '#d84a9e', '#ffc0b8'], i: '#ffd9e8', k: ['#6a2478', '#3c1a62'] });
      const kris = (c, x, y, h, a, renk) => { c.save(); c.translate(x, y); c.rotate(a); const w = h * 0.17; c.fillStyle = renk[0]; c.beginPath(); c.moveTo(-w, 0); c.lineTo(-w, -h * 0.78); c.lineTo(0, -h); c.lineTo(w, -h * 0.78); c.lineTo(w, 0); c.fill(); c.fillStyle = renk[1]; c.beginPath(); c.moveTo(-w, 0); c.lineTo(-w, -h * 0.78); c.lineTo(-w * 0.15, -h * 0.68); c.lineTo(-w * 0.15, 0); c.fill(); c.fillStyle = renk[2]; c.beginPath(); c.moveTo(-w, -h * 0.78); c.lineTo(0, -h); c.lineTo(w, -h * 0.78); c.lineTo(-w * 0.15, -h * 0.68); c.fill(); c.restore(); };
      const r0 = zar(41), OB = [[0.1, 760, 1.15], [0.23, 700, 0.7], [0.9, 750, 1.2], [0.78, 695, 0.75], [0.015, 850, 1], [0.985, 860, 1]].map(([x, y, s]) => ({ x: x * W, y, s: s * m, P: Array.from({ length: 6 }, (_, i) => [(i - 2.5) * 27, r0(90, 210), (i - 2.5) * 0.17 + r0(-0.07, 0.07), i % 3]), f: r0(TAU) }));
      const kr = z.gecis((c, q) => OB.forEach((o) => [...o.P].sort((a, b) => b[1] - a[1]).forEach(([dx, h, a, i]) => kris(c, o.x + dx * o.s, o.y, h * o.s, a, q[i]))), [['#16b8c9', '#5ff0e8', '#dcfffa'], ['#3a6af0', '#7aa8ff', '#e0ecff'], ['#1fd69a', '#7affcf', '#e8fff6']], [['#e0409a', '#ff8ac8', '#ffe6f4'], ['#9a4af0', '#c890ff', '#f3e6ff'], ['#ff7a4a', '#ffb58a', '#fff0e0']]);
      const on = z.katman((c) => {
        const r = zar(9); c.fillStyle = '#0a0a2e'; c.beginPath(); c.moveTo(-10, -10); c.lineTo(-10, 120); let x = -10; while (x < W + 20) { const kn = abs(x / W - 0.5) * 2, w = r(26, 62) * m, h = r(50, 150) * (0.5 + kn * 1.5) * m, tb = 40 + kn ** 2 * 120; c.lineTo(x, tb); c.quadraticCurveTo(x + w * 0.42, tb + 14, x + w * 0.5, tb + h); c.quadraticCurveTo(x + w * 0.58, tb + 14, x + w, tb); x += w; } c.lineTo(W + 10, -10); c.fill();
        c.fillStyle = '#0a0a2e'; c.beginPath(); c.moveTo(X - 40 * m, 20); c.quadraticCurveTo(X - 8 * m, 60, X, 215); c.quadraticCurveTo(X + 8 * m, 60, X + 40 * m, 20); c.fill();
        [-1, 1].forEach((s) => { c.beginPath(); c.moveTo(X + s * W * 0.6, H + 10); c.lineTo(X + s * W * 0.6, 100); for (let i = 0; i <= 10; i++) { const u = i / 10; c.lineTo(X + s * (W * 0.5 - sin(u * 3.1) * 26 + r(-10, 10) + (u > 0.75 ? -(u - 0.75) * W * 0.62 : 0)), lerp(100, H + 10, u)); } c.fill(); });
      });
      const pr = piril(W, U, H, 90, 4);
      return (c, t, p) => {
        ark(c, p); demetler(c, W, t, { x: lerp(0.36, 0.64, p), n: 5, renk: kar('#e0fff8', '#ffe6d0', p), a: 0.3, ac: 0.4, don: lerp(0.2, -0.2, p) });
        c.fillStyle = grad(c, U, H, [kar('#4fe0d8', '#ff9ac0', p), kar('#1470a0', '#8a2f98', p), kar('#0a1f5a', '#2a1058', p)]); c.fillRect(0, U, W, H - U); z.yansi(c, ark, U, 340, t, p, { a: 0.55, oran: 1.6, son: 0.1 }); pr(c, t, '#ffffff', { a: 0.45 });
        const T = 7, u = mod(t, T), dY = 800; for (let kt = 0; kt < 2; kt++) { const v = u - 1.1 + kt * T; if (v > 0) for (let i = 0; i < 4; i++) { const q = (v - i * 0.34) / 6.2; if (q > 0 && q < 1) { c.strokeStyle = '#fff'; c.globalAlpha = 0.85 * (1 - q) ** 1.4; c.lineWidth = 4.5 * (1 - q) + 0.8; c.beginPath(); c.ellipse(X, dY, 12 + q * min(560, W * 0.42), 5 + q * 170, 0, 0, TAU); c.stroke(); } } } c.globalAlpha = 1;
        for (const o of OB) { const a = 0.45 + 0.4 * sin(t * 0.55 + o.f); isik(c, o.x, o.y - 70 * o.s, 240 * o.s, kar('#3df5e0', '#ff5fc0', p), a * 0.75); } kr(c, p); on(c);
        if (u < 1.1) { const y = 215 + (u / 1.1) ** 2 * (dY - 215); c.fillStyle = '#fff'; isik(c, X, y, 34, '#e0fffa', 0.9); c.beginPath(); c.moveTo(X, y - 17); c.quadraticCurveTo(X + 8, y + 2, X, y + 8); c.quadraticCurveTo(X - 8, y + 2, X, y - 17); c.fill(); } else { const g = (u - 1.1) / (T - 1.1); daire(c, X, 213 + g * 5, 2 + g * 6, '#e8fffb'); isik(c, X, 215, 26 * g + 4, '#e0fffa', 0.8); }
      };
    },
  });

  ekle({
    ad: 'Savan Akşamı', odak: 'Ufka inen güneş', ders: 'Güneşin kıpırdadığını görmek için ona ufkun yanında bak. En yavaş şey bile bir yere varır.', iz: 'Güneş battı, ay doğdu.',
    ses: 'gece', canli: ['zurafa', 'fil', 'kartal', 'balon', 'leylek', 'kaplumbaga', 'ucurtma'], bolge: { g: [[0.08, 0.08, 0.92, 0.36]], k: [[0.2, 0.73, 0.9, 0.82]] },
    kur(z) {
      const { W, k } = z, U = 715, m = max(0.7, k), X = W * 0.56;
      const gok = z.gecis((c, q) => { dolu(c, W, 0, U + 20, q); kumla(c, W); }, ['#ff5a4a', '#ff8a3d', '#ffc04a', '#fff0a0'], ['#1a0f4f', '#5a2080', '#d8406f', '#ff9a4a']), yl = yildizlar(W, 200, 430, 6);
      const akasya = (c, x, y, h, renk, s) => { const r = zar(s); c.strokeStyle = renk; c.lineCap = 'round'; c.lineWidth = h * 0.045; c.beginPath(); c.moveTo(x, y + 6); c.quadraticCurveTo(x + h * 0.05, y - h * 0.3, x - h * 0.03, y - h * 0.52); c.stroke(); for (let i = -3; i <= 3; i++) { c.lineWidth = h * 0.02; c.beginPath(); c.moveTo(x - h * 0.02, y - h * 0.5); c.quadraticCurveTo(x + i * h * 0.07, y - h * 0.68, x + i * h * 0.17, y - h * 0.8); c.stroke(); } c.fillStyle = renk; [[0, 0.86, 0.62, 0.075], [-0.24, 0.8, 0.36, 0.06], [0.28, 0.79, 0.36, 0.06], [0.05, 0.94, 0.36, 0.05]].forEach(([dx, dy, g, b]) => { c.beginPath(); for (let j = 0; j < 15; j++) { const u = (j + 0.5) / 15 - 0.5, X2 = x + (dx + u * g * 1.7) * h, b2 = h * b * r(0.7, 1.2) * (1 - (u * 1.7) ** 2 * 0.5); c.moveTo(X2 + b2, y - dy * h); c.ellipse(X2, y - dy * h, b2 * 1.25, b2 * 0.8, 0, 0, TAU); } c.fill(); }); };
      const kara = z.gecis((c, q) => { tepe(c, W, tepeY(700, 40, 0.0022, 7), q[0]); [[0.36, 706, 90], [0.44, 708, 60], [0.68, 706, 74], [0.94, 704, 100]].forEach(([x, y, h], i) => akasya(c, x * W, y, h * m, q[0], i + 3)); tepe(c, W, tepeY(728, 20, 0.004, 9), [q[1], q[2], 710, 950]); }, ['#c23a48', '#8a2342', '#3a0f33'], ['#4a1a5e', '#2e114c', '#0f0628']);
      const on = z.katman((c) => { tepe(c, W, tepeY(880, 44, 0.004, 22), '#1a0722'); akasya(c, W * (z.dik ? 0.2 : 0.17), 885, 560 * m, '#1a0722', 12); }), ot = otlar(W, { n: 210, yf: () => H + 20, h0: 80, h1: 190, renkler: ['#1a0722', '#2a0c2e'], seed: 8, kal: 3, guc: 0.8 });
      const bl = bulutlar(z, [[0.2, 260, 620 * k, 3, 4], [0.7, 340, 500 * k, 4, 9], [0.5, 170, 420 * k, 3.4, 15]], (c, x, y, g, s) => { const r = zar(s); for (let i = 0; i < 9; i++) oval(c, x + r(-0.3, 0.3) * g, y - i * 5 + 18, g * r(0.1, 0.32), r(3, 8), i % 2 ? 'rgba(255,214,140,.5)' : 'rgba(255,120,95,.42)'); });
      return (c, t, p) => { gok(c, p); yl(c, t, yum(p, 0.6, 1)); const gy = lerp(400, 930, p), R = 165 * m; if (p > 0.55) ay(c, W * 0.74, lerp(520, 190, yum(p, 0.55, 1)), 40 * m, '#fff3d6', '#e8cfe0', yum(p, 0.55, 0.8));
        isik(c, X, gy, R * 4.4, '#ffd45a', 0.7); c.save(); c.beginPath(); c.rect(0, 0, W, U + 20); c.clip(); c.fillStyle = grad(c, gy - R, gy + R, ['#fff6b8', '#ffd23f', '#ff7a3d']); for (let y = -R; y < R; y += 2) { const w = Math.sqrt(max(0, R * R - y * y)), g = kis((gy + y - 560) / 160), dx = sin(t * 2.1 + y * 0.11) * 7 * g; c.fillRect(X - w + dx, gy + y, w * 2, 2.6); } c.restore(); bl(c, t, 0.7); kara(c, p); on(c); ot(c, t); };
    },
  });

  ekle({
    ad: 'Fırtınadan Sonra', odak: 'Üst üste gelen dalgalar', ders: 'Dalganın üstüne çıkmaya çalışma. Bekle, altından geçsin. Bugün içindekiler için de geçerli.', iz: 'Bulutlar açıldı, deniz aydınlandı.',
    ses: 'deniz', canli: ['yunus', 'marti', 'gemi', 'semsiye', 'kartal', 'fok', 'balon'], bolge: { g: [[0.1, 0.14, 0.9, 0.4]], s: [[0.1, 0.56, 0.9, 0.76]] },
    kur(z) {
      const { W, k } = z, X = W * 0.6;
      const gok = z.gecis((c, q) => { dolu(c, W, 0, 620, q); kumla(c, W, 0.05); }, ['#16243f', '#2c5068', '#5f9a98', '#cfe8b8'], ['#2f8fe0', '#8fd0f0', '#ffe3b8', '#ffc79a']);
      const fir = (y, b, ust, alt, seed) => { const g = W + 500, cv = document.createElement('canvas'), o = z.s; cv.width = g * o; cv.height = 330 * o; const c = cv.getContext('2d'); c.scale(o, o); const r = zar(seed); c.fillStyle = grad(c, 0, 300, [ust, alt]); c.beginPath(); c.rect(0, 0, g, 110); for (let i = 0; i < g / (b * 0.6); i++) { const x = i * b * 0.6, q = b * r(0.6, 1.25), dy = r(-24, 40); for (const X2 of [x - g, x, x + g]) { c.moveTo(X2 + q, 110 + dy); c.arc(X2, 110 + dy, q, 0, TAU); } } c.fill(); return (d, t, v, dy, a) => { if (a <= 0) return; const X2 = mod(t * v, g); d.globalAlpha = a; d.drawImage(cv, X2 - g, y + dy, g, 330); d.drawImage(cv, X2, y + dy, g, 330); d.globalAlpha = 1; }; };
      const B = [fir(60, 100, '#1a2f4a', '#4a7a88', 3), fir(-20, 130, '#101f3a', '#2f566e', 6), fir(-90, 150, '#0a1530', '#1f3f5c', 9)];
      const bl = bulutlar(z, [[0.1, 190, 460 * k, 7, 5], [0.55, 270, 360 * k, 9, 11], [0.9, 130, 520 * k, 6, 16]], (c, x, y, g, s) => bulut(c, x, y, g, '#ffffff', say('#ffd9c0', 0.2), s, 0.26));
      const n = dalga(8), R0 = ['#5f9aa0', '#3f8290', '#2c6c82', '#1f5874', '#154564', '#0e3352', '#082340'], R1 = ['#8ff0e0', '#4fd8d8', '#25bccf', '#129bc4', '#0c79b0', '#0a5a98', '#08407c'];
      const r = zar(5), kop = Array.from({ length: 300 }, () => [r(), Math.floor(r(7)), r(TAU), r(1, 4)]);
      const yag = Array.from({ length: 110 }, () => [r(W * 1.2), r(H), r(0.8, 1.2)]);
      const dy = (x, i, t) => { const d = i / 6, f = 0.0085 - d * 0.005, h = 12 + d * 42; const a = x * f + t * (0.42 + d * 0.16) * (i % 2 ? 1 : -1) + i * 1.9, s = sin(a); return 590 + i * 58 + d * 30 - h * (1 - abs(sin(a * 0.5)) * 1.7) - 14 * d * n(x * 0.006 + i * 9 + t * 0.12) + s * h * 0.12 + sin(t * 0.33 + i) * 10 * d; };
      return (c, t, p) => {
        gok(c, p); const g = yum(p, 0.2, 0.95); isik(c, X, 470, 640, '#fff3b0', 0.35 + 0.5 * g, 400); if (g > 0) gunes(c, X, lerp(560, 390, g), 54, '#fffbe0', '#ffd88a', g); bl(c, t, g * 0.9); B[0](c, t, 6, -g * 240, 1 - g); demetler(c, W, t, { x: 0.6, y: -160, n: 7, renk: '#fff2b8', a: (0.14 + 0.24 * sin(p * Math.PI)) * (1 - yum(p, 0.6, 0.9)), ac: 1, boy: 1000, gen: 0.07 }); B[1](c, t, -10, -g * 320, 1 - g * 0.98); B[2](c, t, 16, -g * 380, 1 - g * 0.98);
        const ya = 1 - yum(p, 0.05, 0.5); if (ya > 0) { c.strokeStyle = '#d6f0f0'; c.lineWidth = 1.5; c.globalAlpha = 0.3 * ya; c.beginPath(); for (const [x, y, h] of yag) { const Y = mod(y + t * 850 * h, 700), x2 = x - Y * 0.22; c.moveTo(x2, Y); c.lineTo(x2 - 12, Y + 50); } c.stroke(); c.globalAlpha = 1; }
        for (let i = 0; i < 7; i++) { const renk = kar(R0[i], R1[i], g), d = i / 6; c.fillStyle = grad(c, 540 + i * 58, 760 + i * 70, [kar(renk, '#ffffff', 0.16), renk]); c.beginPath(); c.moveTo(-10, H + 10); for (let x = -10; x <= W + 10; x += 8) c.lineTo(x, dy(x, i, t)); c.lineTo(W + 10, H + 10); c.fill();
          c.fillStyle = c.strokeStyle = '#ffffff'; c.lineJoin = 'round'; c.globalAlpha = 0.4 + 0.45 * d; c.beginPath(); const K = []; for (let x = -10; x <= W + 10; x += 8) K.push([x, dy(x, i, t), (1 + d * 11) * max(0, n(x * 0.008 + i * 5 - t * 0.05) + 0.55 + 0.25 * n(x * 0.05 + i))]); K.forEach(([x, y]) => c.lineTo(x, y)); K.reverse().forEach(([x, y, g2]) => c.lineTo(x, y + g2)); c.fill(); c.globalAlpha = 0.16; c.lineWidth = 3 + d * 5; c.beginPath(); for (let x = -10; x <= W + 10; x += 12) c.lineTo(x, dy(x, i, t) + 20 + d * 22 + 6 * sin(x * 0.02 + i)); c.stroke();
          c.fillStyle = '#fff'; for (const [u, j, f, b] of kop) { if (j !== i) continue; const x = mod(u * W + t * 9 * (i % 2 ? -1 : 1), W); c.globalAlpha = 0.6 * (0.5 + 0.5 * sin(t * 0.9 + f)); c.beginPath(); c.arc(x, dy(x, i, t) + 6 + (f * 6) % 24, b * (0.4 + d * 0.8), 0, TAU); c.fill(); } c.globalAlpha = 1; }
      };
    },
  });

  ekle({
    ad: 'Dört Mevsim Ağacı', odak: 'Ağacın dalları', ders: 'Bir yıl gözünün önünden geçecek. Mevsimler beklemeyi bilenlere görünür.', iz: 'Bahar geldi, yaz geçti, güz döküldü, kar yağdı.',
    ses: 'bahce', canli: ['sincap', 'baykus', 'tavsan', 'kelebek', 'geyik', 'kirpi', 'leylek'], bolge: { k: [[0.08, 0.76, 0.34, 0.86], [0.66, 0.76, 0.92, 0.86]], g: [[0.06, 0.12, 0.26, 0.5], [0.74, 0.12, 0.94, 0.5]] },
    kur(z) {
      const { W, k } = z, X = W * 0.5, m = z.dik ? 0.68 : 1, yer = (x) => 850 - 74 * Math.exp(-(((x - X) / (W * 0.3)) ** 2)) + 8 * sin(x * 0.012);
      const GOK = [['#7fd8e8', '#ffd6ea', '#fff3e2'], ['#2f9af0', '#8fdcf5', '#f2ffd8'], ['#5a4ab0', '#f08a5a', '#ffd98a'], ['#33488f', '#8a9fdc', '#f0e6ff']], TEP = [['#a5d8a0', '#5fbf7a', '#2f8a5a'], ['#6fc87a', '#2fa35a', '#0f6a4a'], ['#d98a4a', '#b05a35', '#5a2a35'], ['#c5d0f5', '#eaf0ff', '#a9b8ec']];
      const zem = GOK.map((g, i) => z.katman((c) => { dolu(c, W, 0, 860, g); kumla(c, W); isik(c, X, 430, 620, '#fff8e0', i === 3 ? 0.35 : 0.6); tepe(c, W, tepeY(740, 90, 0.0028, 4), TEP[i][0]); tepe(c, W, yer, [TEP[i][1], TEP[i][2], 780, H]); const r = zar(3); for (let j = 0; j < 260; j++) { const x = r(W), y = yer(x) + r(8, 150); if (i === 0) daire(c, x, y, r(2, 5), ['#ff8fc0', '#fff', '#ffe05a'][j % 3]); else if (i === 1) { c.strokeStyle = j % 2 ? '#6fdc6a' : '#0f7a4a'; c.lineWidth = 2.4; c.beginPath(); c.moveTo(x, y); c.lineTo(x + r(-5, 5), y - r(10, 24)); c.stroke(); } else if (i === 2) petal(c, x, y, r(7, 13), r(TAU), ['#ff8a3d', '#ffd23f', '#d8402f'][j % 3]); else isik(c, x, y, r(10, 40), '#ffffff', 0.5, r(3, 9)); } }));
      let uc = []; const gov = z.katman((c) => { uc = agac(c, X, yer(X) + 16, 190 * m, -1.57, 66 * m, '#3f2136', 58, 8, 0.5); c.fillStyle = '#3f2136'; c.beginPath(); c.moveTo(X - 74 * m, yer(X) + 26); c.quadraticCurveTo(X - 30 * m, yer(X) - 6, X - 27 * m, yer(X) - 80 * m); c.lineTo(X + 27 * m, yer(X) - 80 * m); c.quadraticCurveTo(X + 30 * m, yer(X) - 6, X + 80 * m, yer(X) + 26); c.fill(); });
      const r1 = zar(6), nok = uc.map(([x, y]) => [lerp(X, x, r1(0.45, 0.85)), lerp(330, y, r1(0.5, 0.95)) - 20 * m]).concat(uc).concat(uc.filter((_, i) => i % 2 === 0).map(([x, y]) => [x + r1(-70, 70) * m, y + r1(-60, 44) * m]));
      const yaprak = (T, s, gen) => z.katman((c) => { const r = zar(s); T.forEach(([renk, dy, o, pay]) => { c.fillStyle = renk; for (const [x, y] of nok) { if (r() > pay) continue; const b = r(17, 33) * m * o * gen; c.beginPath(); for (let j = 0; j < 5; j++) { const a = j * 1.257 + r(1), Q = x + cos(a) * b * 0.8 + r(-9, 9), Z = y + sin(a) * b * 0.65 + dy * m; c.moveTo(Q + b * 0.55, Z); c.arc(Q, Z, b * 0.55, 0, TAU); } c.fill(); } }); });
      const YA = [yaprak([['#c23d86', 5, 1.05, 0.9], ['#f06aa5', -5, 0.9, 0.85], ['#ff9cc6', -12, 0.7, 0.7], ['#ffe0ee', -20, 0.36, 0.6]], 3, 0.95), yaprak([['#0b5c45', 6, 1.35, 1], ['#158a52', -4, 1.15, 0.9], ['#3dbb5c', -13, 0.85, 0.7], ['#a5e85f', -22, 0.42, 0.5]], 5, 1.1), yaprak([['#8f2420', 6, 1.2, 0.95], ['#d8452a', -4, 1.05, 0.85], ['#ff8a2f', -12, 0.78, 0.7], ['#ffd34a', -20, 0.42, 0.55]], 7, 1.02)];
      const kr = z.katman((c) => { const r = zar(9); c.lineCap = 'round'; for (const [x, y, d] of uc) { if (r() < 0.75) { c.fillStyle = r() < 0.7 ? '#ffffff' : '#cfdcff'; c.beginPath(); c.ellipse(x, y - 5 * m, r(9, 21) * m, r(4, 9) * m, 0, 0, TAU); c.fill(); } } });
      const uc1 = (renk, s, o) => ucus(W, 60, s, { vx: 24, vy: 50, sal: 44, b0: 6, b1: 12, y1: 900, ...o }, (c, x, y, i, a, b) => petal(c, x, y, b, a, renk[i % renk.length])), PE = uc1(['#ff9cc6', '#ffe0ee'], 4), YE = uc1(['#ff8a2f', '#ffd34a', '#d8452a'], 8), kar2 = ucus(W, 150, 12, { vx: 12, vy: 60, sal: 26, b0: 1.8, b1: 5.5 }, (c, x, y, i, a, b) => { c.moveTo(x + b, y); c.arc(x, y, b, 0, TAU); }), cek = ucus(W, 40, 14, { vx: 9, vy: -10, sal: 30, b0: 2, b1: 4 }, (c, x, y, i, a, b) => isik(c, x, y, b * 4, '#fff7b0', 0.5 + 0.3 * sin(a)));
      // Her mevsimin ağırlığı: komşu mevsimler birbirinin içinde erir.
      const ag = (p, i) => { const q = p * 4 - i; return i === 0 ? 1 - yum(q, 0.75, 1.2) : i === 3 ? yum(q, -0.25, 0.25) : yum(q, -0.25, 0.2) * (1 - yum(q, 0.75, 1.2)); };
      return (c, t, p) => { const A = [0, 1, 2, 3].map((i) => ag(p, i)); zem[0](c); for (let i = 1; i < 4; i++) zem[i](c, i < 3 ? yum(p * 4 - i, -0.25, 0.25) : A[3]);
        oval(c, X + 20, yer(X) + 34, 260 * m, 22 * m, 'rgba(30,10,50,.22)'); c.save(); c.translate(X, yer(X)); c.rotate(sin(t * 0.45) * 0.005); c.translate(-X, -yer(X)); gov(c); for (let i = 0; i < 3; i++) { const q = p * 4 - i; YA[i](c, (i ? yum(q, -0.25, 0.1) : 1) * (1 - yum(q, i === 2 ? 0.55 : 0.88, 1.15))); } kr(c, yum(p * 4 - 3, 0, 0.5)); c.restore();
        PE(c, t, A[0]); if (A[1] > 0.02) cek(c, t, A[1]); YE(c, t, A[2]); if (A[3] > 0) { c.fillStyle = '#fff'; c.beginPath(); kar2(c, t, A[3]); c.fill(); } };
    },
  });

  ekle({
    ad: 'Ay Tutulması', odak: 'Ayın üstünden geçen gölge', ders: 'Gölge gelir, bir süre kalır, gider. Yirmi dokuz dakika. Artık bunu biliyorsun.', iz: 'Ay karardı, kızardı, geri geldi.',
    ses: 'deniz', canli: ['balon', 'yunus', 'kartal', 'gemi', 'fok', 'marti', 'fener'], bolge: { g: [[0.06, 0.1, 0.26, 0.46], [0.74, 0.1, 0.94, 0.46]], s: [[0.1, 0.72, 0.9, 0.86]] },
    kur(z) {
      const { W, k } = z, U = 640, X = W * 0.5, Y = 325, R = min(205, W * 0.32);
      const gok = z.katman((c) => { dolu(c, W, 0, U + 2, ['#05062b', '#1b1a6b', '#4a3aa8', '#a86ad0']); kumla(c, W, 0.06); }), yl = yildizlar(W, 330, 560, 19);
      const aya = document.createElement('canvas'), sc = z.s; aya.width = aya.height = R * 2 * sc; { const c = aya.getContext('2d'); c.scale(sc, sc); c.translate(R, R); daire(c, 0, 0, R, '#fff4dc'); c.beginPath(); c.arc(0, 0, R, 0, TAU); c.clip(); const r = zar(15); for (let i = 0; i < 9; i++) isik(c, r(-0.7, 0.7) * R, r(-0.7, 0.7) * R, r(0.25, 0.6) * R, '#c9a8d0', 0.75); for (let i = 0; i < 44; i++) { const a = r(TAU), q = Math.sqrt(r()) * R * 0.94, b = r(0.018, 0.1) * R; daire(c, cos(a) * q, sin(a) * q, b, 'rgba(180,140,190,.45)'); daire(c, cos(a) * q + b * 0.16, sin(a) * q + b * 0.16, b * 0.82, 'rgba(255,248,230,.5)'); } isik(c, -R * 0.4, -R * 0.4, R * 1.1, '#ffffff', 0.45); }
      const kemer = z.katman((c) => { const r = zar(4), m = max(0.7, k); c.fillStyle = grad(c, 380, H, ['#4a2f8a', '#1a1050', '#0a0630']); const x0 = W * (z.dik ? -0.1 : 0.03), g = 430 * m; c.beginPath(); c.moveTo(x0 - 60, H); for (let i = 0; i <= 10; i++) c.lineTo(x0 - 50 + i * 6 + r(-8, 8), H - i * 50); c.quadraticCurveTo(x0 + g * 0.3, 415, x0 + g * 0.72, 455); c.quadraticCurveTo(x0 + g, 480, x0 + g * 1.02, 600); for (let i = 0; i <= 7; i++) c.lineTo(x0 + g * 1.02 + r(-9, 9) + i * 7, 600 + i * 28); c.lineTo(x0 + g * 0.72, 796); c.quadraticCurveTo(x0 + g * 0.84, 590, x0 + g * 0.6, 565); c.quadraticCurveTo(x0 + g * 0.36, 560, x0 + g * 0.34, 730); c.lineTo(x0 + g * 0.42, 850); c.lineTo(x0 + g * 0.5, H); c.fill();
        [[0.93, 720, 90, 260], [0.86, 770, 54, 150], [1, 780, 90, 380]].forEach(([x, y, w, h], i) => { c.beginPath(); c.moveTo(x * W - w * m, y + 40); for (let j = 0; j <= 6; j++) c.lineTo(x * W - w * m * (1 - j / 6 * 0.75) + r(-6, 6), y + 40 - h * m * j / 6); for (let j = 6; j >= 0; j--) c.lineTo(x * W + w * m * (1 - j / 6 * 0.7) + r(-6, 6), y + 40 - h * m * j / 6); c.fill(); }); });
      const izi = piril(W, U, 995, 330, 6), her = piril(W, U, 995, 130, 9);
      return (c, t, p) => {
        gok(c); const ox = lerp(-2.35, 2.35, p) * R, ort = 1 - kis(abs(ox) / (R * 0.75)), kap = 1 - kis((abs(ox) - R * 0.15) / (R * 2.1)); yl(c, t, 0.45 + 0.55 * kap);
        isik(c, X, Y, R * 3.6, kar('#fff0d0', '#ff5a4a', kap), 0.65 - 0.25 * kap); c.drawImage(aya, X - R, Y - R, R * 2, R * 2); c.save(); c.beginPath(); c.arc(X, Y, R + 0.6, 0, TAU); c.clip(); const gx = X + ox, gy = Y - ox * 0.12, G = R * 1.32, gr = c.createRadialGradient(gx, gy, G * 0.5, gx, gy, G); gr.addColorStop(0, `rgba(${Math.round(lerp(28, 150, ort))},${Math.round(lerp(12, 34, ort))},${Math.round(lerp(60, 46, ort))},.9)`); gr.addColorStop(0.72, 'rgba(120,28,60,.88)'); gr.addColorStop(0.9, 'rgba(70,20,80,.6)'); gr.addColorStop(1, 'rgba(40,16,90,0)'); c.fillStyle = gr; c.fillRect(X - R, Y - R, R * 2, R * 2); c.restore();
        c.fillStyle = grad(c, U, H, [kar('#8a5ac8', '#8a3a7a', kap), '#2f2a88', '#0a0838']); c.fillRect(0, U, W, H - U); her(c, t, '#c9b0ff', { a: 0.45 }); izi(c, t, kar('#fff4dc', '#ff7a5a', kap), { x: X, gen: R * 0.62, a: 0.95 - 0.25 * kap }); kemer(c);
      };
    },
  });

  ekle({
    ad: 'Bir Gün', odak: 'Güneş ile ayın yolu', ders: 'Otuz dakikada bir gün geçecek: şafak, öğle, akşam, gece ve yeniden şafak. Beklemek buydu. Hoş geldin.', iz: 'Koca bir gün geçti ve sen oradaydın.',
    ses: 'deniz', canli: ['sincap', 'kartal', 'yunus', 'baykus', 'gemi', 'balon', 'kum'], bolge: { g: [[0.06, 0.12, 0.3, 0.46], [0.7, 0.12, 0.94, 0.46]], s: [[0.08, 0.8, 0.92, 0.9]], k: [[0.38, 0.67, 0.46, 0.71], [0.54, 0.67, 0.62, 0.71]] },
    kur(z) {
      const { W, k } = z, U = 660, X = W * 0.5, m = z.dik ? 0.72 : 1, RX = min(W * 0.42, 640), RY = 470;
      const R = [[0, '#3a2f8c', '#e0608f', '#ffc58a', '#7a4aa0', '#ff9a8a'], [0.1, '#4f8df0', '#a9c8ff', '#ffe6c0', '#3f8fd8', '#ffd0a0'], [0.28, '#1f86f0', '#7fd0ff', '#e6fbff', '#12a0c8', '#c0fff0'], [0.42, '#4a7ae0', '#ffb890', '#ffe08a', '#3a7ac0', '#ffd890'], [0.52, '#4a2a8c', '#f0506a', '#ffa04a', '#8a3a80', '#ff8a5a'], [0.62, '#15104f', '#4a2a88', '#b84a90', '#2a1a66', '#d870a8'], [0.76, '#050830', '#121a60', '#2a3a94', '#0a1248', '#8fa8ff'], [0.9, '#140f4a', '#4a2f90', '#d8608f', '#2f2070', '#ff90b0'], [1, '#3a2f8c', '#e0608f', '#ffc58a', '#7a4aa0', '#ff9a8a']];
      const renk = (p) => { let i = 0; while (i < R.length - 2 && p > R[i + 1][0]) i++; const q = kis((p - R[i][0]) / (R[i + 1][0] - R[i][0])); return [1, 2, 3, 4, 5].map((j) => kar(R[i][j], R[i + 1][j], q)); };
      const yl = yildizlar(W, 360, 600, 30), toz = z.katman((c) => kumla(c, W, 0.055));
      const ada = (T) => z.katman((c) => {
        const r = zar(6); c.fillStyle = grad(c, 590, 760, [T[0], T[1]]); c.beginPath(); c.moveTo(X - 330 * m, 742); c.quadraticCurveTo(X - 200 * m, 668, X - 60 * m, 652); c.quadraticCurveTo(X + 90 * m, 640, X + 190 * m, 690); c.quadraticCurveTo(X + 260 * m, 716, X + 320 * m, 742); c.quadraticCurveTo(X, 782, X - 330 * m, 742); c.fill(); c.fillStyle = T[2]; for (let i = 0; i < 150; i++) { const u = r(-1, 1), x = X + u * 250 * m, y = lerp(650, 724, abs(u) ** 1.5) + r(4, 26); c.beginPath(); c.moveTo(x - 3, y); c.lineTo(x + r(-4, 4), y - r(12, 26)); c.lineTo(x + 3, y); c.fill(); }
        let uc = agac(c, X - 10 * m, 662, 128 * m, -1.5, 42 * m, T[3], 73, 7, 0.52); uc = uc.map(([x, y]) => [lerp(X, x, r(0.4, 0.85)), lerp(330, y, r(0.5, 0.95)) - 12]).concat(uc); [[T[4], 6, 1.2, 1], [T[5], -4, 1, 0.85], [T[6], -12, 0.72, 0.65], [T[7], -19, 0.36, 0.5]].forEach(([q, dy, o, pay]) => { c.fillStyle = q; for (const [x, y] of uc) { if (r() > pay) continue; const b = r(15, 29) * m * o; c.beginPath(); for (let j = 0; j < 5; j++) { const a = j * 1.257 + r(1), Q = x + cos(a) * b * 0.85, Z = y + sin(a) * b * 0.65 + dy * m; c.moveTo(Q + b * 0.55, Z); c.arc(Q, Z, b * 0.55, 0, TAU); } c.fill(); } });
      });
      const gun = ada(['#7fd05a', '#1f7a5a', '#b5ec6a', '#5a2f38', '#0f6a50', '#1f9a58', '#5fce5a', '#d6f56a']), gec = ada(['#2a3f86', '#101a50', '#4a6ac0', '#0f0a30', '#101f5a', '#1f3a86', '#3f64b8', '#8fb0f5']), kiz = ada(['#d8805a', '#5a2a5e', '#ffb86a', '#35122f', '#6a1f4a', '#b0385a', '#f0705a', '#ffc87a']);
      const bl = bulutlar(z, [[0.1, 170, 420 * k, 6, 5], [0.5, 110, 520 * k, 4.5, 10], [0.86, 250, 340 * k, 7, 15], [0.3, 330, 260 * k, 8, 21]], (c, x, y, g, s) => bulut(c, x, y, g, '#ffffff', say('#ffffff', 0.12), s, 0.22)), her = piril(W, U, 995, 170, 5), izi = piril(W, U, 995, 260, 9);
      const at = Array.from({ length: 22 }, (_, i) => i);
      return (c, t, p) => {
        const q = renk(p), aci = -Math.PI + p * TAU, gx = X + cos(aci) * RX, gy = U + 10 + sin(aci) * RY, ax = X - cos(aci) * RX, ay2 = U + 10 - sin(aci) * RY, gece = yum(sin(aci), 0.1, 0.75), aksam = kis(1 - abs(sin(aci)) * 2.6); dolu(c, W, 0, U + 2, q.slice(0, 3)); toz(c); yl(c, t, gece);
        c.strokeStyle = '#fff'; c.setLineDash([2, 16]); c.lineCap = 'round'; c.lineWidth = 3; c.globalAlpha = 0.28; c.beginPath(); c.ellipse(X, U + 10, RX, RY, 0, Math.PI, TAU); c.stroke(); c.setLineDash([]); c.globalAlpha = 1;
        if (gy < U + 90) gunes(c, gx, gy, 62 * m, kar('#fff8d8', '#ffd08a', aksam), kar('#ffe9a0', '#ff8a5a', aksam)); if (ay2 < U + 80) ay(c, ax, ay2, 50 * m); c.globalAlpha = 1; bl(c, t, 0.8 - gece * 0.62);
        c.fillStyle = grad(c, U, H, [kar(q[2], q[3], 0.45), q[3], kar(q[3], '#050520', 0.5)]); c.fillRect(0, U, W, H - U); her(c, t, q[4], { a: 0.5 }); if (gy < U) izi(c, t, '#fff3c0', { x: gx, gen: 60, a: 0.85 }); if (ay2 < U) izi(c, t, '#e8ecff', { x: ax, gen: 55, a: 0.75 });
        c.save(); c.translate(0, 1490); c.scale(1, -1); c.globalAlpha = 0.3; gun(c, 0.3 * (1 - gece)); gec(c, 0.32 * gece); c.restore(); gun(c); gec(c, gece); kiz(c, yum(1 - abs(sin(aci)) * 1.7, 0.1, 0.72));
        c.strokeStyle = '#fff'; c.lineWidth = 2.5; c.globalAlpha = 0.5; c.beginPath(); c.ellipse(X, 744 + sin(t * 0.7) * 2, 334 * m + sin(t * 0.5) * 6, 28, 0, 0.1, Math.PI - 0.1); c.stroke(); c.globalAlpha = 1;
        if (gece > 0.05) for (const i of at) { const a = yum(sin(t * (0.4 + i % 5 * 0.09) + i * 2.1), 0, 0.8) * gece; isik(c, X + sin(i * 2.7 + t * 0.11) * 260 * m, 610 + sin(i * 1.9 + t * 0.17) * 80, 26, '#e6ff7a', a * 0.85); }
      };
    },
  });
})();
