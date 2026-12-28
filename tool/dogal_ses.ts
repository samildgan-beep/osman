// Doğal ses motoru (ZONOS3-Mini, WebGPU). ses-worker.js ile aynı mesajları konuşur.
// Derleme: tool/dogal_derle.sh. "zonos" kısaltması Zyphra/ZONOS3-Mini deposundaki servers/web/src klasörüdür (MIT).
/// <reference lib="webworker" />
import { runJob, planGenerate } from 'zonos/api/generate';
import type { Engine } from 'zonos/api/engine';
import { Backbone } from 'zonos/backbone';
import { Gpu, initGpu } from 'zonos/gpu/device';
import { modelHp } from 'zonos/prompt';
import { LocalSpecSink } from 'zonos/spec-sink';
import { createTokenizer } from 'zonos/tokenizer';
import { ZacStream } from 'zonos/zac';
import { dizinOku, eskiyiSil, yukle } from './dogal_yukle';
// @ts-ignore
import { tighten } from '../docs/sessizlik.js';

declare const self: DedicatedWorkerGlobalScope;
const BASE = new URL('model/', self.location.href).href; // tool/ses_kucult.py çıktısı
const RATE = 44100;
const SEED = 1; // her parçada aynı ses rengi

/** Okuyucu ya örnek ses kodlarıyla ya da yalnızca ses kimliğiyle (M2) tanımlanır. */
type Voice = { mode: string; codes: Int32Array | null; embedding: Float32Array | null };

let lost = '';
let loading: Promise<{ engine: Engine; voice: Voice }> | undefined;

async function load() {
  const gpu = new Gpu(await initGpu((m) => (lost = m)));
  const index = await dizinOku(BASE);
  const total = [...index.backbone.dosyalar, ...index.zac.dosyalar].reduce((a, d) => a + d.boyut, 0);
  let loaded = 0;
  let shown = -1;
  const progress = (n: number) => {
    loaded += n;
    const percent = Math.floor((loaded / total) * 100);
    if (percent !== shown && loaded < total) self.postMessage({ type: 'download', percent: (shown = percent) });
  };
  const weights = await yukle(gpu, BASE, index, 'backbone', progress);
  const codecWeights = await yukle(gpu, BASE, index, 'zac', progress);
  eskiyiSil().catch(() => {});
  self.postMessage({ type: 'loading' });
  // Dosya adını sayfa verir: .i16 = 15 Hz ses kodları [kare][10], .f32 = 192 sayılık ses kimliği.
  const name = new URLSearchParams(self.location.search).get('ses');
  const res = await fetch(new URL(`${name}`, self.location.href));
  if (!res.ok) throw new Error('indirme ' + res.status);
  const data = await res.arrayBuffer();
  const voice: Voice = name!.endsWith('.f32')
    ? { mode: 'embedding', codes: null, embedding: new Float32Array(data) }
    : { mode: 'reference', codes: Int32Array.from(new Int16Array(data)), embedding: null };
  const zac = await ZacStream.create(gpu, codecWeights, (p) => new LocalSpecSink(p));
  const engine: Engine = {
    hp: modelHp(weights.meta), modelFile: '', backbone: new Backbone(gpu, weights, []), tokenizer: createTokenizer(),
    decoders: [{ id: 'keep2_plain', checkpoint: '', headroomDb: Number(codecWeights.meta.headroom_db ?? 3), codec: async () => zac }],
    steer: null, controlsDoc: null, laci: new Map(), voices: [], edit: null,
    embedSpeaker: () => Promise.reject(new Error('yok')), encodeReference: () => Promise.reject(new Error('yok')),
  };
  return { engine, voice };
}

async function speak({ engine, voice }: { engine: Engine; voice: Voice }, lang: string, text: string) {
  const speakers = {
    checkpointModes: () => [voice.mode],
    resolveRequest: async () => voice,
  } as unknown as Parameters<typeof planGenerate>[1];
  const body = { text, language: lang, seed: SEED, stream: false, max_tokens: 15 * (6 + Math.ceil(text.length / 5)) };
  const plan = await planGenerate(engine, speakers, body, null, undefined);
  const parts: Float32Array[] = [];
  await runJob(engine, plan, (pcm) => parts.push(pcm.slice()), () => false);
  const out = new Float32Array(parts.reduce((a, p) => a + p.length, 0));
  let at = 0;
  for (const p of parts) { out.set(p, at); at += p.length; }
  if (lost) throw new Error(lost);
  if (!out.length) throw new Error('ses üretilemedi');
  return out;
}

async function synthesize(segments: { lang: string; text: string; pause: number }[]) {
  loading ??= load();
  const e = await loading;
  self.postMessage({ type: 'ready' });
  const pieces: Float32Array[] = [];
  for (const s of segments) pieces.push(tighten(await speak(e, s.lang, s.text), RATE), new Float32Array(Math.floor((RATE * s.pause) / 1000)));
  const pcm = new Int16Array(pieces.reduce((a, p) => a + p.length, 0));
  let at = 0;
  for (const p of pieces) for (const v of p) pcm[at++] = Math.max(-1, Math.min(1, v)) * 32767;
  return pcm;
}

let queue = Promise.resolve();
self.onmessage = ({ data }) => {
  queue = queue.then(async () => {
    try {
      const pcm = await synthesize(data.segments);
      self.postMessage({ type: 'audio', id: data.id, pcm: pcm.buffer }, [pcm.buffer]);
    } catch (err) {
      console.error(err);
      self.postMessage({ type: 'error', id: data.id, message: String(err) });
    }
  });
};
