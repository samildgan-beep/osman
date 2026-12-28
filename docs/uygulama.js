const $ = (id) => document.getElementById(id);
const SPEEDS = [1, 1.25, 1.5, 1.75, 2];
const RATE = 44100;
// Doğal seslerin hepsi aynı modeli kullanır; model bir kez iner.
const NATURAL = { natural: true, size: '495 MB', ready: 'dogal-hazir-2' };
const VOICES = {
  // version: ses ayarı değişince artırılır, eski ayarla hazırlanmış sesler silinir.
  dogal: { ...NATURAL, name: 'Doğal M2', version: 'dogal-1', script: 'dogal/ses-dogal.js?ses=m2.f32' },
  rodrigo: { ...NATURAL, name: 'Rodrigo', version: 'rodrigo-1', script: 'dogal/ses-dogal.js?ses=rodrigo.i16' },
  thaddeus: { ...NATURAL, name: 'Thaddeus', version: 'thaddeus-1', script: 'dogal/ses-dogal.js?ses=thaddeus.i16' },
  arjun: { ...NATURAL, name: 'Arjun', version: 'arjun-1', script: 'dogal/ses-dogal.js?ses=arjun.i16' },
  hafif: { name: 'Hafif M2', version: 'm2-2', script: 'ses-worker.js', size: '145 MB', ready: 'ses-hazir' },
};
const MAX_JOIN_SECONDS = 600;

// ------------------------------------------------------------------- kayıtlar

const db = await new Promise((ok) => {
  try {
    const r = indexedDB.open('vaaz-okuyucu', 1);
    r.onupgradeneeded = () => {
      r.result.createObjectStore('vaaz', { keyPath: 'id' });
      r.result.createObjectStore('ses'); // anahtar: [vaaz kimliği, parça sırası]
    };
    r.onsuccess = () => ok(r.result);
    r.onerror = () => ok(null);
  } catch {
    ok(null); // önizleme ve gizli gezinti kayda izin vermeyebilir
  }
});
const request = db
  ? (store, mode, fn) => new Promise((ok, fail) => {
    const t = db.transaction(store, mode);
    const r = fn(t.objectStore(store));
    t.oncomplete = () => ok(r?.result);
    t.onerror = t.onabort = () => fail(t.error);
  })
  : memoryStore();

/** Kayıt alanı yoksa vaazlar sayfa açık kaldığı sürece bellekte durur. */
function memoryStore() {
  const sermons = new Map();
  return async (store, mode, fn) => {
    if (store === 'ses') return fn({ getAll: () => ({ result: [] }), getAllKeys: () => ({ result: [] }), put() {}, delete() {} })?.result;
    return fn({
      getAll: () => ({ result: [...sermons.values()] }),
      put: (s) => { sermons.set(s.id, s); },
      delete: (id) => { sermons.delete(id); },
    })?.result;
  };
}
const saveSermon = (s) => request('vaaz', 'readwrite', (o) => o.put(s));
const audioRange = (id) => (db ? IDBKeyRange.bound([id], [id, []]) : null);

function setting(key, fallback) {
  try { return JSON.parse(localStorage.getItem(key)) ?? fallback; } catch { return fallback; }
}
function setSetting(key, v) {
  try { localStorage.setItem(key, JSON.stringify(v)); } catch { /* gizli gezinti */ }
}

// --------------------------------------------------------------------- biçim

function minutes(sec) {
  if (sec < 60) return "1 dk'dan az";
  const m = Math.round(sec / 60);
  return m < 60 ? `${m} dk` : `${Math.floor(m / 60)} sa${m % 60 ? ` ${m % 60} dk` : ''}`;
}
let toastTimer;
function toast(text) {
  $('bildirim').textContent = text;
  $('bildirim').hidden = false;
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => ($('bildirim').hidden = true), 5000);
}

// ---------------------------------------------------------------- seslendirme

// Doğal ses WebGPU ister; olmayan telefonda yalnızca hafif ses seçilebilir.
const canNatural = !window.tekDosyaWorker && !!(await navigator.gpu?.requestAdapter().catch(() => null))
  && !!globalThis.caches;
