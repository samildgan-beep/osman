// 1-10. sahneler. kur(z) sahneyi hazırlar, (c, t, p) => ... her karede çizer.
// odak: bakılacak yer. ders: bekleme dersi. iz: zamanın sahnede bıraktığı iz. bolge: canlıların belirebileceği alanlar (0-1).
window.SAHNELER = [];
(() => {
  const { TAU, H, sin, cos, abs, min, max, lerp, kis, yum, mod, zar, say, kar, grad, dolu, kumla, isik, daire, oval, gunes, ay, yildizlar, tepeY, tepe, dag, camlar, cam, bulut, bulutlar, piril, otlar, ucus, demetler, sis, petal, agac } = F;
  const ekle = (o) => SAHNELER.push(o);

  ekle({
    ad: 'Sabah Körfezi', odak: 'Güneşin suya çizdiği yol', ders: 'Beklemek bir şey yapmamak değil, bir şeye bakmaktır. Bu dakika gözünü sudaki ışıktan ayırma.', iz: 'Güneş sen bakarken yükseldi.',
    ses: 'deniz', canli: ['marti', 'yunus', 'gemi', 'balon', 'fok', 'kartal'], bolge: { g: [[0.08, 0.12, 0.92, 0.42]], s: [[0.08, 0.66, 0.92, 0.84]] },
    kur(z) {
      const { W, k } = z, U = 610;
      const gok = z.gecis((c, q) => { dolu(c, W, 0, U + 4, q); kumla(c, W); }, ['#33206e', '#a43b8c', '#ff7d6e', '#ffd08a'], ['#5c8df0', '#c9a6ee', '#ffc3a8', '#fff0bf']);
      const kara = z.gecis((c, q) => {
        tepe(c, W, (x) => U - 6 - max(0, 1 - x / (W * 0.42)) * 150 - 16 * sin(x * 0.02), q[0], U); tepe(c, W, (x) => U - max(0, (x - W * 0.62) / (W * 0.38)) ** 1.2 * 210 - 9 * sin(x * 0.03), q[1], U);
        tepe(c, W, (x) => U + 1 - max(0, 1 - x / (W * 0.24)) ** 0.8 * 120 - 6 * sin(x * 0.05), q[2], U);
      }, ['#8a3f8f', '#6b2f86', '#45206b'], ['#a394d8', '#7f7fd0', '#4c62b4']);
      const kaya = z.katman((c) => {
        const y1 = tepeY(1010, 60, 0.012, 4); c.fillStyle = '#1f1148'; c.beginPath(); c.moveTo(-10, H); for (let x = -10; x < W * 0.4; x += 10) c.lineTo(x, y1(x) - max(0, 1 - x / (W * 0.36)) * 150); c.lineTo(W * 0.42, H); c.fill();
        c.beginPath(); c.moveTo(W + 10, H); for (let x = W + 10; x > W * 0.7; x -= 10) c.lineTo(x, y1(x) - max(0, (x - W * 0.72) / (W * 0.28)) * 100); c.lineTo(W * 0.68, H); c.fill();
        [[0.03, 865, 210], [0.095, 890, 150], [0.95, 925, 160]].forEach(([x, y, h]) => cam(c, x * W, y, h * max(0.75, k), '#160b38'));
      });
      const bl = bulutlar(z, [[0.1, 170, 420 * k, 3, 5], [0.5, 250, 300 * k, 4, 8], [0.85, 120, 520 * k, 2.4, 11], [0.3, 350, 240 * k, 5, 14]], (c, x, y, g, s) => bulut(c, x, y, g, '#ffe1d6', say('#ff9fa8', 0.15), s, 0.17));
      const izi = piril(W, U, 980, 260, 21), her = piril(W, U, 990, 130, 22);
      return (c, t, p) => {
        gok(c, p); const gx = W * 0.52, gy = lerp(U - 30, 300, p); gunes(c, gx, gy, 62 * max(0.8, k), '#fff3c4', '#ffb070'); bl(c, t, 0.75); kara(c, p);
        c.fillStyle = grad(c, U, H, [kar('#f58a7d', '#a9dcec', p), kar('#7a3b9c', '#4aa3d8', p), kar('#2b1a6b', '#2b5fb4', p)]); c.fillRect(0, U, W, H - U);
        z.yansi(c, kara, U, 200, t, p, { a: 0.45, son: 0 }); her(c, t, kar('#ffb5a0', '#e4fbff', p), { a: 0.4 }); izi(c, t, '#fff2c0', { x: gx, gen: 70, a: 0.95 }); kaya(c);
      };
    },
  });

  ekle({
    ad: 'Fısıldayan Çayır', odak: 'Otların üstünden geçen rüzgâr', ders: 'Rüzgârın bir dalga gibi geldiğini izle. Aklın başka yere giderse kızma; bir sonraki dalgayla geri dön.', iz: 'Gökyüzü akşama döndü.',
    ses: 'ruzgar', canli: ['tavsan', 'kelebek', 'ugur', 'tilki', 'ucurtma', 'geyik', 'salyangoz'], bolge: { g: [[0.08, 0.1, 0.92, 0.4]], k: [[0.06, 0.6, 0.94, 0.72]] },
    kur(z) {
      const { W, k } = z;
      const y1 = tepeY(560, 90, 0.0023, 3), y2 = tepeY(640, 70, 0.003, 9), y3 = tepeY(740, 40, 0.003, 15);
      const arka = z.gecis((c, q) => { dolu(c, W, 0, 760, q.g); kumla(c, W); tepe(c, W, tepeY(500, 120, 0.0019, 30), q.t[0]); tepe(c, W, y1, [q.t[1], q.t[2], 470, 760]); }, { g: ['#0f9fa8', '#6fd8b4', '#ffeaa0'], t: ['#7bc7c4', '#7d6fd0', '#5a3fae'] }, { g: ['#3b2a8c', '#e0568f', '#ffb56b'], t: ['#a5589f', '#7a3f9e', '#4a2585'] });
      const on = z.gecis((c, q) => { tepe(c, W, y2, [q[0], q[1], 560, 900]); tepe(c, W, y3, [q[1], q[2], 700, H]); const r = zar(6); for (let i = 0; i < 420; i++) { const x = r(W), y = y2(x) + r(6, 120); c.fillStyle = [q[3], q[4], q[5]][i % 3]; c.globalAlpha = r(0.4, 1); c.beginPath(); c.arc(x, y, r(1.5, 4.5) * (0.6 + (y - y2(x)) / 160), 0, TAU); c.fill(); } c.globalAlpha = 1; }, ['#b14fc4', '#8a34ab', '#4c1c7a', '#ffd84d', '#ff8fc7', '#fff'], ['#8a3a9c', '#61247f', '#2f1259', '#ffc04d', '#ff7aa8', '#ffd9c4']);
      const g1 = otlar(W, { n: 260, yf: (x) => y3(x) + 40, h0: 70, h1: 150, renkler: ['#7a2aa0', '#a040c0', '#5a1f86'], seed: 2 }), g2 = otlar(W, { n: 230, yf: () => H + 30, h0: 150, h1: 300, renkler: ['#3a1268', '#531a86', '#2a0c52'], seed: 5, kal: 5 });
      const bl = bulutlar(z, [[0.2, 190, 460 * k, 6, 3], [0.62, 130, 360 * k, 8, 6], [0.9, 290, 300 * k, 7, 9]], (c, x, y, g, s) => bulut(c, x, y, g, '#fffdf0', say('#ffffff', 0.1), s, 0.26));
      const toh = ucus(W, 46, 3, { vx: 46, vy: -9, sal: 34, b0: 5, b1: 10, y0: 300 }, (c, x, y, i, a, b) => { c.strokeStyle = '#fff'; c.lineWidth = 1; c.beginPath(); for (let j = 0; j < 7; j++) { const u = sin(a * 0.3) * 0.4 - 1.57 + (j - 3) * 0.32; c.moveTo(x, y); c.lineTo(x + cos(u) * b, y + sin(u) * b); } c.stroke(); daire(c, x, y + 1, 1.5, '#ffe9b0'); });
      return (c, t, p) => { arka(c, p); gunes(c, W * 0.72, lerp(330, 500, p), 54, '#fffbe0', kar('#fff0a0', '#ff9a5a', p)); bl(c, t, lerp(0.85, 0.45, p)); on(c, p); g1(c, t); toh(c, t); g2(c, t); };
    },
  });

  ekle({
    ad: 'Ayna Göl', odak: 'Dağın sudaki kopyası', ders: 'Önce nefesini duy. Alırken dağa, verirken suya bak. Süreyi saymana gerek yok.', iz: 'Sis dağıldı, dağ ortaya çıktı.',
    ses: 'gol', canli: ['kartal', 'geyik', 'kaplumbaga', 'balon', 'leylek', 'gemi', 'ayi'], bolge: { g: [[0.08, 0.08, 0.92, 0.3]], s: [[0.12, 0.7, 0.88, 0.84]], k: [[0.1, 0.565, 0.9, 0.6]] },
    kur(z) {
      const { W, k } = z, U = 600;
      const ark = z.gecis((c, q) => {
        dolu(c, W, 0, U, q.g); kumla(c, W); dag(c, W, { y: 560, amp: 250, gen: 300 * max(0.7, k), seed: 12, koyu: q.d[0], acik: q.d[1], alt: U });
        dag(c, W, { y: 590, amp: 420, gen: 520 * max(0.62, k), seed: 5, koyu: q.d[2], acik: q.d[3], kar: q.k, alt: U });
        const yf = tepeY(596, 26, 0.005, 3); tepe(c, W, yf, q.c, U); camlar(c, W, yf, 70, 40, 92, q.c, 8);
      }, { g: ['#ff6f61', '#ffa36b', '#ffe3a3'], d: ['#d98a92', '#eba79a', '#116a78', '#2aa0a0'], k: ['#fff4e2', '#9fd3d3'], c: '#0b3d52' }, { g: ['#3fb6e8', '#a9e5ee', '#fff3d0'], d: ['#8ebfd6', '#b9dbe2', '#14628c', '#2f9cc0'], k: ['#ffffff', '#b8dcf0'], c: '#0e4a5e' });
      const on = z.katman((c) => { const yf = (x) => 1005 - 130 * abs(x / W - 0.5) ** 1.3 * 2; tepe(c, W, yf, '#082a3d'); camlar(c, W, yf, 16, 230 * k, 420 * k, '#06212f', 4, null, (x) => abs(x / W - 0.5) > 0.32); });
      const pr = piril(W, U, H, 90, 4);
      return (c, t, p) => {
        ark(c, p); c.fillStyle = kar('#e8a08a', '#6cc6da', p); c.fillRect(0, U, W, 400); z.yansi(c, ark, U, 400, t, p, { a: 0.92, guc: 0.45, oran: 1.35 });
        c.fillStyle = grad(c, U, H, [say('#0a4a66', 0), say('#0a3a5c', 0.62)]); c.fillRect(0, U, W, 400); pr(c, t, '#fff', { a: 0.4 });
        const a = 1 - p * 0.9; sis(c, W, t, [[585, 46, 0.62 * a, 9, 0.2], [520, 80, 0.48 * a, -6, 0.9], [640, 40, 0.42 * a, 13, 1.7], [420, 90, 0.3 * a, 5, 2.4]], '#ffffff'); on(c);
      };
    },
  });

  ekle({
    ad: 'Deniz Feneri', odak: 'Dönüp gelen ışık', ders: 'Işık gider, sonra geri gelir. Her dönüşte tek bir şey söyle içinden: buradayım.', iz: 'Ay gökyüzünü boydan boya geçti.',
    ses: 'deniz', canli: ['marti', 'yunus', 'baykus', 'fener', 'gemi', 'fok', 'semsiye'], bolge: { g: [[0.08, 0.14, 0.58, 0.42]], s: [[0.06, 0.66, 0.56, 0.84]], k: [[0.72, 0.76, 0.95, 0.84]] },
    kur(z) {
      const { W, k } = z, U = 600, m = max(0.72, k), fx = W * 0.79, fy = 640, fh = 390 * m, ly = fy - fh * 0.93;
      const gok = z.katman((c) => { dolu(c, W, 0, U + 2, ['#070a34', '#241a78', '#7a2f9e', '#ff6fa3']); kumla(c, W, 0.06); }), yl = yildizlar(W, 230, 480, 3);
      const bl = bulutlar(z, [[0.15, 470, 460 * k, 4, 2], [0.6, 520, 380 * k, 5, 7], [0.95, 420, 300 * k, 4, 10]], (c, x, y, g, s) => bulut(c, x, y, g, '#a24bb8', say('#ff7fb0', 0.2), s, 0.18));
      const kaya = z.katman((c) => {
        const r = zar(3), P = []; for (let i = 0; i <= 26; i++) { const u = i / 26; P.push([lerp(W * 0.5, W + 20, u), 1000 - yum(u, 0.02, 0.62) * 365 - r(-16, 16) * (u < 0.55)]); }
        c.fillStyle = grad(c, 620, H, ['#3a1f78', '#120a35']); c.beginPath(); c.moveTo(W * 0.46, H); P.forEach(([x, y]) => c.lineTo(x, y)); c.lineTo(W + 20, H); c.fill();
        c.fillStyle = '#ff6fa3'; c.globalAlpha = 0.25; c.beginPath(); P.forEach(([x, y], i) => (i ? c.lineTo(x, y) : c.moveTo(x, y))); [...P].reverse().forEach(([x, y], i) => c.lineTo(x + 14, y + 12 + (i % 3) * 7)); c.fill(); c.globalAlpha = 1;
        const w0 = fh * 0.13, w1 = fh * 0.082, top = fy - fh * 0.84; c.save(); c.beginPath(); c.moveTo(fx - w0, fy + 14); c.lineTo(fx - w1, top); c.lineTo(fx + w1, top); c.lineTo(fx + w0, fy + 14); c.closePath(); c.clip();
        c.fillStyle = grad(c, 0, 0, ['#fff1ea', '#ffd0d8', '#8a5bb8'], fx - w0, fx + w0); c.fillRect(fx - w0, top, w0 * 2, fh); c.fillStyle = grad(c, 0, 0, ['#ff4d6d', '#e02b5a', '#7a1a5c'], fx - w0, fx + w0); for (let i = 0; i < 3; i++) c.fillRect(fx - w0, top + fh * (0.12 + i * 0.27), w0 * 2, fh * 0.13); c.restore();
        c.fillStyle = '#1c0f4a'; c.fillRect(fx - w1 * 1.45, top - fh * 0.02, w1 * 2.9, fh * 0.03); c.fillRect(fx - w1 * 0.8, top - fh * 0.15, w1 * 1.6, fh * 0.14); c.beginPath(); c.moveTo(fx - w1 * 1.1, top - fh * 0.14); c.lineTo(fx, top - fh * 0.24); c.lineTo(fx + w1 * 1.1, top - fh * 0.14); c.fill(); c.fillStyle = '#fff3b0'; c.fillRect(fx - w1 * 0.6, top - fh * 0.13, w1 * 1.2, fh * 0.1);
        c.fillStyle = '#2a1560'; c.fillRect(fx + w0 * 1.1, fy - 44 * m, 110 * m, 60 * m); c.beginPath(); c.moveTo(fx + w0 * 0.9, fy - 42 * m); c.lineTo(fx + w0 * 1.1 + 55 * m, fy - 92 * m); c.lineTo(fx + w0 * 1.3 + 116 * m, fy - 42 * m); c.fill(); c.fillStyle = '#ffd36b'; c.fillRect(fx + w0 * 1.1 + 24 * m, fy - 30 * m, 18 * m, 22 * m); c.fillRect(fx + w0 * 1.1 + 66 * m, fy - 30 * m, 18 * m, 22 * m);
      });
      const izi = piril(W, U, 990, 220, 6), her = piril(W, U, 990, 120, 8);
      return (c, t, p) => {
        gok(c); yl(c, t); const ax = lerp(W * 0.1, W * 0.66, p), ayy = 250 - sin(p * Math.PI) * 110; ay(c, ax, ayy, 48 * m); bl(c, t, 0.55);
        c.fillStyle = grad(c, U, H, ['#d85a9c', '#4a2590', '#0d0a3a']); c.fillRect(0, U, W, 400); her(c, t, '#ff9fc4', { a: 0.4 }); izi(c, t, '#fff1cf', { x: ax, gen: 60, a: 0.85 });
        const u = t * TAU / 13, on = cos(u), bo = W * 1.1 * abs(sin(u)) + 60, yn = sin(u) > 0 ? -1 : 1, ka = 0.25 + 0.75 * abs(sin(u)); c.save(); c.globalCompositeOperation = 'lighter';
        const huz = (y2, al) => { c.fillStyle = grad(c, 0, 0, [say('#fff2a8', al), say('#ffb0c8', al * 0.35), say('#ffb0c8', 0)], fx, fx + yn * bo); c.beginPath(); c.moveTo(fx, ly - 5); c.lineTo(fx + yn * bo, ly - 46 - 70 * abs(on) + y2); c.lineTo(fx + yn * bo, ly + 52 + 70 * abs(on) + y2); c.lineTo(fx, ly + 5); c.fill(); };
        huz(30, 0.62 * ka); huz(50, 0.3 * ka); c.restore(); kaya(c); isik(c, fx, ly, 70 + 190 * max(0, on) ** 6, '#fff3b0', 0.75 + 0.25 * max(0, on)); isik(c, fx - W * 0.1, U + 30, W * 0.35, '#fff2a8', 0.16 * max(0, on), 40);
      };
    },
  });

  ekle({
    ad: 'Kiraz Yağmuru', odak: 'Düşen tek bir yaprak', ders: 'Bir yaprak seç ve yere değene kadar onunla kal. Sonra bir başkasını seç. Acele eden yok.', iz: 'Yerdeki pembe örtü kalınlaştı.',
    ses: 'bahce', canli: ['kelebek', 'sincap', 'tavsan', 'leylek', 'ucurtma', 'salyangoz', 'baykus'], bolge: { g: [[0.5, 0.1, 0.93, 0.36]], k: [[0.32, 0.76, 0.94, 0.85]] },
    kur(z) {
      const { W, k } = z, m = z.dik ? 0.72 : 1;
      const gok = z.gecis((c, q) => { dolu(c, W, 0, 800, q.g); kumla(c, W); daire(c, W * 0.7, 330, 150 * m, q.a); dag(c, W, { y: 640, amp: 300, gen: 420 * max(0.7, k), seed: 21, koyu: q.t[0], acik: q.t[1], kar: ['#fff', q.t[2]], alt: 700, karPay: 0.3 }); tepe(c, W, tepeY(660, 60, 0.003, 4), q.t[3]); tepe(c, W, tepeY(730, 40, 0.004, 8), q.t[4]); }, { g: ['#7fe0dc', '#c9f3df', '#fff4e0'], a: '#fffdf2', t: ['#6fb9c9', '#92d2d4', '#cfeef0', '#58b0a8', '#3a9a92'] }, { g: ['#5aa8e0', '#ffc9dc', '#ffe6c9'], a: '#ffeef0', t: ['#8a92d0', '#b3a9e0', '#e3d9f6', '#6b9ec0', '#3f88a0'] });
      const yer = tepeY(830, 26, 0.004, 5), cim = z.katman((c) => { tepe(c, W, yer, ['#2f9c7c', '#0f5a5c', 800, H]); const r = zar(2); for (let i = 0; i < 260; i++) { const x = r(W), y = yer(x) + r(4, 170); c.strokeStyle = r() < 0.5 ? '#54c08f' : '#1d7a6c'; c.lineWidth = 2; c.beginPath(); c.moveTo(x, y); c.lineTo(x + r(-4, 4), y - r(8, 18)); c.stroke(); } });
      const ortu = z.katman((c) => { const r = zar(11); for (let i = 0; i < 1500; i++) { const x = W * (0.3 + (r() + r() - 1) * 0.75), y = yer(x) + 4 + r() ** 1.4 * 165; petal(c, x, y, r(5, 10), r(TAU), ['#ffb3d1', '#ff8fbc', '#ffd9e8'][i % 3]); } });
      const agc = z.katman((c) => {
        const uc = agac(c, W * (z.dik ? 0.16 : 0.2), 890, 205 * m, -1.36, 60 * m, '#4a2038', 27, 8, 0.56), r = zar(4);
        for (let i = uc.length; i--;) if (i % 3 === 0) uc.push([uc[i][0] + r(-85, 85) * m, uc[i][1] + r(-70, 55) * m]);
        c.strokeStyle = 'rgba(255,170,190,.35)'; c.lineWidth = 6 * m; c.beginPath(); c.moveTo(W * (z.dik ? 0.16 : 0.2) - 14 * m, 870); c.quadraticCurveTo(W * 0.2 - 30 * m, 780, W * 0.23, 700); c.stroke();
        [['#b83480', 5, 1.1, 1], ['#e8559a', -4, 0.95, 0.9], ['#ff86b8', -11, 0.75, 0.7], ['#ffb3d2', -18, 0.5, 0.5], ['#fff0f6', -22, 0.24, 0.4]].forEach(([renk, dy, o, pay]) => { c.fillStyle = renk; for (const [x, y] of uc) { if (r() > pay) continue; const b = r(17, 34) * m * o; c.beginPath(); for (let j = 0; j < 5; j++) { const a = j * 1.257 + r(1), X = x + cos(a) * b * 0.8 + r(-9, 9), Y = y + sin(a) * b * 0.6 + dy; c.moveTo(X + b * 0.55, Y); c.arc(X, Y, b * 0.55, 0, TAU); } c.fill(); } });
      });
      const yap = ucus(W, 95, 8, { vx: 26, vy: 44, sal: 46, b0: 6, b1: 12, y1: 900 }, (c, x, y, i, a, b) => petal(c, x, y, b, a, ['#ff8fbc', '#ffc4dc', '#ffe3ee'][i % 3]));
      return (c, t, p) => { gok(c, p); cim(c); ortu(c, kis(0.12 + p)); c.save(); c.translate(W * 0.2, 890); c.rotate(sin(t * 0.5) * 0.006); c.translate(-W * 0.2, -890); agc(c); c.restore(); yap(c, t); };
    },
  });

  ekle({
    ad: 'Mercan Bahçesi', odak: 'Yükselen kabarcıklar', ders: 'Kabarcık yükselirken nefes al, kaybolurken ver. Su altında kimse acele etmez.', iz: 'Suyun rengi günbatımına döndü.',
    ses: 'derin', canli: ['balik', 'denizati', 'kaplumbaga', 'ahtapot', 'yildiz', 'denizanasi', 'yengec'], bolge: { d: [[0.1, 0.2, 0.9, 0.58]] },
    kur(z) {
      const { W, k } = z, m = max(0.7, k);
      const su = z.gecis((c, q) => { dolu(c, W, 0, H, q); kumla(c, W); }, ['#4fe3d2', '#12a3c4', '#0a4f9e', '#1a1766'], ['#ffb38a', '#d8569a', '#6a2f9e', '#22124f']);
      const uzak = z.katman((c) => { tepe(c, W, tepeY(760, 130, 0.005, 13), say('#0d2f80', 0.55)); tepe(c, W, tepeY(850, 110, 0.007, 17), say('#0a1f63', 0.75)); });
      const dal = (c, x, y, h, renk, s, kal = 15) => { const r = zar(s); c.strokeStyle = renk; c.lineCap = 'round'; (function b(x0, y0, l, a, w, d) { const x1 = x0 + cos(a) * l, y1 = y0 + sin(a) * l; c.lineWidth = w; c.beginPath(); c.moveTo(x0, y0); c.lineTo(x1, y1); c.stroke(); if (d) for (let i = 0; i < 2 + (r() < 0.4); i++) b(x1, y1, l * r(0.62, 0.9), a + r(-0.75, 0.75), w * 0.74, d - 1); })(x, y, h * 0.32, -1.57, kal, 4); };
      const mer = z.katman((c) => {
        const r = zar(9), yf = tepeY(905, 60, 0.008, 6); tepe(c, W, yf, ['#3a1c7a', '#160a3f', 840, H]);
        const R = ['#ff4f8b', '#ff8a3d', '#ffd23f', '#c04dff', '#ff6f61', '#3ff0c8'], n = Math.round(W / 105);
        for (let i = 0; i < n; i++) {
          const x = (i + r(0.2, 0.8)) / n * W, y = yf(x) + 30, renk = R[i % 6], tip = i % 4;
          if (tip === 0) dal(c, x, y, r(200, 300) * m, renk, i + 3, 17 * m);
          else if (tip === 1) { const b = r(50, 85) * m; c.fillStyle = renk; c.beginPath(); c.arc(x, y - b * 0.2, b, 0, TAU); c.fill(); c.strokeStyle = 'rgba(40,0,70,.28)'; c.lineWidth = 4; for (let j = 0; j < 9; j++) { c.beginPath(); c.arc(x + r(-b, b) * 0.6, y - b * 0.2 + r(-b, b) * 0.6, r(8, 20), r(3), r(3, 6)); c.stroke(); } isik(c, x - b * 0.3, y - b * 0.7, b * 0.7, '#ffffff', 0.3); }
          else if (tip === 2) { for (let j = 0; j < 6; j++) { const h = r(70, 170) * m, a = x + (j - 2.5) * 19 * m, w = 12 * m; c.fillStyle = renk; c.beginPath(); c.roundRect(a - w, y - h, w * 2, h + 20, w); c.fill(); oval(c, a, y - h + w * 0.8, w * 0.72, w * 0.5, 'rgba(30,0,60,.5)'); } }
          else { const b = r(100, 150) * m; c.save(); c.translate(x, y); c.strokeStyle = renk; for (let j = -7; j <= 7; j++) { const a = -1.57 + j * 0.13; c.lineWidth = 4; c.beginPath(); c.moveTo(0, 0); c.quadraticCurveTo(cos(a) * b * 0.5 + j * 2, sin(a) * b * 0.6, cos(a) * b, sin(a) * b); c.stroke(); } c.lineWidth = 2.4; for (let j = 3; j < 10; j++) { c.beginPath(); c.arc(0, 0, b * j / 10, -2.5, -0.64); c.stroke(); } c.restore(); }
        }
        c.fillStyle = grad(c, 930, H, [say('#12083a', 0), '#12083a']); c.fillRect(0, 930, W, 70);
      });
      const r = zar(5), yos = Array.from({ length: Math.round(W / 130) }, (_, i) => [(i + r(0.1, 0.9)) * 130, r(260, 470) * m, r(TAU), i % 2 ? '#1fd6a0' : '#0f9f8f']);
      const kab = ucus(W, 60, 4, { vx: 0, vy: -52, sal: 12, b0: 3, b1: 13 }, (c, x, y, i, a, b) => { c.strokeStyle = 'rgba(255,255,255,.75)'; c.lineWidth = 1.6; c.beginPath(); c.arc(x, y, b, 0, TAU); c.stroke(); c.fillStyle = 'rgba(255,255,255,.12)'; c.fill(); daire(c, x - b * 0.35, y - b * 0.35, b * 0.22, '#fff'); });
      return (c, t, p) => {
        su(c, p); isik(c, W * lerp(0.3, 0.7, p), -40, W * 0.55, '#ffffff', 0.55, 330); demetler(c, W, t, { x: lerp(0.3, 0.7, p), n: 9, renk: kar('#d6fff4', '#ffd9b0', p), a: 0.3, don: lerp(-0.25, 0.25, p), ac: 1.1 }); uzak(c);
        for (const [x, h, f, renk] of yos) { c.fillStyle = renk; c.globalAlpha = 0.8; c.beginPath(); const N = 12, S = []; for (let i = 0; i <= N; i++) { const q = i / N; S.push([x + sin(t * 0.7 + f + q * 3.2) * 38 * q * q, 960 - h * q, 13 * m * (1 - q * 0.85) * (1 + 0.4 * sin(q * 22 + f))]); } S.forEach(([a, b, w], i) => (i ? c.lineTo(a - w, b) : c.moveTo(a - w, b))); S.reverse().forEach(([a, b, w]) => c.lineTo(a + w, b)); c.fill(); } c.globalAlpha = 1;
        mer(c); kab(c, t);
      };
    },
  });

  ekle({
    ad: 'Kum Denizi', odak: 'Tepeden savrulan kum', ders: 'Kum tanesi gibi: tek başına görünmez, birlikte tepeyi yürütür. Dakikalar da öyle.', iz: 'Güneş battı, yıldızlar çıktı.',
    ses: 'ruzgar', canli: ['deve', 'kartal', 'kum', 'balon', 'semsiye', 'tilki', 'ucurtma'], bolge: { g: [[0.08, 0.08, 0.92, 0.32]], k: [[0.08, 0.62, 0.92, 0.82]] },
    kur(z) {
      const { W, k } = z;
      const gok = z.gecis((c, q) => { dolu(c, W, 0, 640, q); kumla(c, W); }, ['#3a2a8c', '#c0408a', '#ff7a55', '#ffd27a'], ['#0b0d3d', '#2b1c74', '#7a2f8c', '#f0688a']);
      const kumul = (c, sirt, isk, gol, dip) => {
        // sirt: tepe çizgisi noktaları. Solu ışıkta, sağı gölgede.
        c.fillStyle = grad(c, sirt[1] - 20, H, [isk, dip]); c.beginPath(); c.moveTo(-20, H + 10); c.lineTo(-20, sirt[2]); c.bezierCurveTo(W * 0.15, sirt[2] - 10, sirt[0] - W * 0.16, sirt[1] + 30, sirt[0], sirt[1]); c.bezierCurveTo(sirt[0] + W * 0.12, sirt[1] + 50, sirt[0] + W * 0.25, sirt[3], W + 20, sirt[3]); c.lineTo(W + 20, H + 10); c.fill();
        c.fillStyle = gol; c.beginPath(); c.moveTo(sirt[0], sirt[1]); c.bezierCurveTo(sirt[0] + W * 0.12, sirt[1] + 50, sirt[0] + W * 0.25, sirt[3], W + 20, sirt[3]); c.lineTo(W + 20, H + 10); c.lineTo(sirt[0] - W * 0.1, H + 10); c.bezierCurveTo(sirt[0] + W * 0.16, H - 90, sirt[0] - W * 0.13, sirt[1] + 160, sirt[0], sirt[1]); c.fill();
      };
      const T = [[W * 0.7, 505, 600, 600], [W * 0.34, 585, 690, 690], [W * 0.62, 690, 840, 790]];
      const kum = z.gecis((c, q) => { dag(c, W, { y: 600, amp: 110, gen: 260, seed: 3, koyu: q[9], acik: q[9], alt: 640 }); T.forEach((s, i) => { kumul(c, s, q[i * 3], q[i * 3 + 1], q[i * 3 + 2]); });
        c.strokeStyle = q[10]; c.lineWidth = 2.5; for (let i = 0; i < 15; i++) { const y = 845 + i * 11; c.globalAlpha = 0.45; c.beginPath(); for (let x = -10; x < W * 0.56 - i * 6; x += 14) c.lineTo(x, y + sin(x * 0.014 + i * 0.9) * 7 + (x / W) * 26); c.stroke(); } c.globalAlpha = 1; }, ['#ffb35c', '#a33a78', '#e87850', '#ffa24a', '#7f2a6e', '#d85f4e', '#ff8f45', '#55205f', '#b8434f', '#b84f86', '#7f2a55'], ['#8a5aa8', '#33205f', '#5a3a8a', '#7a4a9c', '#28184f', '#452a78', '#5f3a8a', '#170e3a', '#2c1a5a', '#4a2a74', '#1d1040']);
      const r = zar(8), tan = Array.from({ length: 260 }, () => [r(), r(), r(TAU), r(0.6, 1.5), Math.floor(r(3))]), yl = yildizlar(W, 260, 520, 9);
      return (c, t, p) => {
        gok(c, p); yl(c, t, yum(p, 0.45, 1)); gunes(c, W * 0.34, lerp(380, 700, p), 82 * max(0.75, k), '#fff0b8', '#ff8a5a'); kum(c, p); c.fillStyle = kar('#ffe2ac', '#d9b8ff', p);
        for (const [u, v, f, h, i] of tan) { const s = T[i], q = mod(u + t * 0.09 * h, 1), g = 0.5 + 0.5 * sin(t * 0.35 + i * 2), X = s[0] + (q * 0.24 - 0.03) * W, Y = s[1] + q * 34 * (0.4 + i * 0.3) - sin(q * 3.1) * (24 + 60 * v) * g + v * 5; c.globalAlpha = sin(q * 3.14) * 0.8 * (0.3 + g * 0.7); c.beginPath(); c.arc(X, Y, 1.1 + v * 1.5, 0, TAU); c.fill(); } c.globalAlpha = 1;
      };
    },
  });

  ekle({
    ad: 'Yağmurlu Gölet', odak: 'Suda açılan halkalar', ders: 'Her halka bir damlayla başlar ve kendi kendine biter. Düşüncelerine de böyle bak: gelir, açılır, biter.', iz: 'Yağmur dindi, su duruldu.',
    ses: 'yagmur', canli: ['kurbaga', 'kaplumbaga', 'gemi', 'semsiye', 'ugur', 'leylek', 'salyangoz'], bolge: { s: [[0.1, 0.2, 0.9, 0.78]], k: [[0.14, 0.24, 0.86, 0.76]] },
    kur(z) {
      const { W, k } = z, m = max(0.7, k);
      const su = z.gecis((c, q) => { c.fillStyle = grad(c, 0, H, q, W * 0.2, W * 0.8); c.fillRect(0, 0, W, H); const r = zar(3); for (let i = 0; i < 16; i++) isik(c, r(W), r(H), r(150, 380), i % 2 ? q[3] : q[0], 0.35, r(60, 150)); kumla(c, W, 0.04); }, ['#123a6b', '#0f5f74', '#127a6e', '#2b2a7a'], ['#1fa6a8', '#25c0a4', '#6fe0a8', '#2a8fd0']);
      const nil = (c, x, y, b, a, s) => {
        const r = zar(s); oval(c, x + 8, y + 12, b, b * 0.6, 'rgba(5,20,50,.35)'); const ren = [['#2fd07f', '#0c8a68'], ['#9be35a', '#3a9f4a'], ['#22b594', '#0a6a70'], ['#d15bb0', '#7a2f8c']][s % 4];
        c.save(); c.translate(x, y); c.scale(1, 0.6); c.rotate(a); c.fillStyle = grad(c, -b, b, ren); c.beginPath(); c.moveTo(0, 0); c.arc(0, 0, b, 0.22, TAU - 0.22); c.closePath(); c.fill(); c.strokeStyle = 'rgba(255,255,255,.28)'; c.lineWidth = 2; for (let i = 1; i < 11; i++) { const u = 0.22 + i * (TAU - 0.44) / 11; c.beginPath(); c.moveTo(0, 0); c.lineTo(cos(u) * b * 0.9, sin(u) * b * 0.9); c.stroke(); } c.restore();
        if (s % 3 === 0) { const f = b * 0.55; for (let kat = 0; kat < 3; kat++) for (let i = 0; i < 9 - kat; i++) { const u = i / (9 - kat) * TAU + kat * 0.4, g = f * (1 - kat * 0.27); c.save(); c.translate(x, y - 10 - kat * 5); c.scale(1, 0.72); c.rotate(u); c.fillStyle = ['#ff5fa8', '#ff94c8', '#ffd3e8'][kat]; c.beginPath(); c.moveTo(0, 0); c.quadraticCurveTo(g * 0.5, -g * 0.34, g, 0); c.quadraticCurveTo(g * 0.5, g * 0.34, 0, 0); c.fill(); c.restore(); } daire(c, x, y - 18, f * 0.2, '#ffd23f'); }
      };
      const r = zar(12), N = []; for (let i = 0; i < 400 && N.length < (z.dik ? 13 : 24); i++) { const x = r(W), y = r(60, 960), b = r(50, 118) * m; if (N.every((q) => Math.hypot((q[0] - x), (q[1] - y) * 1.6) > (q[2] + b) * 0.98) && !(abs(x / W - 0.5) < 0.2 && abs(y - 480) < 190)) N.push([x, y, b, r(TAU), N.length]); } N.sort((a, b) => a[1] - b[1]);
      const yap = N.map((n) => { const cv = document.createElement('canvas'), o = z.s, g = n[2] * 2.5; cv.width = cv.height = g * o; const c = cv.getContext('2d'); c.scale(o, o); nil(c, g / 2, g / 2, n[2], n[3], n[4]); return [cv, n[0], n[1], g, r(TAU)]; });
      const dam = Array.from({ length: 64 }, () => [r(), r(), r(2.4, 5), r()]);
      const cizgi = Array.from({ length: 90 }, () => [r(W * 1.1), r(H), r(0.8, 1.3)]);
      return (c, t, p) => {
        su(c, p); const yog = 1 - p * 0.9;
        const hal = (ust) => dam.forEach(([x, y, d, f], i) => { if (i / 64 > yog || (i % 5 === 0) !== ust) return; const u = mod(t / d + f, 1), n = Math.floor(t / d + f), X = mod(x + n * 0.377, 1) * W, Y = mod(y + n * 0.619, 1) * H; c.strokeStyle = '#d9fff4'; for (let j = 0; j < 3; j++) { const q = u * 1.3 - j * 0.14; if (q < 0 || q > 1) continue; c.globalAlpha = (1 - q) * 0.75; c.lineWidth = 2.6 * (1 - q) + 0.5; c.beginPath(); c.ellipse(X, Y, q * 105 * m, q * 63 * m, 0, 0, TAU); c.stroke(); } if (u < 0.05) { c.globalAlpha = 1; c.fillStyle = '#fff'; c.beginPath(); c.arc(X, Y - 6, 3, 0, TAU); c.fill(); } c.globalAlpha = 1; });
        hal(false); for (const [cv, x, y, g, f] of yap) c.drawImage(cv, x - g / 2 + sin(t * 0.4 + f) * 4, y - g / 2 + sin(t * 0.55 + f) * 3, g, g); hal(true);
        c.strokeStyle = '#e6fffb'; c.lineWidth = 1.4; c.globalAlpha = 0.34 * yog; c.beginPath(); for (const [x, y, h] of cizgi) { const Y = mod(y + t * 900 * h, H + 100) - 50, X = x - Y * 0.08; c.moveTo(X, Y); c.lineTo(X - 4, Y + 46); } c.stroke(); c.globalAlpha = 1;
      };
    },
  });

  ekle({
    ad: 'Kuzey Işıkları', odak: 'Perdenin kıvrımı', ders: 'Işık durmuyor ama acelesi de yok. Bakışını yumuşat; tek bir noktayı değil, bütün gökyüzünü gör.', iz: 'Yeşil perde mora döndü.',
    ses: 'gece', canli: ['ayi', 'baykus', 'tilki', 'geyik', 'fener', 'penguen'], bolge: { g: [[0.1, 0.12, 0.9, 0.4]], k: [[0.08, 0.72, 0.92, 0.85]] },
    kur(z) {
      const { W, k } = z, U = 640;
      const gok = z.katman((c) => { dolu(c, W, 0, U + 10, ['#04082e', '#0b1f5c', '#123f7a']); kumla(c, W, 0.05); }), yl = yildizlar(W, 320, 560, 5);
      const yer = z.katman((c) => { dag(c, W, { y: 600, amp: 210, gen: 380 * max(0.7, k), seed: 31, koyu: '#1a2f74', acik: '#2f55a8', kar: ['#b9d4ff', '#5f86cf'], alt: U + 4 }); const y0 = tepeY(640, 24, 0.004, 2); tepe(c, W, y0, '#0d1c52', U + 20); camlar(c, W, y0, 60, 36, 110, '#081443', 5); });
      const on = z.katman((c) => { const y1 = tepeY(815, 60, 0.0026, 12); tepe(c, W, y1, ['#8fb4ff', '#3a4fae', 760, H]); const y2 = tepeY(925, 40, 0.004, 19); camlar(c, W, y1, 15, 150 * max(0.7, k), 300 * max(0.7, k), '#0a1546', 23, '#9cc2ff', (x) => abs(x / W - 0.52) > 0.24); tepe(c, W, y2, ['#dbe8ff', '#6f86dd', 880, H]); });
      const ser = (r1, r2) => { const cv = document.createElement('canvas'); cv.width = 4; cv.height = 256; const c = cv.getContext('2d'); c.fillStyle = grad(c, 0, 256, [[0, say(r2, 0)], [0.35, say(r2, 0.35)], [0.72, say(r1, 0.75)], [0.93, say(r1, 1)], [1, say(r1, 0)]]); c.fillRect(0, 0, 4, 256); return cv; };
      const PR = F.dalga(77), A = [ser('#3dffa8', '#2a7bff'), ser('#6dffcf', '#8a4dff')], B = [ser('#ff5fd0', '#5a3dff'), ser('#9d7bff', '#ff4f9e')];
      return (c, t, p) => {
        gok(c); yl(c, t); c.save(); c.globalCompositeOperation = 'lighter'; const n = 200, w = W / n, pr0 = PR;
        [[0, 470, 330, 0.62], [1, 380, 260, 0.45]].forEach(([i, y0, h, al], q) => { for (let j = -2; j < n + 2; j++) { const x = j * w, u = j / n * (z.dik ? 1.1 : 2.4), y = y0 + sin(u * 2.1 + t * 0.12 + q * 2) * 75 + sin(u * 5.3 - t * 0.2 + q) * 26, hh = h * (0.8 + 0.35 * sin(u * 9 + t * 0.35 + q * 3)), a = al * (0.45 + 0.55 * sin(u * 3.7 - t * 0.17 + q * 1.7) ** 2) * (0.8 + 0.3 * pr0(j * 0.33 + t * 0.35 + q * 50)); if (p < 1) { c.globalAlpha = a * (1 - p); c.drawImage(A[i], x, y - hh, w + 1.5, hh); } if (p > 0) { c.globalAlpha = a * p; c.drawImage(B[i], x, y - hh, w + 1.5, hh); } } });
        c.restore(); yer(c); c.fillStyle = '#0b1a55'; c.fillRect(0, U + 12, W, 190); z.yansi(c, yer, U + 12, 190, t, 0, { a: 0.5 }); const pr = kar('#3dffa8', '#ff6fd8', p); isik(c, W * 0.4, U + 70, W * 0.5, pr, 0.34, 80); on(c); isik(c, W * 0.5, 830, W * 0.7, pr, 0.2, 130);
      };
    },
  });

  ekle({
    ad: 'Mor Şelale', odak: 'Suyun döküldüğü yer', ders: 'On dakika. Suyun içinde bir noktayı tutmaya çalış; tutamadığını fark et. Akışa bakmak da bir duruştur.', iz: 'Gökkuşağı belirdi.',
    ses: 'selale', canli: ['kelebek', 'kurbaga', 'geyik', 'kartal', 'balon', 'sincap', 'ugur'], bolge: { g: [[0.3, 0.06, 0.7, 0.2]], k: [[0.06, 0.74, 0.3, 0.86], [0.7, 0.74, 0.94, 0.86]] },
    kur(z) {
      const { W, k } = z, X = W * 0.5, sw = 105 * max(0.72, k), y0 = 235, y1 = 745;
      const ark = z.katman((c) => { dolu(c, W, 0, 760, ['#ffb1d8', '#ffd9c0', '#fff3cf']); kumla(c, W); dag(c, W, { y: 330, amp: 220, gen: 300, seed: 17, koyu: '#c78ae0', acik: '#e0a8ea', alt: 760 }); });
      const kay = z.katman((c) => {
        const r = zar(14), duv = (yon) => { for (let kt = 0; kt < 4; kt++) { const ic = X + yon * (sw * 0.9 + (3 - kt) * -6 + kt * W * 0.075), ust = 190 + kt * 62 * (kt > 1 ? 1.35 : 1); c.fillStyle = grad(c, ust, 880, [['#8a55e0', '#a05ae8'][kt % 2], '#3a1d8a']); if (kt) c.fillStyle = grad(c, ust, 880, [['#8a55e0', '#6d3fd0', '#5230b4', '#3f2399'][kt], ['#3a1d8a', '#2f1878', '#241266', '#1a0d52'][kt]]); c.beginPath(); c.moveTo(ic, 880); for (let i = 0; i <= 12; i++) { const q = 1 - i / 12; c.lineTo(ic + yon * (r(-9, 16) + (1 - q) * 26), lerp(ust, 880, q)); } for (let i = 1; i <= 8; i++) c.lineTo(ic + yon * (26 + i / 8 * W * 0.6), ust - r(0, 34) - i * 9); c.lineTo(ic + yon * W * 0.7, 880); c.fill();
          c.strokeStyle = 'rgba(255,190,255,.16)'; c.lineWidth = 3; for (let i = 0; i < 9; i++) { const xx = ic + yon * r(14, W * 0.3), yy = r(ust + 40, 800); c.beginPath(); c.moveTo(xx, yy); c.lineTo(xx + yon * r(-6, 14), yy + r(30, 100)); c.stroke(); }
          for (let i = 0; i < 26; i++) { const xx = ic + yon * (20 + r() * W * 0.45), yy = ust - 14 - (xx - ic) * yon / W * 110 + r(-6, 16); c.fillStyle = ['#c8f03c', '#6fdc4f', '#2fb86a'][i % 3]; c.beginPath(); c.ellipse(xx, yy, r(14, 34), r(9, 17), 0, 0, TAU); c.fill(); if (i % 3 === 0) { c.strokeStyle = '#4fc94f'; c.lineWidth = 3; c.beginPath(); c.moveTo(xx, yy); c.quadraticCurveTo(xx - yon * 8, yy + 40, xx - yon * r(2, 16), yy + r(60, 130)); c.stroke(); } } } }; duv(-1); duv(1);
      });
      const kiyi = z.katman((c) => { const r = zar(6); [-1, 1].forEach((yon) => { c.fillStyle = grad(c, 780, H, ['#2a8f5a', '#0b3d4a']); c.beginPath(); c.moveTo(X + yon * W * 0.6, H); for (let i = 0; i <= 14; i++) { const q = i / 14; c.lineTo(X + yon * (W * 0.52 - q * W * 0.3), 790 + q * q * 210 + r(-9, 9)); } c.fill(); for (let i = 0; i < 15; i++) { const x = X + yon * (W * 0.5 - r() * W * 0.22), y = 850 + r(90), h = r(80, 170) * max(0.7, k); for (let j = -3; j <= 3; j++) { c.strokeStyle = ['#d3f24a', '#5fd45a', '#1fa06a'][(i + j + 9) % 3]; c.lineWidth = 6; c.lineCap = 'round'; c.beginPath(); c.moveTo(x, y + 30); c.quadraticCurveTo(x + j * 14, y - h * 0.7, x + j * 27, y - h * 0.62 + abs(j) * 17); c.stroke(); } } }); });
      const r = zar(2), tel = Array.from({ length: 190 }, () => [r(-1, 1), r(), r(0.7, 1.3), r(60, 190), r(1.5, 6), r()]);
      return (c, t, p) => {
        ark(c); isik(c, X, 200, 330, '#fffbe0', 0.75); kay(c);
        c.save(); c.beginPath(); c.moveTo(X - sw * 0.8, y0); c.quadraticCurveTo(X, y0 - 16, X + sw * 0.8, y0); c.lineTo(X + sw * 1.12, y1 + 20); c.lineTo(X - sw * 1.12, y1 + 20); c.clip(); c.fillStyle = grad(c, y0, y1, ['#e6fbff', '#7fdcff', '#4aa8f5']); c.fillRect(X - sw * 1.3, y0 - 30, sw * 2.6, 600);
        for (const [u, f, h, b, w, q] of tel) { const e = mod(f + t * 0.3 * h, 1.25), d = e * e * 0.62 + e * 0.42, Y = y0 - 60 + d * 640; c.fillStyle = q < 0.62 ? '#fff' : q < 0.85 ? '#9fe6ff' : '#3a86e8'; c.globalAlpha = 0.6; c.fillRect(X + u * sw * (0.82 + 0.3 * d) - w / 2, Y, w, b * (0.5 + d)); } c.globalAlpha = 1; c.restore();
        c.fillStyle = grad(c, 740, H, ['#8fe6ff', '#2f8fe0', '#2a3fa8']); c.fillRect(0, 740, W, 260); z.yansi(c, kay, 740, 200, t, 0, { a: 0.35, oran: 1.4, son: 0 });
        c.strokeStyle = '#fff'; for (let i = 0; i < 9; i++) { const u = mod(t * 0.13 + i / 9, 1); c.globalAlpha = (1 - u) * 0.7; c.lineWidth = 5 * (1 - u) + 1; c.beginPath(); c.ellipse(X, y1 + 26 + u * 90, sw * (1.1 + u * 3.4), 16 + u * 95, 0, 0, TAU); c.stroke(); } c.globalAlpha = 1;
        kiyi(c); for (let i = 0; i < 9; i++) isik(c, X + sin(i * 2.4 + t * 0.4) * sw * 1.3, y1 + 14 + sin(i * 1.7 + t * 0.6) * 24, 130 + 40 * sin(t * 0.5 + i), '#ffffff', 0.42, 70);
        const g = yum(p, 0.15, 0.95); if (g > 0) { c.lineWidth = 13; ['#ff5a6e', '#ff9d3d', '#ffe34d', '#5fe07a', '#4dc3ff', '#7a6bff', '#c86bff'].forEach((q, i) => { c.strokeStyle = q; c.globalAlpha = 0.44 * g; c.beginPath(); c.arc(X, 742, min(W * 0.36, 430) - i * 12, Math.PI, TAU); c.stroke(); }); c.globalAlpha = 1; }
      };
    },
  });
})();
