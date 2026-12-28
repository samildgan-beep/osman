// tool/ses_kucult.py çıktısını indirir, açar ve motorun beklediği GPU tamponlarına yazar.
import type { Gpu } from 'zonos/gpu/device';
import type { GpuTensor, Model } from 'zonos/gpu/weights';

interface Parca { ad: string; tur: 'ham' | 'q4' | 'q8' | 'satir' | 'carpim'; dtype: 'f32' | 'f16' | 'q8' | 'q4'; shape: number[]; yer: number; boy: number; dolu?: number; n?: number; host?: boolean }
interface Dosya { ad: string; boyut: number; acik: number; parca: Parca[] }
export type Dizin = Record<string, { meta: Record<string, unknown>; dosyalar: Dosya[] }>;

const DEPO = 'dogal-ses-2';

const f = new Float32Array(1);
const u = new Uint32Array(f.buffer);
/** float32 -> float16 bitleri, en yakına (eşitlikte çifte) yuvarlayarak. */
export function f16(x: number): number {
  f[0] = x;
  const b = u[0], s = (b >>> 16) & 0x8000, e = (b >>> 23) & 0xff;
  let m = b & 0x7fffff;
  if (e < 102) return s;
  if (e > 142) return s | 0x7c00;
  let kay = 13, h = (e - 112) << 10;
  if (e < 113) { m |= 0x800000; kay = 126 - e; h = 0; }
  h += m >>> kay;
  const kalan = m & ((1 << kay) - 1), yari = 1 << (kay - 1);
  if (kalan > yari || (kalan === yari && (h & 1))) h++;
  return s | h;
}
export function f16Oku(h: number): number {
  const s = h & 0x8000 ? -1 : 1, e = (h >> 10) & 31, m = h & 1023;
  return e ? s * 2 ** (e - 25) * (1024 + m) : s * m * 2 ** -24;
}

/** Bayt düzlemlerine ayrılmış diziyi birleştirir. */
function birlestir(v: Uint8Array, n: number, genislik: number): ArrayBuffer {
  const o = new Uint8Array(n * genislik);
  for (let p = 0; p < genislik; p++) for (let i = 0, a = p * n; i < n; i++) o[i * genislik + p] = v[a + i];
  return o.buffer;
}

/** Bir parçanın motorun beklediği baytları (ve q4/q8 için 32'lik blok ölçekleri). */
export function ac(p: Parca, v: Uint8Array): { veri: Uint8Array; olcek?: Float32Array } {
  const say = p.shape.reduce((a, b) => a * b, 1);
  if (p.tur === 'ham') return { veri: v };
  if (p.tur === 'q4') {
    const blok = say / 32, d = p.dolu!, bas = Math.ceil(blok / 8), kod = bas + 2 * d;
    const veri = new Uint8Array(blok * 16), olcek = new Float32Array(blok);
    for (let b = 0, j = 0; b < blok; b++) {
      if (!((v[b >> 3] >> (b & 7)) & 1)) continue;
      olcek[b] = f16Oku(v[bas + j] | (v[bas + d + j] << 8));
      for (let i = 0, a = kod + j * 16, o = b * 16; i < 16; i++) veri[o + i] = v[a + i];
      j++;
    }
    return { veri, olcek };
  }
  if (p.tur === 'q8') {
    const blok = say / 32, olcek = new Float32Array(blok);
    for (let b = 0; b < blok; b++) olcek[b] = f16Oku(v[b] | (v[blok + b] << 8));
    return { veri: v.subarray(2 * blok), olcek };
  }
  if (p.tur === 'satir') {
    const c = p.shape[0], r = say / c;
    const adim = new Float32Array(birlestir(v, r, 4)), kod = v.subarray(4 * r);
    if (p.dtype === 'q8') {
      const olcek = new Float32Array(say / 32);
      for (let i = 0; i < r; i++) olcek.fill(adim[i], (i * c) / 32, ((i + 1) * c) / 32);
      return { veri: kod, olcek };
    }
    const o = new Uint16Array(say), tablo = new Uint16Array(256);
    for (let i = 0, a = 0; i < r; i++) {
      for (let k = 0; k < 256; k++) tablo[k] = f16(((k << 24) >> 24) * adim[i]);
      for (const son = a + c; a < son; a++) o[a] = tablo[kod[a]];
    }
    return { veri: new Uint8Array(o.buffer) };
  }
  // carpim: n tablo, her biri [4096][8] x [8][boyut]
  const n = p.n!, d = p.shape[0], x = new Float32Array(v.slice().buffer), V = n * 4096 * 8;
  const o = new Uint16Array(say);
  for (let t = 0, a = 0; t < n; t++) for (let k = 0; k < 4096; k++) {
    const ub = (t * 4096 + k) * 8;
    for (let j = 0; j < d; j++, a++) {
      let s = 0;
      for (let r = 0; r < 8; r++) s += x[ub + r] * x[V + (t * 8 + r) * d + j];
      o[a] = f16(s);
    }
  }
  return { veri: new Uint8Array(o.buffer) };
}

