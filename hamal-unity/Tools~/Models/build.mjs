// Hazır eşya modellerini (Poly Haven, CC0; npm paketi fitout-assets) oyunun biçimine çevirir.
// Kullanım: npm i @gltf-transform/core @gltf-transform/extensions meshoptimizer sharp && node build.mjs <paket>/models <çıktı>
// Çıktı: <ad>.bytes (MDL1) + <ad>_<parça>_{c,n,m}.jpg|png. Unity sol elli olduğundan x ekseni çevrilir.
import { NodeIO } from '@gltf-transform/core'; import { ALL_EXTENSIONS } from '@gltf-transform/extensions'; import { MeshoptDecoder } from 'meshoptimizer'; import sharp from 'sharp'; import fs from 'fs';
const [dir, out] = process.argv.slice(2), io = new NodeIO().registerExtensions(ALL_EXTENSIONS).registerDependencies({ 'meshopt.decoder': MeshoptDecoder }); await MeshoptDecoder.ready; fs.mkdirSync(out, { recursive: true });
// oyundaki ad: [kaynak, y ekseninde 90° dönüş sayısı, gerekirse atlanacak malzeme]
const LIST = { chair: ['chair.dining', 2], armchair: ['chair.arm-classic', 2], lounge: ['chair.lounge-midcentury', 2], sofa: ['sofa.two-seat', 2], nightstand: ['table.side-low', 0], plant: ['plant.floor-tall', 0], shelf: ['shelf.display-oak', 0], coffee: ['table.coffee-rect', 1], console: ['cabinet.wood-modern', 0], pouf: ['ottoman.round', 0], vase: ['decor.vase-ceramic', 0], stool: ['stool.bar-metal', 2], roundtable: ['table.cafe-round', 0], d_art1: ['art.frame-landscape', 0, /glass/], d_art2: ['art.frame-portrait', 0, /glass/], d_art3: ['art.frame-small', 0, /glass/], d_plant2: ['plant.floor-02', 0], d_pot: ['plant.table', 0], d_brass: ['decor.vase-brass', 0], d_bench: ['bench.painted', 0], d_cafe: ['outdoor.table-set', 0], d_planter: ['planter.box-long', 0] };
const mul = (m, v, w) => [0, 1, 2].map(i => m[i] * v[0] + m[4 + i] * v[1] + m[8 + i] * v[2] + m[12 + i] * w); let total = 0;
await Promise.all(Object.entries(LIST).map(async ([name, [src, turns, skip]]) => {
  const b64 = fs.readFileSync(`${dir}/${src}.js`, 'utf8').match(/[A-Za-z0-9+/=]{200,}/)[0], root = (await io.readBinary(new Uint8Array(Buffer.from(b64, 'base64')))).getRoot(), by = new Map(), lo = [1e9, 1e9, 1e9], hi = [-1e9, -1e9, -1e9];
  for (const node of root.listNodes()) for (const p of node.getMesh()?.listPrimitives() ?? []) {
    const mat = p.getMaterial(); if (skip?.test(mat.getName())) continue; const m = node.getWorldMatrix(), g = by.get(mat) ?? { p: [], n: [], u: [], t: [] }, base = g.p.length / 3; by.set(mat, g); const P = p.getAttribute('POSITION'), N = p.getAttribute('NORMAL'), U = p.getAttribute('TEXCOORD_0'), I = p.getIndices(), e = [];
    const tf = U && mat.getBaseColorTextureInfo()?.getExtension('KHR_texture_transform'), of = tf?.getOffset() ?? [0, 0], sc = tf?.getScale() ?? [1, 1];
    for (let i = 0; i < P.getCount(); i++) { let a = mul(m, P.getElement(i, e), 1), b = mul(m, N.getElement(i, e), 0); const l = Math.hypot(...b) || 1; b = b.map(x => x / l); for (let k = 0; k < turns; k++) { a = [a[2], a[1], -a[0]]; b = [b[2], b[1], -b[0]]; } a[0] = -a[0]; b[0] = -b[0]; a.forEach((x, k) => { lo[k] = Math.min(lo[k], x); hi[k] = Math.max(hi[k], x); }); const uv = U ? U.getElement(i, e) : [0, 0]; g.p.push(...a); g.n.push(...b); g.u.push(uv[0] * sc[0] + of[0], 1 - (uv[1] * sc[1] + of[1])); }
    for (let i = 0; i < I.getCount(); i += 3) g.t.push(base + I.getScalar(i), base + I.getScalar(i + 2), base + I.getScalar(i + 1));
  }
  const c = lo.map((x, i) => (x + hi[i]) / 2), parts = [Buffer.from('MDL1')], i32 = x => { const b = Buffer.alloc(4); b.writeInt32LE(x); return b; }, f32 = a => Buffer.from(new Float32Array(a).buffer); parts.push(f32(hi.map((x, i) => x - lo[i])), i32(by.size)); let k = 0, tris = 0;
  for (const [mat, g] of by) {
    const cut = mat.getAlphaMode() !== 'OPAQUE', nm = mat.getNormalTexture(), mr = mat.getMetallicRoughnessTexture(), col = mat.getBaseColorTexture(), f = mat.getBaseColorFactor(); for (let i = 0; i < g.p.length; i++) g.p[i] -= c[i % 3];
    const file = `${out}/${name}_${k}_`, im = col ? sharp(Buffer.from(col.getImage())) : sharp({ create: { width: 8, height: 8, channels: 3, background: { r: f[0] ** .4545 * 255, g: f[1] ** .4545 * 255, b: f[2] ** .4545 * 255 } } }); if (cut) await im.png({ palette: true, quality: 90 }).toFile(file + 'c.png'); else await im.removeAlpha().jpeg({ quality: 87 }).toFile(file + 'c.jpg');
    if (nm) await sharp(Buffer.from(nm.getImage())).removeAlpha().resize(512, 512).jpeg({ quality: 88, chromaSubsampling: '4:4:4' }).toFile(file + 'n.jpg'); const rough = mat.getRoughnessFactor(), metal = mat.getMetallicFactor();
    if (mr) await sharp(Buffer.from(mr.getImage())).removeAlpha().resize(512, 512).linear([1, rough, metal], [0, 0, 0]).jpeg({ quality: 85, chromaSubsampling: '4:4:4' }).toFile(file + 'm.jpg');
    parts.push(i32(g.p.length / 3), i32(g.t.length), i32((cut ? 1 : 0) | (nm ? 2 : 0) | (mr ? 4 : 0)), f32(g.p), f32(g.n), f32(g.u), Buffer.from(new Int32Array(g.t).buffer)); k++; tris += g.t.length / 3;
  }
  fs.writeFileSync(`${out}/${name}.bytes`, Buffer.concat(parts)); total += tris; console.log(name, hi.map((x, i) => (x - lo[i]).toFixed(3)).join(' × '), tris + ' üçgen', k + ' parça');
}));
console.log('toplam', total);