let voice = window.tekDosyaWorker ? 'hafif' : setting('ses-turu', null); // null: henüz seçilmedi
if (!VOICES[voice] || (VOICES[voice].natural && !canNatural)) voice = null;
const isNatural = () => !!VOICES[voice]?.natural;
// Doğal ses açılırken sayfa iki kez kapanmışsa telefonun belleği yetmiyordur.
const TRY = 'dogal-deneme';
if (isNatural() && setting(TRY, 0) >= 2) {
  chooseVoice('hafif');
  toast('Doğal ses bu telefona ağır geldi, hafif sese geçildi.');
}
let failures = 0; // doğal seste art arda hata

function chooseVoice(name) {
  voice = name;
  setSetting('ses-turu', name);
  setSetting(TRY, 0);
}

/** Açık vaaz varken ses değişince hazır sesleri bırakıp yenisiyle baştan hazırlar. */
function switchVoice(name) {
  if (voice === name) return;
  chooseVoice(name);
  failures = 0;
  stopWorker('ses değişti');
  if (!sermon) return;
  const s = sermon;
  const resume = want;
  sermon = null;
  openSermon(s).then(() => { if (resume) play(); });
}

function stopWorker(reason) {
  for (const w of waiting.values()) w.fail(new Error(reason));
  waiting.clear();
  worker?.terminate();
  worker = undefined;
  voiceState = '';
}

// Örnek kayıtlar: bütün sesler aynı metni okur, dinlemek için model inmez.
const sample = new Audio();
sample.preload = 'none';
function drawSample() {
  for (const b of document.querySelectorAll('.dinle')) b.classList.toggle('caliyor', !sample.paused && sample.dataset.ses === b.dataset.ses);
}
for (const e of ['play', 'pause', 'ended']) sample.addEventListener(e, drawSample);
for (const b of document.querySelectorAll('.dinle')) {
  b.onclick = () => {
    const name = b.dataset.ses;
    if (!sample.paused && sample.dataset.ses === name) { sample.pause(); drawSample(); return; }
    if (want) pause();
    if (sample.dataset.ses !== name) sample.src = `ornek/${name}.mp3`;
    sample.dataset.ses = name;
    sample.currentTime = 0;
    sample.play().catch((err) => { if (err.name !== 'AbortError') toast('Örnek açılamadı, internet bağlantısını kontrol edin.'); });
  };
}
$('ses-kapat').onclick = () => $('ses-sec').close();
$('ses-sec').addEventListener('close', () => sample.pause());

function askVoice(then) {
  const d = $('ses-sec');
  d.returnValue = '';
  $('ses-neden').hidden = canNatural;
  if (!canNatural) {
    $('dogal-sesler').before($('hafif-ses')); // seçilebilen ses üstte dursun
    $('ses-neden').textContent = /iPhone|iPad/.test(navigator.userAgent) && !navigator.gpu
      ? 'Bu telefonda kullanılamıyor: iOS 26 ya da üstü gerekir. Ayarlar > Genel > Yazılım Güncelleme\'den bakabilirsiniz.'
      : 'Bu telefonun tarayıcısı doğal sesleri desteklemiyor.';
  }
  for (const b of d.querySelectorAll('.sec')) {
    const v = VOICES[b.value];
    b.querySelector('i').textContent = setting(v.ready, false) ? 'indirildi' : v.size;
    b.disabled = v.natural && !canNatural;
    b.setAttribute('aria-pressed', b.value === voice);
    // Çalma, telefonun izin vermesi için doğrudan dokunuşun içinde başlar.
    b.onclick = () => { sample.pause(); d.close(); switchVoice(b.value); then?.(); renderVoice(); };
  }
  d.showModal();
}

let worker;
let nextId = 0;
const waiting = new Map();
let voiceState = ''; // '', 'download', 'loading', 'ready'
let voicePercent = 0;

function synthesize(segments) {
  if (!worker) {
    worker = window.tekDosyaWorker?.() ?? new Worker(VOICES[voice].script, { type: 'module' });
    if (isNatural()) setSetting(TRY, setting(TRY, 0) + 1);
    worker.onmessage = ({ data }) => {
      if (data.type === 'audio' || data.type === 'error') {
        const w = waiting.get(data.id);
        waiting.delete(data.id);
        if (isNatural()) setSetting(TRY, 0);
        data.type === 'audio' ? w?.ok(data.pcm) : w?.fail(new Error(data.message));
        return;
      }
      voiceState = data.type;
      voicePercent = data.percent ?? 0;
      if (data.type === 'ready') {
        setSetting(VOICES[voice].ready, true);
        // PDF okuyucu da internetsiz kullanım için önbelleğe girsin.
        if (useHistory) for (const u of ['pdf-oku.js', 'pdf/pdf.min.mjs', 'pdf/pdf.worker.min.mjs']) fetch(u).catch(() => {});
      }
      renderStatus();
    };
    worker.onerror = (e) => {
      stopWorker(e.message || 'ses motoru açılamadı');
    };
  }
  return new Promise((ok, fail) => {
    const id = nextId++;
    waiting.set(id, { ok, fail });
    worker.postMessage({ id, segments });
  });
}