export async function dizinOku(taban: string): Promise<Dizin> {
  const url = taban + 'dizin.json';
  const depo = await caches.open(DEPO).catch(() => null);
  try {
    const r = await fetch(url);
    if (!r.ok) throw new Error('indirme ' + r.status);
    await depo?.put(url, r.clone()).catch(() => {});
    return await r.json();
  } catch (err) {
    const hit = await depo?.match(url);
    if (hit) return hit.json();
    throw err;
  }
}

/** Dosya telefonda sıkıştırılmış hâliyle saklanır; her açılışta belleğe açılır. */
async function getir(url: string, d: Dosya, indi: (n: number) => void): Promise<Uint8Array> {
  const depo = await caches.open(DEPO).catch(() => null);
  let gz: Uint8Array | undefined;
  const hit = await depo?.match(url);
  if (hit) {
    gz = new Uint8Array(await hit.arrayBuffer());
    if (gz.length === d.boyut) indi(gz.length); else gz = undefined;
  }
  if (!gz) {
    const r = await fetch(url);
    if (!r.ok || !r.body) throw new Error('indirme ' + r.status);
    gz = new Uint8Array(d.boyut);
    let at = 0;
    for (const oku = r.body.getReader(); ;) {
      const { done, value } = await oku.read();
      if (done) break;
      if (at + value.length > d.boyut) throw new Error('indirme boyutu');
      gz.set(value, at); at += value.length; indi(value.length);
    }
    if (at !== d.boyut) throw new Error('indirme yarım kaldı');
    // Depo doluysa ses yine çalışır, yalnızca saklanmaz.
    await depo?.put(url, new Response(gz as BlobPart)).catch((e) => console.warn(e));
  }
  const out = new Uint8Array(d.acik);
  let at = 0;
  const akis = new Blob([gz as BlobPart]).stream().pipeThrough(new DecompressionStream('gzip')).getReader();
  for (;;) {
    const { done, value } = await akis.read();
    if (done) break;
    out.set(value, at); at += value.length;
  }
  if (at !== d.acik) throw new Error('ses dosyası bozuk');
  return out;
}

export async function yukle(gpu: Gpu, taban: string, dizin: Dizin, ad: string, indi: (n: number) => void): Promise<Model> {
  const t = new Map<string, GpuTensor>();
  const host = new Map<string, Float32Array>();
  const gonder = (v: Uint8Array | Float32Array, label: string) => {
    const buf = gpu.device.createBuffer({ size: Math.max(16, Math.ceil(v.byteLength / 16) * 16), usage: GPUBufferUsage.STORAGE | GPUBufferUsage.COPY_DST | GPUBufferUsage.COPY_SRC, label });
    gpu.device.queue.writeBuffer(buf, 0, v.buffer as ArrayBuffer, v.byteOffset, v.byteLength);
    return buf;
  };
  for (const d of dizin[ad].dosyalar) {
    const veri = await getir(taban + d.ad, d, indi);
    for (const p of d.parca) {
      const x = ac(p, veri.subarray(p.yer, p.yer + p.boy));
      if (p.host) { host.set(p.ad, new Float32Array(x.veri.slice().buffer)); continue; }
      const g: GpuTensor = { buf: gonder(x.veri, p.ad), dtype: p.dtype, shape: p.shape };
      if (x.olcek) g.scales = gonder(x.olcek, p.ad + '.scales');
      t.set(p.ad, g);
    }
    await gpu.device.queue.onSubmittedWorkDone();
  }
  return {
    meta: dizin[ad].meta, t, host,
    get(n) { const v = t.get(n); if (!v) throw new Error(`${ad}: eksik '${n}'`); return v; },
    has: (n) => t.has(n),
  };
}

/** Önceki sürümün 920 MB'lık indirmesini siler. */
export async function eskiyiSil() {
  for (const k of await caches.keys()) if (k.startsWith('zonos3-') || (k.startsWith('dogal-ses-') && k !== DEPO)) await caches.delete(k);
}
