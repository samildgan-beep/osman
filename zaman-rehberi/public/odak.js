// Odak sayacı. Bitiş anı saklandığı için sekme uyusa da, sayfa yenilense de süre doğru kalır.
'use strict';
{
  const $ = (id) => document.getElementById(id);
  const wedge = $('wedge'), left = $('left'), phase = $('phase'), go = $('go'), stop = $('stop'), msg = $('fmsg');
  const segs = [...document.querySelectorAll('.seg button')], member = !!document.querySelector('.tasks');
  const KEY = 'zr-sayac', NS = 'http://www.w3.org/2000/svg', title = document.title;
  let cfg = { m: 25, b: 5 }, run = null, timer, sound;

  for (let i = 0; i < 60; i++) { const l = document.createElementNS(NS, 'line'), a = (i / 60) * 2 * Math.PI, r = i % 5 ? 141 : 134; l.setAttribute('x1', 160 + Math.sin(a) * r); l.setAttribute('y1', 160 - Math.cos(a) * r); l.setAttribute('x2', 160 + Math.sin(a) * 148); l.setAttribute('y2', 160 - Math.cos(a) * 148); if (!(i % 5)) l.setAttribute('class', 't5'); $('ticks').append(l); }
  const pie = (f) => {
    if (f >= 0.9999) return wedge.setAttribute('d', 'M160 28a132 132 0 1 1-.01 0z');
    const a = f * 2 * Math.PI;
    wedge.setAttribute('d', f <= 0 ? '' : `M160 160V28A132 132 0 ${f > 0.5 ? 1 : 0} 1 ${160 + Math.sin(a) * 132} ${160 - Math.cos(a) * 132}Z`);
  };
  const store = () => { uyanik(); try { run ? localStorage.setItem(KEY, JSON.stringify(run)) : localStorage.removeItem(KEY); } catch { /* depolama kapalı */ } };
  const show = () => {
    const total = run ? run.total : cfg.m * 60000, ms = run ? Math.max(0, run.paused ?? run.end - Date.now()) : total;
    const s = Math.ceil(ms / 1000), t = `${Math.floor(s / 60)}:${String(s % 60).padStart(2, '0')}`;
    left.textContent = t; pie(ms / total);
    phase.textContent = run?.rest ? 'Mola' : 'Odak';
    document.title = run ? `${t} · ${run.rest ? 'Mola' : 'Odak'}` : title;
    go.textContent = !run ? 'Başlat' : run.paused != null ? 'Devam et' : 'Duraklat';
    stop.hidden = !run; segs.forEach((b) => { b.disabled = !!run; });
    return ms;
  };
  const ring = () => { if (!sound) return; [0, 0.35, 0.7].forEach((d) => { const o = sound.createOscillator(), g = sound.createGain(), t = sound.currentTime + d; o.frequency.value = 660; g.gain.setValueAtTime(0.25, t); g.gain.exponentialRampToValueAtTime(0.001, t + 0.3); o.connect(g).connect(sound.destination); o.start(t); o.stop(t + 0.32); }); };
  const save = async (minutes, task) => {
    if (!member || minutes < 1) return false;
    try { await window.zrPost('/odak/kayit', new URLSearchParams({ minutes, task })); return true; } catch (e) { msg.textContent = `Blok kaydedilemedi: ${e.message}`; return false; }
  };
  const finish = async (early) => {
    clearInterval(timer);
    const r = run, worked = Math.round((r.total - Math.max(0, r.paused ?? r.end - Date.now())) / 60000);
    if (r.rest) { run = null; store(); show(); if (!early) { ring(); msg.textContent = 'Mola bitti. Hazırsan yeni bir blok başlat.'; } return; }
    run = early ? null : { rest: true, total: r.b * 60000, end: Date.now() + r.b * 60000, b: r.b };
    store(); show();
    if (!early) { ring(); timer = setInterval(tick, 250); }
    const ok = await save(early ? worked : r.total / 60000, r.task);
    if (ok) msg.textContent = `${early ? worked : r.total / 60000} dakika haftana eklendi.${early ? '' : ' Mola başladı.'}`;
    else if (!member) msg.textContent = early ? 'Blok bitti.' : 'Blok tamam. Mola başladı.';
    else if (early && worked < 1) msg.textContent = 'Bir dakikadan kısa olduğu için kaydedilmedi.';
    if (ok && early) setTimeout(() => location.reload(), 1200);
  };
  // Sayaç çalışırken ekran açık kalır; telefon uyursa bitiş sesi çalamaz.
  let kilit = null;
  const uyanik = async () => {
    const gerek = !!run && run.paused == null && !document.hidden;
    try {
      if (gerek && navigator.wakeLock && (!kilit || kilit.released)) { kilit = await navigator.wakeLock.request('screen'); if (!run || run.paused != null) uyanik(); }
      else if (!gerek && kilit) { const k = kilit; kilit = null; await k.release(); }
    } catch { /* pil tasarrufunda izin verilmeyebilir */ }
  };
  document.addEventListener('visibilitychange', uyanik);
  const tick = () => { if (show() <= 0) finish(false); };

  go.addEventListener('click', () => {
    sound ??= new (window.AudioContext || window.webkitAudioContext)();
    if (!run) { run = { total: cfg.m * 60000, end: Date.now() + cfg.m * 60000, b: cfg.b, task: document.querySelector('input[name=task]:checked')?.value || '' }; msg.textContent = run.task ? `Bu blok: ${run.task}` : 'Telefonu başka odaya koy. İlk dakikalar zordur, kalkma.'; }
    else if (run.paused != null) { run.end = Date.now() + run.paused; delete run.paused; }
    else { run.paused = Math.max(0, run.end - Date.now()); clearInterval(timer); store(); show(); return; }
    clearInterval(timer); timer = setInterval(tick, 250); store(); show();
  });
  stop.addEventListener('click', () => run && finish(true));
  segs.forEach((b) => b.addEventListener('click', () => { cfg = { m: +b.dataset.m, b: +b.dataset.b }; segs.forEach((x) => x.setAttribute('aria-pressed', x === b)); show(); }));
  try { run = JSON.parse(localStorage.getItem(KEY)); } catch { run = null; }
  if (run && run.paused == null) {
    if (run.end < Date.now() - 6 * 3600000) { run = null; store(); } else timer = setInterval(tick, 250);
  }
  show(); uyanik();
}