function wavHeader(bytes) {
  const v = new DataView(new ArrayBuffer(44));
  const tag = (at, s) => [...s].forEach((c, i) => v.setUint8(at + i, c.charCodeAt(0)));
  tag(0, 'RIFF'); v.setUint32(4, 36 + bytes, true); tag(8, 'WAVEfmt ');
  v.setUint32(16, 16, true); v.setUint16(20, 1, true); v.setUint16(22, 1, true);
  v.setUint32(24, RATE, true); v.setUint32(28, RATE * 2, true); v.setUint16(32, 2, true); v.setUint16(34, 16, true);
  tag(36, 'data'); v.setUint32(40, bytes, true);
  return v.buffer;
}
const silence = URL.createObjectURL(new Blob([wavHeader(RATE * 2), new Uint8Array(RATE * 2)], { type: 'audio/wav' }));

// ------------------------------------------------------------------- oynatıcı

const audio = new Audio();
audio.preload = 'auto';
try { navigator.audioSession.type = 'playback'; } catch { /* desteklenmiyor */ }

let sermon = null;
let pages = []; // metin.js çözümlemesi
let parts = []; // {page, paragraph, segments}
let clips = []; // hazır sesler: Blob (PCM)
let current = 0;
let want = false; // kullanıcı çalmasını istiyor
let finished = false;
let error = '';
let speed = setting('hiz', 1);
let track = null; // çalan dosya: {from, to, url, starts[]}
let run = 0; // başka vaaz açılınca eski hazırlığı durdurur
let preparing = false;
let restart = false; // hazırlığa yeni konumdan devam et

const seconds = (blob) => blob.size / 2 / RATE;

async function openSermon(s) {
  if (sermon?.id !== s.id) {
    const id = ++run;
    stopAudio();
    sermon = s;
    pages = JSON.parse(vaazAnalyze(JSON.stringify(s.pages)));
    parts = pages.flatMap((p, page) => p.paragraphs.flatMap((q, paragraph) =>
      q.parts.map((segments) => ({ page, paragraph, segments }))));
    clips = new Array(parts.length);
    current = Math.max(0, find(s.lastPage || 0, s.lastParagraph || 0));
    finished = false;
    error = '';
    shownKey = '';
    preparing = false;
    show('oynatici');
    render();
    const version = VOICES[voice]?.version;
    if (s.voice && s.voice === version) {
      const keys = await request('ses', 'readonly', (o) => o.getAllKeys(audioRange(s.id)));
      const blobs = await request('ses', 'readonly', (o) => o.getAll(audioRange(s.id)));
      if (id !== run) return;
      keys.forEach((k, i) => (clips[k[1]] ??= blobs[i]));
    } else if (version && s.voice) {
      // Eski ayarla hazırlanmış sesler yenileriyle karışmasın.
      await request('ses', 'readwrite', (o) => o.delete(audioRange(s.id)));
      if (id !== run) return;
    }
    if (version) s.voice = version;
    s.opened = Date.now();
    saveSermon(s).catch(() => {});
    trimAudio();
    // Ses daha önce indirildiyse beklemeden hazırlamaya başla.
    if (voice && setting(VOICES[voice].ready, false)) prepare();
    render();
  } else {
    show('oynatici');
    render();
  }
}

/** Yer kaplamasın diye yalnızca son açılan üç vaazın sesi saklanır. */
async function trimAudio() {
  const all = await request('vaaz', 'readonly', (o) => o.getAll());
  all.sort((a, b) => (b.opened || 0) - (a.opened || 0));
  const keep = new Set(all.slice(0, 3).map((s) => s.id));
  const keys = await request('ses', 'readonly', (o) => o.getAllKeys());
  const old = new Set(keys.map((k) => k[0]).filter((id) => !keep.has(id)));
  for (const id of old) await request('ses', 'readwrite', (o) => o.delete(audioRange(id)));
}

const find = (page, paragraph) =>
  parts.findIndex((p) => p.page > page || (p.page === page && p.paragraph >= paragraph));

