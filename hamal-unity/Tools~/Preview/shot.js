// node shot.js [görüntü adı...]  → out/*.png
const { chromium } = require('playwright'), fs = require('fs');
(async () => {
  const W = 1280, H = 720, J = JSON.parse(fs.readFileSync('out/meshes.json')), b = await chromium.launch({ args: ['--use-gl=swiftshader', '--enable-unsafe-swiftshader'] }), p = await b.newPage({ viewport: { width: W, height: H } });
  p.on('pageerror', e => console.log(e.message)); p.on('console', m => { if (/error/i.test(m.text())) console.log(m.text().slice(0, 900)); }); await p.setContent('<body style=margin:0>'); await p.addScriptTag({ path: 'out/b.js' });
  await p.evaluate(a => init(...a), [J, fs.readFileSync('out/meshes.bin').toString('base64'), fs.readFileSync('../../Assets/Hamal/Resources/HamalPattern.cginc', 'utf8'), W, H]);
  const Y = J.Y, V = {
    street: [[-6.5, 2.6, -14.5], [3.2, 2.4, -1], { ext: 24, humans: [[3.6, 0, -3.2, 200]] }], entry: [[4.6, 1.7, -4.6], [1.2, 1.6, 0], { fov: 62, humans: [[2.9, 0, -2, 160]] }],
    stair: [[.6, 1.65, .5], [1.4, 1.35, 6], { inside: 1, fov: 68 }], living: [[J.MidX + .5, Y + 1.65, J.CorrZ - 1.3], [J.Ax1 - 1.1, Y + .75, .1], { inside: 1, fov: 68 }], bedroom: [[J.MidX - .5, Y + 1.65, J.CorrZ - 1.3], [J.Ax0 + .8, Y + .95, .1], { inside: 1, fov: 68 }], kitchen: [[J.Ax0 + .7, Y + 1.65, J.BackZ + .4], [J.MidX - .4, Y + 1, J.D - 1.6], { inside: 1, fov: 68 }],
    itemsA: [[0, 1.75, -5.2], [0, .75, 0], { items: ['fridge', 'washer', 'sofa', 'wardrobe', 'armchair'], gap: 1.75, ext: 6 }], itemsB: [[0, 1.6, -4.8], [0, .7, 0], { items: ['piano', 'aquarium', 'shelf', 'table', 'mirror', 'plant'], gap: 1.45, ext: 6 }], itemsC: [[0, 1.4, -4.6], [0, .6, 0], { items: ['tv', 'desk', 'chair', 'nightstand', 'microwave', 'box', 'mattress'], gap: 1.25, ext: 6 }],
    human: [[0, 1.35, -2.6], [0, .95, 0], { items: ['human'], gap: 1, ext: 3, fov: 45, turn: .5 }], face: [[0, 1.68, -.85], [0, 1.6, 0], { items: ['human'], gap: 1, ext: 2, fov: 35, turn: .35 }] };
  const only = process.argv.slice(2); await Promise.resolve(); for (const k in V) if (!only.length || only.includes(k)) { await p.evaluate(v => shot(...v), V[k]); await p.screenshot({ path: 'out/' + k + '.png' }); } await b.close();
})();
