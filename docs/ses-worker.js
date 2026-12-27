// Supertonic 3 sesini (M2) tarayıcının içinde çalıştırır. Metin hiçbir yere gönderilmez.
import * as ort from './ort/ort.wasm.min.mjs';

const BASE = 'https://huggingface.co/csukuangfj2/sherpa-onnx-supertonic-3-tts-int8-2026-05-11/resolve/cca5a0e6c96e1d2c720986bf7e75fcc81dee3ae4/';
const CACHE = 'ses-modeli-1';
const FILES = {
  'duration_predictor.int8.onnx': 3700147,
  'text_encoder.int8.onnx': 36416150,
  'vector_estimator.int8.onnx': 78400833,
  'vocoder.int8.onnx': 25991073,
  'unicode_indexer.bin': 262144,
  'voice.bin': 517168,
};
const TOTAL = Object.values(FILES).reduce((a, b) => a + b);
const VOICE = 6; // F1-F5, M1-M5
const STEPS = 5;
const RATE = 44100;
const HOP = 512 * 6;
const CHANNELS = 24 * 6;

if (!self.TEK_DOSYA) ort.env.wasm.wasmPaths = new URL('./ort/', self.location.href).href;
ort.env.wasm.numThreads = self.crossOriginIsolated ? Math.min(4, Math.max(1, (navigator.hardwareConcurrency || 2) - 1)) : 1;

let engine;

/** Model saklama: site önbelleği; dosyadan açılınca (file://) IndexedDB. */
async function modelStore() {
  if (!self.TEK_DOSYA) {
    const cache = await caches.open(CACHE);
    return {
      get: async (url) => (await cache.match(url))?.arrayBuffer(),
      put: (url, buf) => cache.put(url, new Response(buf)),
    };
  }
  const db = await new Promise((ok, fail) => {
    const r = indexedDB.open(CACHE, 1);
    r.onupgradeneeded = () => r.result.createObjectStore('dosya');
    r.onsuccess = () => ok(r.result);
    r.onerror = () => fail(r.error);
  });
  const run = (mode, fn) => new Promise((ok, fail) => {
    const t = db.transaction('dosya', mode);
    const r = fn(t.objectStore('dosya'));
    t.oncomplete = () => ok(r.result);
    t.onerror = t.onabort = () => fail(t.error);
  });
  return {
    get: (url) => run('readonly', (o) => o.get(url)),
    put: (url, buf) => run('readwrite', (o) => o.put(buf.buffer, url)),
  };
}

async function download() {
  const store = await modelStore();
  let done = 0;
  const out = {};
  for (const [name, size] of Object.entries(FILES)) {
    const url = BASE + name;
    const hit = await store.get(url);
    if (hit?.byteLength === size) {
      out[name] = hit;
      done += size;
      continue;
    }
    const res = await fetch(url);
    if (!res.ok) throw new Error('indirme ' + res.status);
    const buf = new Uint8Array(size);
    let at = 0;
    for (const reader = res.body.getReader(); ;) {
      const { done: end, value } = await reader.read();
      if (end) break;
      if (at + value.length > size) throw new Error('dosya boyutu hatalı');
      buf.set(value, at);
      at += value.length;
      postMessage({ type: 'download', percent: Math.floor(((done + at) / TOTAL) * 100) });
    }
    if (at !== size) throw new Error('indirme yarım kaldı');
    // Kayda sığmazsa ses yine çalışır, yalnızca sonraki açılışta yeniden iner.
    await store.put(url, buf).catch(() => {});
    out[name] = buf.buffer;
    done += size;
  }
  return out;
}