/** Okunan yerden sona, sonra baştan okunan yere kadar bütün parçaları hazırlar. */
async function prepare() {
  restart = true;
  if (preparing) return;
  preparing = true;
  const id = run;
  try {
    let at = current;
    for (;;) {
      if (restart) { at = current; restart = false; }
      let i = -1;
      for (let k = 0; k < parts.length; k++) {
        const j = (at + k) % parts.length;
        if (!clips[j]) { i = j; break; }
      }
      if (i < 0) break;
      const pcm = await synthesize(parts[i].segments);
      if (id !== run) return;
      failures = 0;
      clips[i] = new Blob([pcm]);
      const key = [sermon.id, i];
      request('ses', 'readwrite', (o) => o.put(clips[i], key)).catch(() => {});
      if (want && !track && i === current) playCurrent();
      renderStatus();
    }
  } catch (err) {
    if (id !== run) return;
    console.error(err);
    if (isNatural()) stopWorker('yeniden');
    if (isNatural() && navigator.onLine && !/fetch|indirme|network|load failed/i.test(err.message)) {
      // Kilitli ekranda telefon grafik birimini kapatabilir: önce yeniden dener, olmazsa hafif sese geçer.
      preparing = false;
      if (++failures < 3) return whenVisible(() => { if (id === run) prepare(); });
      toast('Doğal ses bu telefonda çalışmadı, hafif sese geçildi.');
      return switchVoice('hafif');
    }
    error = navigator.onLine || voiceState === 'ready'
      ? 'Ses hazırlanamadı. Tekrar denemek için oynat tuşuna basın.'
      : 'Sesin ilk kez indirilmesi için internet gerekiyor.';
    if (!track) { want = false; audio.pause(); }
  } finally {
    if (id === run) { preparing = false; render(); }
  }
}

function whenVisible(f) {
  if (!document.hidden) return setTimeout(f, 500);
  document.addEventListener('visibilitychange', () => whenVisible(f), { once: true });
}
// Yükleme sürerken sayfayı kullanıcı kapatırsa bu bir çökme sayılmaz.
document.addEventListener('visibilitychange', () => {
  if (document.hidden && isNatural() && setting(TRY, 0)) setSetting(TRY, 0);
});
addEventListener('pagehide', () => { if (setting(TRY, 0)) setSetting(TRY, 0); });

/** Sıradaki hazır parçaları tek dosyada birleştirip çalar; arka planda da
 *  kesilmesin diye dosya değişimi olabildiğince seyrek olur. */
function playCurrent() {
  if (!clips[current]) return playSilence();
  const starts = [];
  const blobs = [];
  let t = 0;
  let to = current;
  for (; to < parts.length && clips[to] && t < MAX_JOIN_SECONDS; to++) {
    starts.push(t);
    blobs.push(clips[to]);
    t += seconds(clips[to]);
  }
  const size = blobs.reduce((a, b) => a + b.size, 0);
  const url = URL.createObjectURL(new Blob([wavHeader(size), ...blobs], { type: 'audio/wav' }));
  setSource(url, false);
  track = { from: current, to, url, starts };
  start();
  render();
}

/** Ses hazırlanırken sessizlik çalar; yoksa telefon sayfayı uykuya alıyor. */
function playSilence() {
  setSource(silence, true);
  start();
  render();
}

function setSource(url, loop) {
  if (track) URL.revokeObjectURL(track.url);
  track = null;
  audio.loop = loop;
  audio.src = url;
  applySpeed();
}
function start() {
  audio.play().catch((err) => {
    if (err.name === 'AbortError') return; // hemen ardından başka ses başladı
    want = false;
    render();
  });
}
function stopAudio() {
  want = false;
  audio.pause();
  if (track) URL.revokeObjectURL(track.url);
  track = null;
  audio.removeAttribute('src');
}
function applySpeed() {
  audio.defaultPlaybackRate = audio.playbackRate = speed;
  audio.preservesPitch = audio.webkitPreservesPitch = true;
}

