// PDF'ten metni sayfa ve paragraf olarak çıkarır. PDF, Arapça harfleri ekrandaki
// sırayla (soldan sağa) ve harekeleri çoğu zaman ayrı parça olarak saklar; burada
// parçalar sayfadaki konumlarına göre yeniden okuma sırasına dizilir.

const MARK = /[\u064B-\u065F\u0670\u06D6-\u06ED]/;
const MARKS_ONLY = /^[\s\u064B-\u065F\u0670\u06D6-\u06ED]+$/;
const ARABIC = /[\u0620-\u064A\u066E-\u06D3\u06FA-\u06FC\u0750-\u077F\uFB50-\uFDFF\uFE70-\uFEFC]/;
const LATIN = /[A-Za-z\u00C0-\u024F\d\u0660-\u0669]/;

/** Metin katmanı olan PDF için sayfa -> paragraf listesi döndürür. */
export async function readPdf(pdfjs, bytes) {
  const task = pdfjs.getDocument({ data: bytes, isEvalSupported: false, verbosity: 0 });
  try {
    const doc = await task.promise;
    const pages = [];
    for (let n = 1; n <= doc.numPages; n++) {
      const page = await doc.getPage(n);
      const { items } = await page.getTextContent();
      pages.push(toLines(items));
      page.cleanup();
    }
    dropRunningLines(pages);
    const pitch = linePitch(pages);
    return joinAcrossPages(pages.map((p) => toParagraphs(p, pitch))).filter((p) => p.length);
  } finally {
    await task.destroy();
  }
}

/** Parçaları satırlara toplar. */
function toLines(raw) {
  const items = raw
    .filter((i) => typeof i.str === 'string')
    .map((i) => ({
      s: i.str.replace(/[\u0000-\u001F\uFFFD]/g, ''),
      x: i.transform[4], y: i.transform[5], w: i.width,
      h: Math.hypot(i.transform[2], i.transform[3]) || i.height,
    }))
    .filter((i) => i.s.trim() && i.h > 0);
  // Genişliği olmayan parçalardan yalnızca harekeler gerçektir.
  const marks = items.filter((i) => MARKS_ONLY.test(i.s));
  const bases = items.filter((i) => !MARKS_ONLY.test(i.s) && i.w > 0.01);
  const letters = bases.filter((i) => ARABIC.test(i.s));
  const isJunk = (i) => !/[\p{L}\p{N}]/u.test(i.s) && i.w < i.h * 0.5 &&
    letters.some((a) => Math.abs(a.y - i.y) < a.h * 0.6 && i.x > a.x && i.x + i.w < a.x + a.w);
  const markFirst = marksComeFirst(letters);

  const lines = [];
  for (const i of bases.filter((b) => !isJunk(b)).sort((a, b) => b.y - a.y)) {
    const line = lines.find((l) => Math.abs(l.y - i.y) < Math.max(l.h, i.h) * 0.45);
    if (!line) lines.push({ y: i.y, h: i.h, items: [i] });
    else {
      line.items.push(i);
      if (i.h > line.h) Object.assign(line, { h: i.h, y: i.y });
    }
  }
  attachMarks(marks, lines);
  lines.sort((a, b) => b.y - a.y);
  return lines.map((l) => {
    // Dipnot numaraları (küçük, yukarıda) okunmaz.
    const own = l.items.filter((i) => !(i.h < l.h * 0.75 && i.y > l.y + l.h * 0.1 && /^\s*\d{1,3}\s*$/.test(i.s)));
    for (const i of own) i.t = arabicFix(i, markFirst);
    return {
      y: l.y, h: l.h,
      left: Math.min(...l.items.map((i) => i.x)),
      right: Math.max(...l.items.map((i) => i.x + i.w)),
      ...order(own, l.h),
    };
  }).filter((l) => l.text);
}

/** Ayrı duran harekeleri harflerine bağlar. Yazı tipine göre hareke, harfin sol
 *  kenarına ya da ortasına konur; satırlara hangisi daha iyi uyuyorsa o seçilir. */
function attachMarks(marks, lines) {
  const letters = lines.flatMap((l) => l.items.filter((b) => ARABIC.test(b.s)).flatMap((b) => {
    const n = [...b.s].filter((c) => !MARK.test(c)).length;
    return Array.from({ length: n }, (_, k) => ({ b, k, l, x: b.x + (b.w * (n - 1 - k)) / n, w: b.w / n }));
  }));
  const fits = [0, 0.5].map((f) => {
    let cost = 0;
    const pairs = [];
    for (const m of marks) {
      let best = null;
      for (const c of letters) {
        if (Math.abs(c.l.y - m.y) > c.l.h * 1.1) continue;
        const d = Math.abs(m.x + m.w / 2 - c.x - c.w * f) + Math.abs(c.l.y - m.y) * 0.5;
        if (!best || d < best.d) best = { c, d };
      }
      if (!best || best.d > best.c.l.h) continue;
      cost += best.d;
      pairs.push({ m, c: best.c });
    }
    return { cost, pairs };
  });
  for (const { m, c } of fits[0].cost <= fits[1].cost ? fits[0].pairs : fits[1].pairs) {
    (c.b.marks ??= []).push({ s: m.s.trim(), k: c.k });
  }
}

/** pdf.js sağdan sola parçaları ters çevirir; hareke harfin önüne mi düşmüş? */
function marksComeFirst(items) {
  let vote = 0;
  for (const { s } of items) {
    if (!ARABIC.test(s)) continue;
    const t = s.trim();
    vote += (MARK.test(t[0]) ? 1 : 0) - (MARK.test(t.at(-1)) ? 1 : 0);
  }
  return vote > 0;
}

