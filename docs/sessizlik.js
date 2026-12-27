// Seslendirmedeki uzun boşlukları kısaltır (lib/speech/tighten.dart ile aynı).
const QUIET = 0.01;
const EDGE_MS = 40; // başta ve sonda kalan boşluk
const GAP_MS = 280; // cümle aralarında kalan en uzun boşluk

export function tighten(x, rate) {
  const w = Math.floor(rate / 100); // 10 ms
  const n = Math.ceil(x.length / w);
  const loud = [];
  for (let i = 0; i < n; i++) {
    let peak = 0;
    for (let k = i * w; k < Math.min(x.length, (i + 1) * w); k++) peak = Math.max(peak, Math.abs(x[k]));
    if (peak > QUIET) loud.push(i);
  }
  if (!loud.length) return x;
  const edge = EDGE_MS / 10, half = GAP_MS / 20;
  const keep = []; // [baş, son) pencereler
  let from = Math.max(0, loud[0] - edge);
  for (let i = 1; i < loud.length; i++) {
    if (loud[i] - loud[i - 1] - 1 <= 2 * half) continue;
    keep.push([from, loud[i - 1] + 1 + half]);
    from = loud[i] - half;
  }
  keep.push([from, loud.at(-1) + 1 + edge]);
  const cut = keep.map(([a, b]) => x.subarray(a * w, Math.min(x.length, b * w)));
  const out = new Float32Array(cut.reduce((s, c) => s + c.length, 0));
  let at = 0;
  for (const c of cut) { out.set(c, at); at += c.length; }
  return out;
}
