// Doğa sesleri. Dosya yok; hepsi tarayıcıda, sesin doğadaki oluşumu taklit edilerek üretilir:
// dere binlerce küçük kabarcıktan, yağmur tek tek damlalardan, ateş çıtırtılardan, deniz ayrı ayrı gelen dalgalardan oluşur.
// Canlılar belirirken ses çıkmaz, yoksa bakmaya gerek kalmazdı.
(() => {
  const HIZ = 32000, TAU = Math.PI * 2, { sin, cos, exp, sqrt, abs, min, max, floor, random } = Math;
  const ar = (a, b) => a + random() * (b - a), kis = (x) => min(1, max(0, x)), yum = (x) => { x = kis(x); return x * x * (3 - 2 * x); };

  // ---- ses üreteçleri (her biri iki kanallı, dikişsiz dönen bir kayıt doldurur) ----
  class Kayit {
    constructor(sn) { this.sn = sn; this.n = floor(sn * HIZ); this.K = [new Float32Array(this.n), new Float32Array(this.n)]; }
    /** Yavaşça gezinen rastgele eğri, 0-1. Kaydın sonunda başına bağlanır. */
    yuru(adim) { const m = max(3, Math.round(this.sn / adim)), v = Array.from({ length: m }, random), sn = this.sn; return (t) => { const x = (((t / sn) % 1) + 1) % 1 * m, i = floor(x), f = x - i; return v[i % m] + (v[(i + 1) % m] - v[i % m]) * f * f * (3 - 2 * f); }; }
    /** Süzülmüş gürültü. ust/alt: kesim (Hz), guc: ses yüksekliği; üçü de zamana bağlı olabilir. genis: iki kulak arasındaki fark. */
    *gurultu({ ust, alt = 20, guc, genis = 0.7, kat = 2 }) {
      const F = (v) => (typeof v === 'function' ? v : () => v), U = F(ust), A = F(alt), G = F(guc), n = this.n, ek = floor(HIZ * 1.5), B = 64, ks = (f) => 1 - exp(-TAU * min(f, HIZ * 0.45) / HIZ), o = cos(genis * 0.7854), y = sin(genis * 0.7854);
      const s = [0, 0, 0, 0], d = [0, 0], z = [0, 0], son = [new Float32Array(ek), new Float32Array(ek)], T = [new Float32Array(n), new Float32Array(n)]; let u = 0, a = 0, g = G(0);
      for (let i = 0; i < n + ek; i++) {
        if (i % B === 0) { const t = i / HIZ; u = ks(U(t)); a = ks(A(t)); z[0] = g; z[1] = (G(t + B / HIZ) - g) / B; }
        g = z[0] + z[1] * (i % B); const w = random() * 2 - 1;
        for (let k = 0; k < 2; k++) { const x = w * o + (random() * 2 - 1) * y; s[k * 2] += u * (x - s[k * 2]); if (kat > 1) s[k * 2 + 1] += u * (s[k * 2] - s[k * 2 + 1]); const v = kat > 1 ? s[k * 2 + 1] : s[k * 2]; d[k] += a * (v - d[k]); const c = (v - d[k]) * g; if (i < n) T[k][i] = c; else son[k][i - n] = c; }
        if (i % 16384 === 0) yield;
      }
      // Kuyruğu başa karıştır: dönüşte tık sesi olmasın.
      for (let k = 0; k < 2; k++) { for (let i = 0; i < ek; i++) { const q = i / ek * 1.5708; T[k][i] = T[k][i] * sin(q) + son[k][i] * cos(q); } const K = this.K[k], S = T[k]; for (let i = 0; i < n; i++) K[i] += S[i]; yield; }
    }
    /** Rüzgârın ıslığı: merkezi gezen dar bantlı gürültü. */
    *islik({ f, q, guc, yan = 0 }) { const n = this.n, ek = floor(HIZ * 1.5), son = new Float32Array(ek), sol = sqrt(0.5 * (1 - yan)), sag = sqrt(0.5 * (1 + yan)), T = new Float32Array(n); let l = 0, b = 0, w0 = 0, g = 0; for (let i = 0; i < n + ek; i++) { if (i % 64 === 0) { w0 = 2 * sin(Math.PI * f(i / HIZ) / HIZ); g = guc(i / HIZ); } l += w0 * b; const y = (random() * 2 - 1) * 0.5 - l - b / q; b += w0 * y; const v = b * g / sqrt(q); if (i < n) T[i] = v; else son[i - n] = v; if (i % 16384 === 0) yield; } for (let i = 0; i < ek; i++) { const c = i / ek * 1.5708; T[i] = T[i] * sin(c) + son[i] * cos(c); } for (let i = 0; i < n; i++) { this.K[0][i] += T[i] * sol; this.K[1][i] += T[i] * sag; } }
    /** Tek bir kısa sesi verilen ana ekler. yan -1 sol, 1 sağ. */
    tane(t, boy, yan, f) { const i0 = floor(t * HIZ), m = floor(boy * HIZ), n = this.n, a = sqrt(0.5 * (1 - yan)), b = sqrt(0.5 * (1 + yan)), gec = floor(abs(yan) * 0.0005 * HIZ), g0 = yan > 0 ? gec : 0, g1 = yan < 0 ? gec : 0; for (let i = 0; i < m; i++) { const v = f(i / HIZ); this.K[0][(i0 + i + g0) % n] += v * a; this.K[1][(i0 + i + g1) % n] += v * b; } }
    /** Suya karışan hava kabarcığı: tiz başlar, hafifçe yükselir, hemen söner. Dere, damla ve çalkantı bundan oluşur. */
    kabarcik(t, f, g, yan, yuk = 0.1) { const s = 0.13 * f / 3.26 + 0.0072 * (f / 3.26) ** 1.5, e = s * yuk; this.tane(t, min(0.12, 6 / s), yan, (x) => g * min(1, x * 900) * sin(TAU * f * x * (1 + e * x * 0.5)) * exp(-s * x)); }
    *son(hedef) {
      // A ağırlığı: kulağın pes ve çok tiz sesleri daha az duymasını taklit eden süzgeç.
      const a = [20.6, 20.6, 107.7, 737.9].map((f) => exp(-TAU * f / HIZ)), z = 1 - exp(-TAU * 12194 / HIZ); let e = 0; for (const k of this.K) { const x1 = [0, 0, 0, 0], y1 = [0, 0, 0, 0]; let l1 = 0, l2 = 0; for (let i = 0; i < k.length; i++) { let v = k[i]; for (let j = 0; j < 4; j++) { const y = a[j] * y1[j] + (1 + a[j]) / 2 * (v - x1[j]); x1[j] = v; y1[j] = y; v = y; } l1 += z * (v - l1); l2 += z * (l1 - l2); e += l2 * l2; if (i % 32768 === 0) yield; } }
      const o = 10 ** ((hedef - 2) / 20) / (sqrt(e / this.n / 2) || 1); for (const k of this.K) for (let i = 0; i < k.length; i++) { const v = k[i] * o; k[i] = abs(v) < 0.5 ? v : Math.sign(v) * (0.5 + 0.4 * Math.tanh((abs(v) - 0.5) / 0.4)); } return this.K; }
  }
  const alt2 = (a, b) => a * (b / a) ** random(); // iki frekans arasında kulağa eşit dağılan seçim

  function* esinti(k, g = 1, sert = 1) { const a = k.yuru(4.5), b = k.yuru(1.4), c = k.yuru(7); const e = (t) => 0.24 + 0.76 * (a(t) * 0.75 + b(t) * 0.25) ** 2; yield* k.gurultu({ ust: (t) => 180 + 620 * e(t) * sert, alt: 45, guc: (t) => 1.5 * g * e(t), genis: 0.75 }); yield* k.gurultu({ ust: (t) => 1500 + 2800 * e(t), alt: 700, guc: (t) => 0.2 * g * e(t) ** 1.6 * (0.6 + 0.8 * c(t)), genis: 1 }); }
  /** Yaprak hışırtısı: rüzgâr güçlendikçe sıklaşan minik sürtünmeler. */
  function* yaprak(k, g = 1) { const a = k.yuru(3.2), N = floor(k.sn * 340); for (let i = 0; i < N; i++) { const t = ar(0, k.sn), e = a(t) ** 2.2; if (random() > e + 0.04) continue; const d = ar(0.004, 0.02), q = g * ar(0.02, 0.09), h = ar(0.25, 0.7); let s = 0; k.tane(t, d * 3, ar(-0.9, 0.9), (x) => { s += h * (random() * 2 - 1 - s); return q * s * min(1, x / d * 2) * exp(-x / d); }); if (i % 600 === 0) yield; } }
  function* civciv(k, kac, g) { for (let i = 0; i < kac; i++) { const yan = ar(-0.8, 0.8), uz = ar(0.3, 1), kok = ar(2300, 4300), tur = floor(ar(0, 3)); let t = (i + ar(0.1, 0.8)) / kac * k.sn; const n = tur === 2 ? floor(ar(6, 11)) : floor(ar(2, 5)); for (let j = 0; j < n; j++) { const d = tur === 2 ? 0.05 : ar(0.07, 0.17), f0 = kok * (tur === 0 ? 1.25 - j * 0.07 : tur === 1 ? 0.85 + 0.4 * (j % 2) : 1) * ar(0.98, 1.02), f1 = f0 * (tur === 1 ? 1.22 : 0.8); let fz = 0; k.tane(t, d, yan, (x) => { const u = x / d; fz += TAU * (f0 + (f1 - f0) * u + 60 * sin(x * 190)) / HIZ; return g * uz * sin(Math.PI * u) ** 1.4 * (sin(fz) + 0.12 * sin(2 * fz) + 0.05 * (random() - 0.5)); }); t += d + (tur === 2 ? 0.035 : ar(0.05, 0.16)); } yield; } }
  function* cirit(k, g) { const B = [[4150, 0.72, -0.7, 0.5, 4], [4620, 0.94, 0.55, 0.36, 3], [3880, 0.63, 0.1, 0.2, 4], [4980, 1.27, -0.3, 0.16, 3]]; for (const [f, ara, yan, q, h] of B) { let t = ar(0, 0.6); while (t < k.sn - 0.5) { if (random() < 0.03) t += ar(1.5, 4); const e = ar(0.8, 1); for (let j = 0; j < h; j++) { const fo = f * ar(0.997, 1.003); k.tane(t + j * 0.031, 0.022, yan, (x) => g * q * e * (0.6 + 0.14 * j) * sin(Math.PI * x / 0.022) ** 1.3 * (sin(TAU * fo * x) + 0.2 * sin(TAU * fo * 2 * x))); } t += ara * ar(0.94, 1.08); } yield; } }
  function* kabarciklar(k, sik, f0, f1, g, akis) { const N = floor(k.sn * sik); for (let i = 0; i < N; i++) { const t = ar(0, k.sn), f = alt2(f0, f1); k.kabarcik(t, f, g * (akis ? akis(t) : 1) * random() ** 2.2 * (900 / f) ** 0.35, ar(-0.95, 0.95), ar(0, 0.3)); if (i % 250 === 0) yield; } }
  function* damlalar(k, sik, g, tok) { const N = floor(k.sn * sik); for (let i = 0; i < N; i++) { const t = ar(0, k.sn), q = g * random() ** 3.2, d = ar(0.0008, 0.0045), h = ar(0.2, 0.85), yan = ar(-1, 1); let s = 0; k.tane(t, d * 5, yan, (x) => { s += h * (random() * 2 - 1 - s); return q * s * exp(-x / d); }); if (random() < tok) k.kabarcik(t + ar(0.004, 0.03), alt2(700, 3400), q * 0.4, yan, 0.2); if (i % 900 === 0) yield; } }

  const URET = {
    *deniz(k) {
      // Her dalga ayrı ayrı gelir: önce uğultu, sonra kırılma, sonra kumda çekilen köpük.
      const D = []; let t = 0; while (t < k.sn - 5) { D.push([t, ar(0.65, 1), ar(0.85, 1.25)]); t += ar(6.5, 10); } const sar = (x) => ((x % k.sn) + k.sn) % k.sn, top = (f) => (t2) => { let v = 0; for (const [a, g, h] of D) v += g * f(sar(t2 - a) / h); return v; };
      const ugultu = top((x) => (x < 3 ? yum(x / 3) : exp(-(x - 3) / 1.7))), kopuk = top((x) => (x < 2.5 ? 0 : x < 3.3 ? yum((x - 2.5) / 0.8) : exp(-(x - 3.3) / 2.1))), cekil = top((x) => (x < 4 ? 0 : x < 6 ? yum((x - 4) / 2) * 0.8 : 0.8 * exp(-(x - 6) / 1.3)));
      yield* k.gurultu({ ust: (x) => 160 + 420 * ugultu(x), alt: 35, guc: (x) => 0.9 + 2.2 * ugultu(x), genis: 0.6 }); yield* k.gurultu({ ust: (x) => 900 + 4200 * kopuk(x), alt: 380, guc: (x) => 0.11 + 0.52 * kopuk(x), genis: 0.95 }); yield* k.gurultu({ ust: 9000, alt: 2600, guc: (x) => 0.016 + 0.17 * cekil(x) + 0.09 * kopuk(x), genis: 1, kat: 1 }); yield* kabarciklar(k, 90, 700, 4200, 0.1, (x) => cekil(x) + 0.25 * kopuk(x));
    },
    *gol(k) { const a = k.yuru(1.7), b = k.yuru(2.3); yield* esinti(k, 0.32, 0.6); yield* k.gurultu({ ust: (t) => 260 + 520 * a(t) ** 2, alt: 90, guc: (t) => 0.12 + 0.7 * a(t) ** 2 }); yield* kabarciklar(k, 26, 260, 1300, 0.3, (t) => a(t) ** 2 + 0.15); yield* kabarciklar(k, 14, 900, 2600, 0.12, (t) => b(t) ** 3); yield* civciv(k, 4, 0.022); },
    *dere(k) { const a = k.yuru(2.1); yield* k.gurultu({ ust: 700, alt: 120, guc: (t) => 0.42 + 0.16 * a(t), genis: 0.9 }); yield* k.gurultu({ ust: 4200, alt: 1300, guc: (t) => 0.045 + 0.02 * a(t), genis: 1 }); yield* kabarciklar(k, 150, 380, 1500, 0.34, (t) => 0.6 + 0.7 * a(t)); yield* kabarciklar(k, 130, 1200, 4300, 0.17); },
    *selale(k) { const a = k.yuru(3); yield* k.gurultu({ ust: 420, alt: 40, guc: 2.1, genis: 0.7 }); yield* k.gurultu({ ust: (t) => 2300 + 500 * a(t), alt: 420, guc: (t) => 0.5 + 0.08 * a(t), genis: 1 }); yield* k.gurultu({ ust: 8000, alt: 3000, guc: 0.05, genis: 1, kat: 1 }); yield* kabarciklar(k, 160, 300, 1800, 0.3); },
    *yagmur(k) { const a = k.yuru(5); yield* k.gurultu({ ust: 5200, alt: 900, guc: (t) => 0.05 + 0.03 * a(t), genis: 1 }); yield* k.gurultu({ ust: 380, alt: 60, guc: 0.28 }); yield* damlalar(k, 620, 0.5, 0.05); yield* kabarciklar(k, 34, 600, 2600, 0.24); },
    // Camın ardındaki yağmur: tizleri boğuk, cama vuran damlalar yakın.
    *cam(k) { const a = k.yuru(6); yield* k.gurultu({ ust: (t) => 900 + 500 * a(t), alt: 140, guc: (t) => 0.42 + 0.22 * a(t), genis: 0.9 }); yield* k.gurultu({ ust: 170, alt: 40, guc: 0.9 }); const N = floor(k.sn * 26); for (let i = 0; i < N; i++) { const f = ar(420, 1500), q = 0.34 * random() ** 2.4, d = ar(0.006, 0.018); k.tane(ar(0, k.sn), d * 6, ar(-0.8, 0.8), (x) => q * exp(-x / d) * (sin(TAU * f * x) * 0.6 + sin(TAU * f * 2.63 * x) * 0.25 * exp(-x / d) + (random() - 0.5) * 0.7 * exp(-x / 0.002))); if (i % 60 === 0) yield; } },
    *ruzgar(k) { const a = k.yuru(3.6), b = k.yuru(5.2), c = k.yuru(2.4); yield* esinti(k, 1.05); yield* k.islik({ f: (t) => 330 + 260 * a(t), q: 5, guc: (t) => 0.4 * a(t) ** 2, yan: -0.4 }); yield* k.islik({ f: (t) => 520 + 420 * b(t), q: 7, guc: (t) => 0.2 * b(t) ** 3, yan: 0.5 }); yield* k.gurultu({ ust: 7000, alt: 2600, guc: (t) => 0.045 * c(t) ** 2.5, genis: 1, kat: 1 }); },
    *bahce(k) { yield* esinti(k, 0.3, 0.8); yield* yaprak(k, 0.9); yield* civciv(k, 11, 0.055); },
    *gece(k) { yield* esinti(k, 0.17, 0.5); yield* cirit(k, 0.034); },
    *derin(k) { const a = k.yuru(5), b = k.yuru(3.3); yield* k.gurultu({ ust: (t) => 110 + 90 * a(t), alt: 25, guc: (t) => 3 + 1.6 * a(t), genis: 0.5 }); yield* k.gurultu({ ust: 520, alt: 180, guc: (t) => 0.22 * b(t) ** 2 }); for (let i = 0; i < 9; i++) { let t = (i + ar(0.1, 0.8)) / 9 * k.sn; const yan = ar(-0.7, 0.7), n = floor(ar(6, 18)), f = ar(240, 420); for (let j = 0; j < n; j++) { k.kabarcik(t, f * (1 + j * 0.035) * ar(0.85, 1.3), 0.3 * ar(0.3, 1) * sin((j + 1) / (n + 1) * 3.14), yan, 0.35); t += ar(0.04, 0.14); } yield; } },
    *magara(k) { const a = k.yuru(6); yield* k.gurultu({ ust: (t) => 170 + 90 * a(t), alt: 30, guc: (t) => 1.7 + a(t), genis: 0.8 }); yield* k.islik({ f: (t) => 210 + 60 * a(t), q: 9, guc: (t) => 0.32 * a(t) ** 2 }); for (let i = 0; i < 8; i++) { const t = ar(0, k.sn), f = ar(900, 2100), yan = ar(-0.8, 0.8); for (let j = 0; j < 7; j++) k.kabarcik(t + j * ar(0.09, 0.12) + (j ? 0.03 : 0), f * ar(0.98, 1.02), 0.17 * 0.52 ** j, yan * (j % 2 ? -0.6 : 1), 0.12); yield; } },
    *ates(k) {
      const a = k.yuru(0.35), b = k.yuru(1.8); yield* k.gurultu({ ust: (t) => 150 + 140 * a(t), alt: 35, guc: (t) => 1.4 + 1.5 * a(t) * b(t), genis: 0.5 }); yield* k.gurultu({ ust: 5200, alt: 1500, guc: (t) => 0.02 + 0.04 * a(t) * b(t), genis: 0.9 });
      // Çıtırtılar tek tek değil, küçük kümeler hâlinde gelir.
      for (let i = 0; i < k.sn * 3.2; i++) { let t = ar(0, k.sn); const n = floor(1 + random() ** 2.5 * 16), yan = ar(-0.6, 0.6); for (let j = 0; j < n; j++) { const q = 0.75 * random() ** 3 + 0.03, d = ar(0.0006, 0.005), f = alt2(700, 4800), h = ar(0.3, 0.95); let s = 0; k.tane(t, d * 6, yan, (x) => { s += h * (random() * 2 - 1 - s); return q * exp(-x / d) * (s + 0.4 * sin(TAU * f * x)); }); t += ar(0.004, 0.09); } if (i % 12 === 0) yield; } for (let i = 0; i < 6; i++) { const t = ar(0, k.sn), f = ar(90, 170); k.tane(t, 0.16, ar(-0.3, 0.3), (x) => 0.5 * exp(-x / 0.03) * sin(TAU * f * x * (1 - x))); }
    },
    *tren(k) { const a = k.yuru(4); yield* k.gurultu({ ust: (t) => 150 + 50 * a(t), alt: 30, guc: (t) => 2.6 + a(t), genis: 0.5 }); yield* k.gurultu({ ust: 900, alt: 260, guc: (t) => 0.13 + 0.06 * a(t), genis: 0.9 }); const m = Math.round(k.sn / 1.9), T = k.sn / m, vur = (t, g, yan) => { const f = ar(62, 76); let s = 0; k.tane(t, 0.3, yan, (x) => { s += 0.09 * (random() * 2 - 1 - s); return g * (min(1, x * 260) * exp(-x / 0.055) * sin(TAU * f * x) * 0.75 + s * exp(-x / 0.03) * 1.7 + 0.05 * sin(TAU * 410 * x) * exp(-x / 0.05)); }); }; for (let i = 0; i < m; i++) { const t = i * T + ar(0, 0.012), g = ar(0.8, 1); vur(t + 0.05, 0.62 * g, -0.25); vur(t + 0.21, 0.5 * g, -0.2); vur(t + 0.84, 0.34 * g, 0.25); vur(t + 1.0, 0.28 * g, 0.3); if (i % 5 === 0) yield; } },
    *oda(k) { const a = k.yuru(6); yield* k.gurultu({ ust: (t) => 190 + 60 * a(t), alt: 35, guc: 1.2, genis: 0.8 }); yield* esinti(k, 0.1, 0.5); yield* civciv(k, 3, 0.008); for (let i = 0; i < 3; i++) { const f = ar(180, 320), t = ar(0, k.sn); k.tane(t, 0.09, ar(-0.6, 0.6), (x) => 0.05 * exp(-x / 0.016) * (sin(TAU * f * x) + (random() - 0.5) * 0.6)); } },
    *uzay(k) { const a = k.yuru(7), b = k.yuru(9); yield* k.gurultu({ ust: (t) => 75 + 60 * a(t), alt: 24, guc: (t) => 3 + 2 * a(t), genis: 0.7 }); yield* k.gurultu({ ust: (t) => 260 + 240 * b(t), alt: 130, guc: (t) => 0.2 + 0.55 * b(t) ** 2, genis: 1 }); },
    *canlar(k) { yield* esinti(k, 0.5, 0.8); yield* yaprak(k, 0.7); yield* civciv(k, 5, 0.03); },
    *nefes(k) { const a = k.yuru(6); yield* k.gurultu({ ust: (t) => 120 + 50 * a(t), alt: 30, guc: 1.5, genis: 0.7 }); },
  };
  const SURE = { deniz: 41, bahce: 43, gece: 37, tren: 38, ates: 31, derin: 37, gol: 39, canlar: 41 }; // saniye; sonra başa döner
  // Kulağın duyduğu yükseklik (dBA). Sahneden sahneye geçerken ses düğmesine dokunmak gerekmesin; sakin yerler biraz daha alçak.
  const SEVIYE = { deniz: -28, selale: -29, ruzgar: -30, dere: -31, yagmur: -31, cam: -30, tren: -31, ates: -31, gol: -32, derin: -32, magara: -32, canlar: -33, bahce: -33, uzay: -34, gece: -35, oda: -36, nefes: -37 };
  /** Sesi baştan sona üretir; her adımda kısa bir iş yapıp bırakır. */
  function* yap(tur) { const k = new Kayit(SURE[tur] || 33); yield* URET[tur](k); return yield* k.son(SEVIYE[tur]); }

  const hazir = new Map(); // tür -> söz; son üç tür saklanır
  /** Ekran takılmasın diye üretim küçük parçalara bölünür. */
  function hazirla(tur) {
    if (!URET[tur]) tur = 'gol'; if (hazir.has(tur)) return hazir.get(tur);
    const s = new Promise((bitti) => { const g = yap(tur), adim = () => { const t = performance.now(); let x; do x = g.next(); while (!x.done && performance.now() - t < 5); if (x.done) bitti(x.value); else setTimeout(adim, 6); }; setTimeout(adim, 30); });
    hazir.set(tur, s); if (hazir.size > 3) hazir.delete(hazir.keys().next().value); return s;
  }

  // ---- çalma ----
  let ac, ana, oda, canli = [], acik = true, sayac = 0;
  function kur() {
    if (ac) return ac; const A = window.AudioContext || window.webkitAudioContext; if (!A) return null;
    ac = new A(); ana = ac.createGain(); ana.gain.value = acik ? 1 : 0; const yum2 = ac.createBiquadFilter(), sik = ac.createDynamicsCompressor(); yum2.type = 'highshelf'; yum2.frequency.value = 6500; yum2.gain.value = -4; sik.threshold.value = -14; sik.ratio.value = 3; ana.connect(yum2); yum2.connect(sik); sik.connect(ac.destination);
    // Yankı: ilk yansımalar seyrek, sonrası sık; tizler önce söner.
    oda = ac.createConvolver(); const n = floor(ac.sampleRate * 2.8), b = ac.createBuffer(2, n, ac.sampleRate); for (let k = 0; k < 2; k++) { const d = b.getChannelData(k); let s = 0; for (let i = 0; i < n; i++) { const t = i / ac.sampleRate; s += (0.55 * exp(-t * 2.2) + 0.03) * (random() * 2 - 1 - s); d[i] = s * exp(-t * 2.4) * (t < 0.04 ? (random() < 0.02 ? 5 : 0) : 1); } } oda.buffer = b; const y = ac.createGain(); y.gain.value = 0.55; oda.connect(y); y.connect(ana);
    return ac;
  }
  function sus(sn = 2) { sayac++; const E = canli; canli = []; if (!ac) return; E.forEach(({ g, D }) => { g.gain.cancelScheduledValues(ac.currentTime); g.gain.setTargetAtTime(0, ac.currentTime, sn / 3); setTimeout(() => { D.forEach((x) => { try { x.stop(); } catch {} }); g.disconnect(); }, sn * 1500); }); }
  function cal(tur) {
    if (!kur()) return; ac.resume(); sus(2); const no = sayac;
    hazirla(tur).then((K) => {
      if (no !== sayac) return; const b = ac.createBuffer(2, K[0].length, HIZ); b.copyToChannel(K[0], 0); b.copyToChannel(K[1], 1); const s = ac.createBufferSource(), g = ac.createGain(), gez = ac.createGain(); s.buffer = b; s.loop = true; g.gain.value = 0; s.connect(gez); gez.connect(g); g.connect(ana); s.start(0, random() * (b.duration - 1)); g.gain.setTargetAtTime(1, ac.currentTime, 1.5); canli.push({ g, D: [s] });
      // Yükseklik ve hız çok hafif gezinir: aynı kayıt dönse de aynı duyulmaz.
      const gezin = () => { if (no !== sayac) return; const t = ac.currentTime, sn = ar(7, 15); gez.gain.linearRampToValueAtTime(ar(0.72, 1.12), t + sn); s.playbackRate.linearRampToValueAtTime(tur === 'tren' ? 1 : ar(0.96, 1.04), t + sn); setTimeout(gezin, sn * 1000); }; gez.gain.setValueAtTime(1, ac.currentTime); s.playbackRate.setValueAtTime(1, ac.currentTime); gezin();
      if (tur === 'canlar') { const cal2 = () => { if (no !== sayac) return; const n = floor(1 + random() ** 1.6 * 5); let t = 0; for (let i = 0; i < n; i++) { boru(t); t += ar(0.12, 0.7); } setTimeout(cal2, ar(2500, 9000)); }; setTimeout(cal2, 1800); }
    });
  }
  const calar = () => ac && acik && ac.state === 'running';
  /** Tek kısım: kendi hızıyla sönen bir titreşim. */
  function kisim(f, g, sure, t, atak, cik) { const o = ac.createOscillator(), v = ac.createGain(); o.frequency.value = f; v.gain.setValueAtTime(0, t); v.gain.linearRampToValueAtTime(g, t + atak); v.gain.setTargetAtTime(0, t + atak, sure / 4.5); o.connect(v); cik.forEach((c) => v.connect(c)); o.start(t); o.stop(t + sure * 1.6); }
  /** Tokmağın değişi: çok kısa, yumuşak bir gürültü. */
  function degis(t, f, g, d, cik) { const n = floor(ac.sampleRate * d * 6), b = ac.createBuffer(1, n, ac.sampleRate), x = b.getChannelData(0); for (let i = 0; i < n; i++) x[i] = (random() * 2 - 1) * exp(-i / ac.sampleRate / d); const s = ac.createBufferSource(), z = ac.createBiquadFilter(), v = ac.createGain(); s.buffer = b; z.type = 'bandpass'; z.frequency.value = f; z.Q.value = 0.8; v.gain.value = g; s.connect(z); z.connect(v); cik.forEach((c) => v.connect(c)); s.start(t); }
  /** Bronz kâse: bekleyişin başı ve sonu. Her titreşim iki yakın sesten oluşur, bu yüzden ağır ağır dalgalanır. */
  function can(k = 1) { if (!kur() || !acik) return; ac.resume(); const t = ac.currentTime + 0.05, f = 172 * k; [[1, 0.075, 11, 0.5], [2.77, 0.034, 7, 0.9], [5.18, 0.013, 4, 1.4], [8.16, 0.005, 2.2, 2.1], [11.7, 0.002, 1.1, 3]].forEach(([o, g, s, v]) => { kisim(f * o - v / 2, g, s, t, 0.018, [ana, oda]); kisim(f * o + v / 2, g * 0.7, s * 0.9, t, 0.03, [ana, oda]); }); degis(t, 620, 0.05, 0.012, [ana, oda]); }
  /** Rüzgâr çanının bir borusu: metal çubuğun gerçek titreşim oranları. */
  function boru(gec = 0) { if (!calar()) return; const t = ac.currentTime + 0.03 + gec, f = [523.3, 587.3, 659.3, 784, 880, 1046.5][floor(random() * 6)] * ar(0.998, 1.002), g = 0.007 + 0.016 * random() ** 1.5, p = ac.createStereoPanner ? ac.createStereoPanner() : ac.createGain(); if (p.pan) p.pan.value = ar(-0.5, 0.5); p.connect(ana); p.connect(oda); [[1, 1, 5], [2.756, 0.42, 2.6], [5.404, 0.16, 1.1], [8.93, 0.06, 0.5]].forEach(([o, q, s]) => kisim(f * o, g * q, s * ar(0.8, 1.1), t, 0.003, [p])); degis(t, 3200, g * 0.9, 0.003, [p]); }
  /** Mağarada tavandan düşen damla. */
  function damla() { if (!calar()) return; const t = ac.currentTime, o = ac.createOscillator(), v = ac.createGain(), f = ar(820, 980); o.frequency.setValueAtTime(f, t); o.frequency.exponentialRampToValueAtTime(f * 1.75, t + 0.06); v.gain.setValueAtTime(0, t); v.gain.linearRampToValueAtTime(0.06, t + 0.004); v.gain.exponentialRampToValueAtTime(0.0001, t + 0.13); o.connect(v); v.connect(oda); v.connect(ana); o.start(t); o.stop(t + 0.15); degis(t, 2400, 0.03, 0.003, [ana, oda]); }
  /** Sarkaçlı saatin tıkı ve takı. */
  let sagda = false; function tik() { if (!calar()) return; const t = ac.currentTime, k = (sagda = !sagda) ? 1 : 0.86; degis(t, 1900 * k, 0.055, 0.0035, [ana, oda]); kisim(410 * k, 0.012, 0.09, t, 0.002, [ana, oda]); kisim(1130 * k, 0.005, 0.05, t, 0.001, [ana]); }
  /** Nefes: dört saniye alış, altı saniye veriş. Alış biraz daha tiz duyulur. */
  function nefes() { if (!calar() || !canli.length) return; const t = ac.currentTime + 0.05, n = floor(ac.sampleRate * 10), b = ac.createBuffer(1, n, ac.sampleRate), x = b.getChannelData(0); for (let i = 0; i < n; i++) x[i] = random() * 2 - 1; const s = ac.createBufferSource(), z = ac.createBiquadFilter(), a = ac.createBiquadFilter(), v = ac.createGain(); s.buffer = b; z.type = 'bandpass'; z.Q.value = 0.9; a.type = 'lowpass'; a.frequency.value = 2200; z.frequency.setValueAtTime(420, t); z.frequency.linearRampToValueAtTime(980, t + 3.6); z.frequency.linearRampToValueAtTime(560, t + 4.6); z.frequency.linearRampToValueAtTime(300, t + 9.6); v.gain.setValueAtTime(0, t); v.gain.linearRampToValueAtTime(0.05, t + 2.4); v.gain.linearRampToValueAtTime(0.004, t + 4); v.gain.linearRampToValueAtTime(0.06, t + 5.4); v.gain.linearRampToValueAtTime(0, t + 9.7); s.connect(z); z.connect(a); a.connect(v); v.connect(canli[0].g); s.start(t); s.stop(t + 9.9); }
  window.Ses = { cal, sus, can, damla, tik, nefes, hazirla, dur: () => ac && ac.suspend(), surdur: () => ac && ac.resume(), ac: (d) => { acik = d; if (ac) ana.gain.setTargetAtTime(d ? 1 : 0, ac.currentTime, 0.2); }, durum: () => (ac ? ac.state + ' ' + canli.length : 'yok'), turler: Object.keys(URET), HIZ };
})();