function play() {
  if (!parts.length) return toast('Bu vaazda okunacak metin yok.');
  if (!voice) return askVoice(play);
  if (finished) { finished = false; current = 0; }
  want = true;
  error = '';
  if (track) { start(); render(); } else playCurrent();
  prepare();
}
function pause() {
  want = false;
  audio.pause();
  render();
}
function playFrom(page, paragraph = 0) {
  const i = find(page, paragraph);
  if (i < 0) return;
  if (!voice) return askVoice(() => playFrom(page, paragraph));
  current = i;
  finished = false;
  want = true;
  error = '';
  if (track && i >= track.from && i < track.to) {
    audio.currentTime = track.starts[i - track.from] + 0.01;
    start();
    render();
  } else playCurrent();
  remember();
  prepare();
}
function changePage(step) {
  const p = (parts[current]?.page ?? 0) + step;
  if (p >= 0 && p < pages.length) playFrom(p);
}
function remember() {
  const p = parts[current];
  if (!p) return;
  sermon.lastPage = p.page;
  sermon.lastParagraph = p.paragraph;
  saveSermon(sermon).catch(() => {});
}

audio.addEventListener('timeupdate', () => {
  if (!track || audio.seeking) return;
  let i = track.starts.length - 1;
  while (i > 0 && audio.currentTime < track.starts[i]) i--;
  if (track.from + i === current) return;
  current = track.from + i;
  remember();
  render();
});
audio.addEventListener('ended', () => {
  if (!track) return;
  const next = track.to;
  if (next >= parts.length) {
    finished = true;
    current = 0;
    stopAudio();
  } else {
    current = next;
    playCurrent();
    prepare();
  }
  remember();
  render();
});
// Telefon görüşmesi gibi dış kesintiler de duraklatır.
audio.addEventListener('pause', () => {
  if (want && !audio.ended && track && audio.currentTime < audio.duration - 0.2) { want = false; render(); }
});
audio.addEventListener('play', () => { if (!want && track) { want = true; render(); } });
if ('mediaSession' in navigator) {
  const on = (a, f) => { try { navigator.mediaSession.setActionHandler(a, f); } catch { /* desteklenmiyor */ } };
  on('play', play);
  on('pause', pause);
  on('previoustrack', () => changePage(-1));
  on('nexttrack', () => changePage(1));
}

// --------------------------------------------------------------------- arayüz

let shownKey = '';

function render() {
  if (!sermon) return;
  const pos = parts[current] ?? { page: 0, paragraph: 0 };
  const key = `${sermon.id}/${pos.page}`;
  if (key !== shownKey) {
    shownKey = key;
    renderPage(pos.page);
  }
  for (const [i, el] of [...$('govde').querySelectorAll('p')].entries()) {
    const now = i === pos.paragraph;
    if (now === el.hasAttribute('aria-current')) continue;
    if (now) el.setAttribute('aria-current', 'true');
    else el.removeAttribute('aria-current');
    if (now && i > 0) {
      const box = $('govde');
      box.scrollTo({ top: el.offsetTop - box.offsetTop - box.clientHeight / 4, behavior: 'smooth' });
    }
  }
  const b = $('oynat');
  b.classList.toggle('caliyor', want);
  b.classList.toggle('bekliyor', want && !track);
  b.setAttribute('aria-label', want ? 'Duraklat' : 'Oynat');
  $('onceki').disabled = pos.page === 0;
  $('sonraki').disabled = pos.page >= pages.length - 1;
  $('ilerleme').firstElementChild.style.width = `${finished ? 100 : (current / Math.max(1, parts.length)) * 100}%`;
  for (const el of $('hizlar').children) el.setAttribute('aria-pressed', Number(el.dataset.hiz) === speed);
  renderStatus();
  if ('mediaSession' in navigator) {
    navigator.mediaSession.playbackState = want ? 'playing' : 'paused';
    navigator.mediaSession.metadata = new MediaMetadata({
      title: sermon.title, artist: `${pos.page + 1}. sayfa`,
      artwork: [{ src: document.querySelector('link[rel=icon]').href, sizes: '192x192', type: 'image/png' }],
    });
  }
}