function arabicFix(i, markFirst) {
  if (!ARABIC.test(i.s)) return i.s;
  let s = i.s;
  if (markFirst) s = s.replace(/([\u064B-\u065F\u0670\u06D6-\u06ED]+)([^\s\u064B-\u065F\u0670\u06D6-\u06ED])/g, '$2$1');
  const chars = [...s];
  if (i.marks) {
    const at = chars.map((c, k) => (MARK.test(c) ? -1 : k)).filter((k) => k >= 0);
    for (const m of i.marks) chars[at[m.k]] += m.s;
  }
  // Harflerin sunum biçimleri (ﻦ, ﻼ) normal harfe çevrilir; ﷺ ve ﷻ olduğu gibi kalır.
  return chars.join('').replace(/[\uFB50-\uFDF9\uFE80-\uFEFC]/g, (c) => c.normalize('NFKC'))
    .replace(/ل([اأإآ])(?:([\u064E-\u0650])\u0652|\u0652([\u064E-\u0650]))/g, 'ل\u0652$1$2$3') // لْأَ
    .replace(/([\u0621-\u0652])[$%&#'"]+(?=[\u0621-\u0652])/g, '$1') // yazı tipi artıkları
    .replace(/([\u064B-\u0650\u0652])\u0651/g, '\u0651$1');
}

/** Satırdaki parçaları okuma sırasına dizer. */
function order(items, h) {
  items.sort((a, b) => a.x - b.x);
  const kind = (i) => (ARABIC.test(i.t) ? 'ar' : LATIN.test(i.t) ? 'tr' : '');
  let ar = 0, tr = 0;
  for (const i of items) {
    if (kind(i) === 'ar') ar += i.w;
    if (kind(i) === 'tr') tr += i.w;
  }
  const rtl = ar > tr;
  const minor = rtl ? 'tr' : 'ar';
  const seq = rtl ? items.slice().reverse() : items;
  const out = [];
  for (let k = 0; k < seq.length;) {
    if (kind(seq[k]) !== minor) { out.push(seq[k++]); continue; }
    let end = k;
    for (let j = k; j < seq.length && kind(seq[j]) !== (rtl ? 'ar' : 'tr'); j++) if (kind(seq[j]) === minor) end = j;
    out.push(...seq.slice(k, end + 1).reverse());
    k = end + 1;
  }
  let text = '';
  out.forEach((i, k) => {
    const p = out[k - 1];
    if (p) {
      const near = Math.max(i.x - (p.x + p.w), p.x - (i.x + i.w));
      if (near > h * 0.14 || kind(i) !== kind(p) && kind(i) && kind(p)) text += ' ';
    }
    text += i.t;
  });
  return { text: text.replace(/\s+/g, ' ').trim(), rtl };
}

/** Sayfa numaralarını ve her sayfada yinelenen üst/alt yazıları atar. */
function dropRunningLines(pages) {
  const key = (l) => l.text.replace(/\d+/g, '#');
  for (const end of [0, -1]) {
    const seen = new Map();
    for (const p of pages) if (p.length > 1) seen.set(key(p.at(end)), (seen.get(key(p.at(end))) || 0) + 1);
    for (const p of pages) {
      if (p.length < 2) continue;
      const l = p.at(end);
      const repeated = seen.get(key(l)) >= Math.max(3, pages.length * 0.5);
      if (repeated || /^[\s\-–|/.]*(sayfa\s*)?\d{1,3}(\s*[/|]\s*\d{1,3})?[\s\-–|.]*$/i.test(l.text)) p.splice(end, 1);
    }
  }
}

/** Belgenin satır aralığı. Alt çeyrek alınır ki paragraf boşlukları şişirmesin. */
function linePitch(pages) {
  const gaps = pages.flatMap((p) => p.slice(1).map((l, i) => (p[i].y - l.y) / Math.max(l.h, p[i].h))).sort((a, b) => a - b);
  return gaps[Math.floor(gaps.length / 4)] ?? 1;
}

function toParagraphs(lines, pitch) {
  if (!lines.length) return [];
  const left = Math.min(...lines.map((l) => l.left));
  const right = Math.max(...lines.map((l) => l.right));
  const out = [];
  lines.forEach((l, i) => {
    const p = lines[i - 1];
    let starts = !p;
    if (p) {
      const h = Math.max(l.h, p.h);
      const short = p.rtl ? p.left > left + (right - left) * 0.12 : p.right < right - (right - left) * 0.12;
      const indented = l.rtl ? l.right < p.right - h * 0.8 && p.right > right - h : l.left > p.left + h * 0.8 && p.left < left + h;
      starts = (p.y - l.y) / h > pitch * 1.3 ||
        l.rtl !== p.rtl ||
        Math.abs(l.h - p.h) > h * 0.15 ||
        (short && /[.!?…:؟”"')\]]$/.test(p.text)) ||
        (indented && /[.!?…:؟”"')\]]$/.test(p.text));
    }
    if (starts) out.push(l.text);
    else out[out.length - 1] = join(out.at(-1), l.text);
  });
  return out;
}

function join(a, b) {
  if (/\p{L}[-\u00AD]$/u.test(a) && /^\p{Ll}/u.test(b)) return a.slice(0, -1) + b;
  return `${a} ${b}`;
}

/** Sayfa sonunda yarım kalan cümle, başladığı sayfada tamamlanır. */
function joinAcrossPages(pages) {
  for (let i = 1; i < pages.length; i++) {
    const a = pages[i - 1], b = pages[i];
    if (a.length && b.length && /[\p{L},;-]$/u.test(a.at(-1)) && /^\p{Ll}/u.test(b[0]) && !ARABIC.test(b[0][0])) {
      a[a.length - 1] = join(a.at(-1), b.shift());
    }
  }
  return pages;
}
