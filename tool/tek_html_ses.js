// Tek dosya kipinde motoru ve ses modelini sayfa getirir, worker'a verir.
window.tekDosyaWorker = () => {
  const code = document.getElementById('w-kod').textContent;
  const w = new Worker(URL.createObjectURL(new Blob([code], { type: 'text/javascript' })));
  loadVoice((percent) => w.onmessage({ data: { type: 'download', percent } }))
    .then(({ motor, model }) => w.postMessage({ motor, model }, [motor, ...Object.values(model)]))
    .catch((err) => w.onerror(err));
  return w;
};

async function loadVoice(progress) {
  const store = await openVoiceStore();
  const total = SES.files.reduce((a, f) => a + f.size, 0);
  let done = 0;
  const model = {};
  for (const f of SES.files) {
    const hit = await store.get(f.name).catch(() => null);
    if (hit?.byteLength === f.size) {
      model[f.name] = hit;
      done += f.size;
      continue;
    }
    const buf = new Uint8Array(f.size);
    let at = 0;
    for (const part of f.parts) {
      const res = await fetch(SES.base + part);
      if (!res.ok) throw new Error(`indirme ${res.status}`);
      for (const reader = res.body.getReader(); ;) {
        const { done: end, value } = await reader.read();
        if (end) break;
        if (at + value.length > f.size) throw new Error('dosya boyutu hatalı');
        buf.set(value, at);
        at += value.length;
        progress(Math.floor(((done + at) / total) * 100));
      }
    }
    if (at !== f.size) throw new Error('indirme yarım kaldı');
    await store.put(f.name, buf.buffer).catch(() => {});
    model[f.name] = buf.buffer;
    done += f.size;
  }
  let { motor } = model;
  delete model.motor;
  motor ??= await inlineEngine();
  return { motor, model };
}

function inlineEngine() {
  const s = atob(document.getElementById('w-motor').textContent);
  const b = new Uint8Array(s.length);
  for (let i = 0; i < b.length; i++) b[i] = s.charCodeAt(i);
  return new Response(new Blob([b]).stream().pipeThrough(new DecompressionStream('gzip'))).arrayBuffer();
}

/** Kayıt alanı kapalıysa ses yine çalışır, yalnızca her açılışta yeniden iner. */
async function openVoiceStore() {
  try {
    const db = await new Promise((ok, fail) => {
      const r = indexedDB.open('ses-modeli', 1);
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
    return { get: (k) => run('readonly', (o) => o.get(k)), put: (k, v) => run('readwrite', (o) => o.put(v, k)) };
  } catch {
    return { get: async () => null, put: async () => {} };
  }
}