function renderPage(page) {
  $('baslik').textContent = sermon.title;
  $('sure').textContent = `Vaaz üslubuyla yaklaşık ${minutes(pages.reduce((a, p) => a + p.seconds, 0))}`;
  $('sayfalar').replaceChildren(...pages.map((_, i) => {
    const b = document.createElement('button');
    b.className = 'secim';
    b.textContent = i + 1;
    b.setAttribute('aria-label', `${i + 1}. sayfadan başlat`);
    b.setAttribute('aria-pressed', i === page);
    b.onclick = () => playFrom(i);
    return b;
  }));
  const chosen = $('sayfalar').children[page];
  $('sayfalar').scrollLeft = chosen.offsetLeft - $('sayfalar').clientWidth / 2;
  const h = document.createElement('h2');
  h.textContent = `${page + 1}. sayfa, yaklaşık ${minutes(pages[page].seconds)}`;
  $('govde').replaceChildren(h, ...pages[page].paragraphs.map((q, i) => {
    const p = document.createElement('p');
    p.textContent = q.text;
    if (q.arabic) { p.className = 'ar'; p.dir = 'rtl'; p.lang = 'ar'; }
    p.onclick = () => { if (!String(getSelection())) playFrom(page, i); };
    return p;
  }));
  $('govde').scrollTop = 0;
}

function renderStatus() {
  if (!sermon) return;
  const total = parts.length;
  const ready = parts.reduce((n, _, i) => n + (clips[i] ? 1 : 0), 0);
  let text = '';
  if (error) text = error;
  else if (preparing && voiceState === 'download') text = `Ses indiriliyor (yalnızca ilk sefer): %${voicePercent}`;
  else if (preparing && voiceState !== 'ready') text = 'Ses açılıyor';
  else if (preparing) text = `Vaaz hazırlanıyor: %${Math.floor((ready / total) * 100)}`;
  else if (ready === total && total) text = db && useHistory ? 'Vaazın tamamı hazır, internetsiz de çalar' : 'Vaazın tamamı hazır';
  else if (voice && !setting(VOICES[voice].ready, false)) text = `İlk çalmada ses indirilir (${VOICES[voice].size}), Wi-Fi önerilir`;
  else if (!voice) text = 'İlk çalmada ses indirilir, Wi-Fi önerilir';
  $('durum').textContent = text;
  $('durum').classList.toggle('hata', !!error);
}

function renderVoice() {
  $('ses').hidden = $('ses-2').hidden = !useHistory;
  $('ses').textContent = voice ? `Ses: ${VOICES[voice].name}` : 'Ses seç';
}
$('ses').onclick = $('ses-2').onclick = () => askVoice();

let library = [];
let group = null; // seçili grup, null: tümü

async function renderList() {
  renderVoice();
  library = await request('vaaz', 'readonly', (o) => o.getAll());
  library.sort((a, b) => b.id - a.id);
  drawList();
}

