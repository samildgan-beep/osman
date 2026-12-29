// Kanal logosundaki göz: iris bir kez çizilir, ibreler gerçek saati gösterir.
'use strict';
{
  const c = document.getElementById('iris');
  if (c) {
    const S = 900, R = 430, C = S / 2;
    let seed = 7;
    const rnd = () => ((seed = (seed * 16807) % 2147483647) / 2147483647);
    const base = document.createElement('canvas'); base.width = base.height = S;
    const g = base.getContext('2d');
    g.translate(C, C);
    const fill = g.createRadialGradient(0, 0, 150, 0, 0, R);
    [[0, '#a21caf'], [0.28, '#7e22ce'], [0.62, '#4c1d95'], [0.88, '#2e1a8f'], [1, '#170737']].forEach(([o, k]) => fill.addColorStop(o, k));
    g.fillStyle = fill; g.beginPath(); g.arc(0, 0, R, 0, 7); g.fill();
    g.save(); g.clip(); g.lineCap = 'round';
    // lifler: göz bebeğinden dışa doğru dallanan ince yollar
    const fibre = (a, r0, r1, w, color) => {
      g.beginPath(); let t = a; g.moveTo(Math.cos(t) * r0, Math.sin(t) * r0);
      for (let r = r0; r < r1; r += 24) { const m = t + (rnd() - 0.5) * 0.05; t += (rnd() - 0.5) * 0.055; g.quadraticCurveTo(Math.cos(m) * (r + 12), Math.sin(m) * (r + 12), Math.cos(t) * (r + 24), Math.sin(t) * (r + 24)); }
      g.lineWidth = w; g.strokeStyle = color; g.stroke();
    };
    for (let i = 0; i < 520; i++) fibre(rnd() * 6.2832, 175 + rnd() * 90, 300 + rnd() * 130, 0.8 + rnd() * 2.6, ['#1e0b4a', '#6d28d9', '#8b5cf6', '#3b23a8'][i % 4]);
    for (let i = 0; i < 230; i++) fibre(rnd() * 6.2832, 168, 215 + rnd() * 130, 0.7 + rnd() * 2, ['#e879f9', '#c026d3', '#f0abfc', '#a855f7'][i % 4]);
    for (let i = 0; i < 90; i++) { const a = rnd() * 6.2832, r = 225 + rnd() * 130; g.save(); g.rotate(a); g.fillStyle = '#14063399'; g.beginPath(); g.ellipse(r, 0, 9 + rnd() * 16, 2.500 + rnd() * 4, 0, 0, 7); g.fill(); g.restore(); }
    g.restore();
    // saat çizgileri dış halkada
    for (let i = 0; i < 60; i++) { g.save(); g.rotate((i / 60) * 6.28318); g.fillStyle = i % 5 ? '#b79cf0' : '#f4ee2a'; const l = i % 5 ? 10 : 26; g.fillRect(R - 14 - l, i % 5 ? -1 : -3, l, i % 5 ? 2 : 6); g.restore(); }
    g.fillStyle = '#09020f'; g.beginPath(); g.arc(0, 0, 178, 0, 7); g.fill();
    g.fillStyle = '#ffffffd0'; g.beginPath(); g.ellipse(-205, -205, 62, 34, -0.8, 0, 7); g.fill();
    g.fillStyle = '#ffffff70'; g.beginPath(); g.ellipse(-262, -128, 20, 12, -0.9, 0, 7); g.fill();

    const x = c.getContext('2d');
    const hand = (turn, len, w) => { x.save(); x.rotate(turn * 6.28318); x.beginPath(); x.moveTo(-w, 14); x.lineTo(-w * 0.8, -18); x.lineTo(0, -len); x.lineTo(w * 0.8, -18); x.lineTo(w, 14); x.closePath(); x.fill(); x.restore(); };
    const still = matchMedia('(prefers-reduced-motion:reduce)').matches;
    const draw = () => {
      const d = new Date(), s = still ? 0 : d.getSeconds(), m = d.getMinutes() + s / 60, h = (d.getHours() % 12) + m / 60;
      x.setTransform(1, 0, 0, 1, 0, 0); x.clearRect(0, 0, S, S); x.drawImage(base, 0, 0); x.translate(C, C);
      x.fillStyle = '#f4ee2a'; hand(h / 12, 205, 11); hand(m / 60, 330, 9);
      if (!still) { x.fillStyle = '#fff'; hand(s / 60, 372, 2.200); }
      x.fillStyle = '#f4ee2a'; x.beginPath(); x.arc(0, 0, 21, 0, 7); x.fill(); x.fillStyle = '#09020f'; x.beginPath(); x.arc(0, 0, 10, 0, 7); x.fill();
      setTimeout(draw, 1000 - (Date.now() % 1000));
    };
    draw();
  }
}