async function load() {
  if (self.TEK_DOSYA) {
    ort.env.wasm.wasmBinary = await new Response(
      new Blob([await self.TEK_DOSYA]).stream().pipeThrough(new DecompressionStream('gzip'))).arrayBuffer();
  }
  const f = await download();
  postMessage({ type: 'loading' });
  const session = async (name) => {
    const s = await ort.InferenceSession.create(new Uint8Array(f[name]), { executionProviders: ['wasm'] });
    delete f[name];
    return s;
  };
  const duration = await session('duration_predictor.int8.onnx');
  const encoder = await session('text_encoder.int8.onnx');
  const estimator = await session('vector_estimator.int8.onnx');
  const vocoder = await session('vocoder.int8.onnx');
  const head = 48; // 6 adet int64: [10, 50, 256, 10, 8, 16]
  const ttl = 50 * 256, dp = 8 * 16;
  return {
    duration, encoder, estimator, vocoder,
    ids: new Int32Array(f['unicode_indexer.bin']),
    styleTtl: new ort.Tensor('float32', new Float32Array(f['voice.bin'], head + VOICE * ttl * 4, ttl).slice(), [1, 50, 256]),
    styleDp: new ort.Tensor('float32', new Float32Array(f['voice.bin'], head + (10 * ttl + VOICE * dp) * 4, dp).slice(), [1, 8, 16]),
  };
}

function gaussian(n) {
  const out = new Float32Array(n);
  for (let i = 0; i < n; i++) out[i] = Math.sqrt(-2 * Math.log(1 - Math.random())) * Math.cos(2 * Math.PI * Math.random());
  return out;
}

async function speak(e, { lang, text }) {
  let t = text.normalize('NFKD');
  if (!/[.!?;:,…؟،؛]$/.test(t)) t += '.';
  const ids = [];
  for (const ch of `<${lang}>${t}</${lang}>`) {
    const id = e.ids[ch.codePointAt(0)];
    if (id >= 0) ids.push(BigInt(id));
  }
  const n = ids.length;
  const text_ids = new ort.Tensor('int64', BigInt64Array.from(ids), [1, n]);
  const text_mask = new ort.Tensor('float32', new Float32Array(n).fill(1), [1, 1, n]);
  const { duration } = await e.duration.run({ text_ids, text_mask, style_dp: e.styleDp });
  const samples = Math.floor(duration.data[0] * RATE);
  const len = Math.max(1, Math.ceil(samples / HOP));
  const { text_emb } = await e.encoder.run({ text_ids, text_mask, style_ttl: e.styleTtl });
  const latent_mask = new ort.Tensor('float32', new Float32Array(len).fill(1), [1, 1, len]);
  const total_step = new ort.Tensor('float32', Float32Array.of(STEPS), [1]);
  let latent = new ort.Tensor('float32', gaussian(CHANNELS * len), [1, CHANNELS, len]);
  for (let i = 0; i < STEPS; i++) {
    const r = await e.estimator.run({
      noisy_latent: latent, text_emb, text_mask, latent_mask, total_step,
      style_ttl: e.styleTtl,
      current_step: new ort.Tensor('float32', Float32Array.of(i), [1]),
    });
    latent = new ort.Tensor('float32', r.denoised_latent.data.slice(), [1, CHANNELS, len]);
  }
  const { wav_tts } = await e.vocoder.run({ latent });
  return wav_tts.data.slice(0, samples);
}

async function synthesize(segments) {
  engine ??= load().catch((err) => {
    engine = undefined;
    throw err;
  });
  const e = await engine;
  postMessage({ type: 'ready' });
  const pieces = [];
  for (const s of segments) pieces.push(await speak(e, s), new Float32Array(Math.floor((RATE * s.pause) / 1000)));
  const pcm = new Int16Array(pieces.reduce((a, p) => a + p.length, 0));
  let at = 0;
  for (const p of pieces) for (const v of p) pcm[at++] = Math.max(-1, Math.min(1, v)) * 32767;
  return pcm;
}

if (self.TEK_DOSYA) self.TEK_DOSYA = new Promise((ok) => (self.motorGeldi = ok));

onmessage = async ({ data }) => {
  if (data.motor) return self.motorGeldi(data.motor);
  try {
    const pcm = await synthesize(data.segments);
    postMessage({ type: 'audio', id: data.id, pcm: pcm.buffer }, [pcm.buffer]);
  } catch (err) {
    console.error(err);
    postMessage({ type: 'error', id: data.id, message: String(err) });
  }
};