/** Büyük/küçük harf, şapka, hareke ve ı/i farkı aramayı etkilemez. */
const fold = (t) => t.toLocaleLowerCase('tr').normalize('NFD').replace(/[\p{M}\u0640'’‘]/gu, '')
  .replaceAll('ı', 'i').replaceAll('ٱ', 'ا').replaceAll('ى', 'ي').replace(/\s+/g, ' ').trim();
const groups = () => [...new Set(library.map((s) => s.group).filter(Boolean))].sort((a, b) => a.localeCompare(b, 'tr'));

function chip(text, pressed, onclick) {
  const b = document.createElement('button');
  b.type = 'button';
  b.className = 'secim';
  b.textContent = text;
  b.setAttribute('aria-pressed', pressed);
  b.onclick = onclick;
  return b;
}

function drawList() {
  const names = groups();
  if (!names.includes(group)) group = null;
  $('bos').hidden = library.length > 0;
  $('bul').hidden = !library.length;
  $('gruplar').hidden = !names.length;
  $('gruplar').replaceChildren(...[null, ...names].map((g) => chip(g ?? 'Tümü', g === group, () => { group = g; drawList(); })));
  const q = fold($('ara').value);
  const found = [];
  for (const s of library) {
    if (group && s.group !== group) continue;
    if (!q || fold(`${s.title} ${s.group ?? ''}`).includes(q)) { found.push([s]); continue; }
    const page = s.pages.findIndex((p) => fold(p.join(' ')).includes(q));
    if (page >= 0) found.push([s, page]);
  }
  $('yok').hidden = !library.length || found.length > 0;
  $('vaazlar').replaceChildren(...found.map(([s, page]) => {
    const li = document.createElement('li');
    const open = document.createElement('button');
    open.className = 'ac';
    const b = document.createElement('b');
    b.textContent = s.title;
    const small = document.createElement('small');
    small.textContent = [
      page === undefined ? '' : `${page + 1}. sayfada geçiyor`, group ? '' : s.group,
      `${s.pages.length} sayfa, yaklaşık ${minutes(s.seconds)}`,
    ].filter(Boolean).join(' · ');
    open.append(b, small);
    open.onclick = () => { push('oynatici'); openSermon(sermon?.id === s.id ? sermon : s); };
    const edit = document.createElement('button');
    edit.className = 'duzenle';
    edit.textContent = 'Düzenle';
    edit.setAttribute('aria-label', `${s.title} vaazını düzenle`);
    edit.onclick = () => editSermon(s);
    li.classList.toggle('calan', want && sermon?.id === s.id);
    li.append(open, edit);
    return li;
  }));
}
$('ara').oninput = drawList;

function editSermon(s) {
  const d = $('duzen');
  const input = $('grup-adi');
  d.querySelector('p').textContent = s.title;
  input.value = s.group ?? '';
  const draw = () => {
    const now = input.value.trim();
    $('grup-sec').replaceChildren(...groups().map((g) => chip(g, g === now, () => { input.value = g === now ? '' : g; draw(); })));
  };
  input.oninput = draw;
  draw();
  $('grup-kaydet').onclick = async () => {
    // Çalan vaazın kaldığı yer eski kopyayla ezilmesin.
    const target = sermon?.id === s.id ? sermon : s;
    const name = input.value.trim().replace(/\s+/g, ' ');
    target.group = groups().find((g) => fold(g) === fold(name)) ?? name;
    d.close();
    try { await saveSermon(target); } catch (err) { console.error(err); toast('Kaydedilemedi.'); }
    renderList();
  };
  input.onkeydown = (e) => { if (e.key === 'Enter') $('grup-kaydet').click(); };
  $('vazgec').onclick = () => d.close();
  $('vaaz-sil').onclick = () => { d.close(); askDelete(s); };
  d.showModal();
}

function askDelete(s) {
  const d = $('sil');
  d.querySelector('p').textContent = s.title;
  d.returnValue = '';
  d.onclose = async () => {
    if (d.returnValue !== 'evet') return;
    if (sermon?.id === s.id) { run++; stopAudio(); sermon = null; preparing = false; }
    await request('vaaz', 'readwrite', (o) => o.delete(s.id));
    await request('ses', 'readwrite', (o) => o.delete(audioRange(s.id)));
    renderList();
  };
  for (const b of d.querySelectorAll('button')) b.onclick = () => d.close(b.value);
  d.showModal();
}

// Tek dosyada ve gömülü sayfada tarayıcı geçmişi güvenilir değil; orada kullanılmaz.
const useHistory = !window.tekDosyaWorker;
function push(view, replace) {
  if (useHistory) history[replace ? 'replaceState' : 'pushState']({ view }, '');
}

function show(view) {
  for (const id of ['liste', 'metin', 'oynatici']) $(id).hidden = id !== view;
  if (view === 'liste') renderList();
}

async function addSermon(title, d) {
  const short = title.length <= 60 ? title : title.slice(0, Math.max(20, title.lastIndexOf(' ', 57))) + '…';
  const s = { id: Date.now(), title: short, pages: d.pages, seconds: d.seconds, group: group ?? '' };
  await saveSermon(s);
  navigator.storage?.persist?.().catch(() => {});
  push('oynatici', true);
  openSermon(s);
}

async function openPdf(bytes) {
  if (!useHistory) return { error: 'PDF yalnızca web sitesinde açılıyor. Metni kopyalayıp yapıştırabilirsiniz.' };
  toast('PDF okunuyor');
  const [pdfjs, { readPdf }] = await Promise.all([import('./pdf/pdf.min.mjs'), import('./pdf-oku.js')]);
  pdfjs.GlobalWorkerOptions.workerSrc = new URL('pdf/pdf.worker.min.mjs', location.href).href;
  let pages;
  try {
    pages = await readPdf(pdfjs, bytes);
  } catch (err) {
    console.error(err);
    return { error: err.name === 'PasswordException' ? 'Bu PDF şifreli, açılamadı.' : 'Bu PDF açılamadı. Dosya bozuk olabilir.' };
  }
  if (!pages.length) return { error: 'Bu PDF taranmış görüntülerden oluşuyor, içinde okunacak yazı yok. Word dosyasını ya da metnini kullanın.' };
  $('bildirim').hidden = true;
  return JSON.parse(vaazPaginate(pages.map((p) => p.join('\n')).join('\f')));
}

$('dosya').onchange = async (e) => {
  const f = e.target.files[0];
  if (!f) return;
  try {
    const type = f.name.match(/\.(pdf|docx?|txt)$/i)?.[1].toLowerCase() ?? (f.type === 'application/pdf' ? 'pdf' : '');
    if (!type) return toast('Yalnızca PDF, Word (.docx, .doc) ve .txt dosyaları açılabiliyor.');
    const bytes = new Uint8Array(await f.arrayBuffer());
    const d = type === 'pdf' ? await openPdf(bytes) : JSON.parse(vaazReadFile(bytes, type !== 'txt'));
    if (d.error) return toast(d.error);
    if (!d.pages.length) return toast('Dosyada okunacak metin bulunamadı.');
    push('oynatici');
    await addSermon(f.name.replace(/\.[^.]+$/, ''), d);
  } catch (err) {
    console.error(err);
    toast('Dosya açılamadı.');
  } finally {
    e.target.value = '';
  }
};

let draft;
$('yapistir').onclick = () => {
  push('metin');
  show('metin');
  if (!$('alan').value && setting('taslak', '')) {
    $('alan').value = setting('taslak', '');
    $('alan').oninput();
  }
  $('alan').focus();
};
$('alan').oninput = () => {
  setSetting('taslak', $('alan').value);
  draft = JSON.parse(vaazPaginate($('alan').value));
  const n = draft.pages.length;
  $('ozet').textContent = n ? `${n} sayfa, vaaz üslubuyla yaklaşık ${minutes(draft.seconds)}` : '\u00a0';
  $('kaydet').disabled = !n;
};
$('kaydet').onclick = async () => {
  $('kaydet').disabled = true;
  try {
    await addSermon(draft.title, draft);
    $('alan').value = '';
    setSetting('taslak', '');
    $('ozet').textContent = '\u00a0';
  } catch (err) {
    console.error(err);
    $('kaydet').disabled = false;
    toast('Vaaz kaydedilemedi.');
  }
};

$('hizlar').append(...SPEEDS.map((v) => {
  const b = document.createElement('button');
  b.className = 'secim';
  b.dataset.hiz = v;
  b.textContent = `${String(v).replace('.', ',')}×`;
  b.onclick = () => { speed = v; setSetting('hiz', v); applySpeed(); render(); };
  return b;
}));
$('oynat').onclick = () => (want ? pause() : play());
$('onceki').onclick = () => changePage(-1);
$('sonraki').onclick = () => changePage(1);
for (const b of document.querySelectorAll('.geri')) b.onclick = () => (useHistory ? history.back() : show('liste'));
window.onpopstate = (e) => {
  const view = e.state?.view;
  show(view === 'metin' || (view === 'oynatici' && sermon) ? view : 'liste');
};
// iPhone ana ekran uygulamasının kayıtları Safari'den ayrıdır; bu yüzden ilk adım eklemek.
const installed = navigator.standalone || matchMedia('(display-mode: standalone)').matches;
$('ekle').hidden = !useHistory || installed;
$('ekle').querySelector('span').textContent = /iPhone|iPad/.test(navigator.userAgent)
  ? 'Safari\'de Paylaş düğmesine, sonra “Ana Ekrana Ekle”ye dokunun ve uygulamayı oradan açın.'
  : 'Tarayıcı menüsünden “Ana ekrana ekle”yi seçin ve uygulamayı oradan açın.';
// iPhone kendisi kurulum önermez, eklendiğini Safari'ye de bildirmez; kapatılan hatırlatma bir hafta sonra yeniden çıkar.
$('kur').hidden = !useHistory || installed || !/iPhone/.test(navigator.userAgent)
  || setting('kur-eklendi', false) || Date.now() - setting('kur-kapandi', 0) < 7 * 864e5;
$('kur-kapat').onclick = () => { $('kur').hidden = true; setSetting('kur-kapandi', Date.now()); };
$('kur-tamam').onclick = () => { $('kur').hidden = true; setSetting('kur-eklendi', true); };
if (useHistory) history.replaceState(null, '');
show('liste');

if ('serviceWorker' in navigator && !window.tekDosyaWorker) {
  // İlk açılışta bir kez yenilenir; çok çekirdekli çalışma ancak öyle açılıyor.
  navigator.serviceWorker.register('sw.js').then(() => navigator.serviceWorker.ready).then(() => {
    if (!crossOriginIsolated && !sessionStorage.getItem('yenilendi') && !sermon && $('metin').hidden) {
      sessionStorage.setItem('yenilendi', '1');
      location.reload();
    }
  }).catch(console.error);
}
