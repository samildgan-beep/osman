// 4.000 hafta tablosu. Doğum tarihi yalnızca localStorage'da durur.
'use strict';
{
  const c = document.getElementById('wc'), bd = document.getElementById('bd'), out = document.getElementById('wr');
  const N = 4000, WEEK = 7 * 86400000, g = c.getContext('2d'), n = (x) => x.toLocaleString('tr-TR');
  let lived = -1;
  const draw = () => {
    const w = c.clientWidth, cols = w > 620 ? 100 : 50, rows = N / cols, dpr = devicePixelRatio || 1, u = w / cols, H = rows * u;
    c.style.height = H + 'px'; c.width = w * dpr; c.height = H * dpr; g.setTransform(dpr, 0, 0, dpr, 0, 0);
    const css = getComputedStyle(document.body), empty = matchMedia('(prefers-color-scheme:dark)').matches ? '#382661' : '#ddd2ef', gap = u > 9 ? 2 : 1;
    for (let i = 0; i < N; i++) {
      const x = (i % cols) * u, y = Math.floor(i / cols) * u;
      g.fillStyle = i < lived ? '#6d28d9' : empty; g.fillRect(x, y, u - gap, u - gap);
    }
    if (lived >= 0 && lived < N) { const x = (lived % cols) * u, y = Math.floor(lived / cols) * u; g.fillStyle = css.color; g.fillRect(x - 3, y - 3, u + 4, u + 4); g.fillStyle = '#f4ee2a'; g.fillRect(x - 1, y - 1, u, u); }
  };
  const calc = () => {
    if (!bd.value) return;
    const t = new Date(bd.value + 'T12:00:00').getTime();
    if (!(t < Date.now())) { out.textContent = 'Doğum tarihi bugünden önce olmalı.'; return; }
    lived = Math.floor((Date.now() - t) / WEEK);
    out.textContent = lived < N ? `${n(lived + 1)}. haftandasın. Bu ölçekte önünde ${n(N - lived - 1)} hafta daha var. Bu haftayı neye ayırıyorsun?` : `${n(lived + 1)}. haftandasın. Tabloyu çoktan aştın; her yeni hafta bir armağan.`;
    try { localStorage.setItem('zr-dogum', bd.value); } catch { /* depolama kapalı */ }
    draw();
  };
  const now = new Date();
  bd.max = `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}-${String(now.getDate()).padStart(2, '0')}`;
  document.getElementById('wf').addEventListener('submit', (e) => { e.preventDefault(); calc(); });
  try { bd.value = localStorage.getItem('zr-dogum') || ''; } catch { /* depolama kapalı */ }
  const ro = new ResizeObserver(draw); ro.observe(c.parentElement);
  if (bd.value) calc(); else draw();
}
