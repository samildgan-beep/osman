// Unity açmadan bakmak için: oyunun ürettiği ağları ve HamalPattern desenlerini three.js ile çizer. Unity'nin ışığıyla birebir aynı değildir.
import * as T from 'three';
import { GTAOPass } from 'three/examples/jsm/postprocessing/GTAOPass.js';
import { EffectComposer } from 'three/examples/jsm/postprocessing/EffectComposer.js';
import { RenderPass } from 'three/examples/jsm/postprocessing/RenderPass.js';
import { OutputPass } from 'three/examples/jsm/postprocessing/OutputPass.js';
import { UnrealBloomPass } from 'three/examples/jsm/postprocessing/UnrealBloomPass.js';
const GLOSS = [.12,.55,.62,.72,.5,.75,.15,.12,.15,.1,.65,.38,.9,.7,.06,.25,.1,.3,.1,.92];
window.init = async (J, b64, hlsl, W, H, imgs) => {
  const IMG = {}; await Promise.all(Object.entries(imgs).map(([k, v]) => new Promise(r => { const i = new Image(); i.onload = r; i.src = v; IMG[k] = i; })));
  const raw = Uint8Array.from(atob(b64), c => c.charCodeAt(0)).buffer;
  const glsl = hlsl.replace(/float([234])/g, 'vec$1').replace(/\blerp\b/g, 'mix').replace(/\bfrac\b/g, 'fract').replace(/saturate/g, 'sat01').replace(/fmod/g, 'mod');
  const mat = (m, local) => {
    if (m == 12) return new T.MeshPhysicalMaterial({ vertexColors: true, transparent: true, opacity: .25, roughness: .03, depthWrite: false });
    const r = new T.MeshStandardMaterial({ vertexColors: true, metalness: m == 10 ? .8 : 0 });
    r.onBeforeCompile = s => {
      s.vertexShader = s.vertexShader.replace('#include <common>', '#include <common>\nvarying vec3 hp; varying vec3 hq;').replace('#include <begin_vertex>', `#include <begin_vertex>\nhp = ${local ? 'position' : '(modelMatrix*vec4(position,1.)).xyz'}; hq = normal; hp.z = -hp.z; `);
      s.fragmentShader = s.fragmentShader.replace('#include <common>', '#include <common>\n#define sat01(x) clamp(x,0.,1.)\nvarying vec3 hp; varying vec3 hq;\n' + glsl)
        .replace('#include <color_fragment>', `vec3 a=abs(hq); vec2 huv = a.y>a.x&&a.y>a.z ? hp.xz : a.x>a.z ? hp.zy : hp.xy; vec3 hc; float hg; float hh; HamalPattern(${m}.0, huv, hc, hg, hh); diffuseColor.rgb = hc * pow(vColor.rgb, vec3(2.2));`)
        .replace('#include <roughnessmap_fragment>', `float roughnessFactor = 1. - sat01(${GLOSS[m].toFixed(2)} * hg);`)
        .replace('#include <normal_fragment_maps>', `vec3 dx=dFdx(-vViewPosition), dy=dFdy(-vViewPosition); vec3 r1=cross(dy,normal), r2=cross(normal,dx); float dt=dot(dx,r1); vec3 gr=sign(dt)*(dFdx(hh)*r1+dFdy(hh)*r2); normal=normalize(abs(dt)*normal-gr+normal*1e-9);`)
        .replace('#include <emissivemap_fragment>', m == 17 ? 'totalEmissiveRadiance += diffuseColor.rgb*2.2;' : '');
    }; r.customProgramCacheKey = () => m + '|' + local; return r;
  };
  const cache = {}, M = (m, l) => cache[m + '|' + l] ??= mat(m, l), lib = {};
  for (const e of J.meshes) {   // Unity sol elli: z ters çevrilir, üçgen yönü değişir
    const f = new Float32Array(raw, e.o, e.v * 9), P = f.slice(0, e.v * 3), N = f.slice(e.v * 3, e.v * 6), C = f.slice(e.v * 6), I = new Uint32Array(raw, e.o + e.v * 36, e.t).slice();
    for (let i = 2; i < P.length; i += 3) { P[i] *= -1; N[i] *= -1; } for (let i = 0; i < I.length; i += 3) { const t = I[i]; I[i] = I[i + 1]; I[i + 1] = t; }
    const g = new T.BufferGeometry(); g.setAttribute('position', new T.BufferAttribute(P, 3)); g.setAttribute('normal', new T.BufferAttribute(N, 3)); g.setAttribute('color', new T.BufferAttribute(C, 3)); g.setIndex(new T.BufferAttribute(I, 1)); (lib[e.n] ??= []).push([g, e.m]);
  }
  const make = n => { const o = new T.Group(); for (const [g, m] of lib[n]) { const x = new T.Mesh(g, M(m, n != 'level')); x.castShadow = m != 12 && m != 17; x.receiveShadow = true; o.add(x); } return o; };
  // İnsanlar: ağ poz verilmiş gelir; uv ve dokular Resources/Humans'tan
  const TX = {}, tx = (n, srgb = true) => TX[n] ??= (() => { const t = new T.Texture(IMG[n]); t.colorSpace = srgb ? T.SRGBColorSpace : T.NoColorSpace; t.wrapS = t.wrapT = T.RepeatWrapping; t.anisotropy = 8; t.needsUpdate = true; return t; })();
  const hmat = (p, w) => { const S = { skin: ['skin_' + w + '.jpg', .52], limb: ['skin_' + w + '.jpg', .55], eyes: ['eyes.jpg', .08], brow: ['brow_' + w + '.png', .8, 1], lash: ['lash.png', .8, 1], hair: ['hair_' + w + '.png', .6, 1], suit: ['suit_' + w + '.jpg', .85], shoes: ['shoes' + (w == 'usta' ? '02' : '01') + '.jpg', .5], glove: ['glove.jpg', .75], cap: ['cap.jpg', .85], fur: ['fur.png', .7, 1] }[p]; const m = new T.MeshPhysicalMaterial({ map: tx(S[0]), roughness: S[1], alphaTest: S[2] ? .4 : 0, side: S[2] || p == 'suit' ? T.DoubleSide : T.FrontSide }); if (p == 'suit') { m.normalMap = tx('suit_normal.jpg', false); m.sheen = .3; } return m; };
  const human = label => { const o = new T.Group(); for (const e of J.humans.filter(h => h.n == label)) { const f = new Float32Array(raw, e.o, e.v * 8), P = f.slice(0, e.v * 3), N = f.slice(e.v * 3, e.v * 6), I = new Uint32Array(raw, e.o + e.v * 32, e.t).slice(); for (let i = 2; i < P.length; i += 3) { P[i] *= -1; N[i] *= -1; } for (let i = 0; i < I.length; i += 3) { const t = I[i]; I[i] = I[i + 1]; I[i + 1] = t; } const g = new T.BufferGeometry(); g.setAttribute('position', new T.BufferAttribute(P, 3)); g.setAttribute('normal', new T.BufferAttribute(N, 3)); g.setAttribute('uv', new T.BufferAttribute(f.slice(e.v * 6), 2)); g.setIndex(new T.BufferAttribute(I, 1)); const x = new T.Mesh(g, hmat(e.p, e.w)); x.castShadow = x.receiveShadow = true; o.add(x); }
    const it = label.replace('tasi-', ''); if (it != label) { const g = make('item:' + it); g.position.set(0, J.carry[it][0], -J.carry[it][1]); o.add(g); } return o; };
  const R = new T.WebGLRenderer({ preserveDrawingBuffer: true }); R.setSize(W, H); R.shadowMap.enabled = true; R.shadowMap.type = T.PCFSoftShadowMap; R.toneMapping = T.ACESFilmicToneMapping; R.toneMappingExposure = 1.05; document.body.appendChild(R.domElement);
  const env = (() => { const s = new T.Scene(), g = new T.SphereGeometry(50, 32, 16), c = []; const p = g.attributes.position; for (let i = 0; i < p.count; i++) { const y = p.getY(i) / 50; c.push(...(y > 0 ? [.55 - .3 * y, .72 - .3 * y, .95 - .2 * y] : [.32, .3, .27])); } g.setAttribute('color', new T.Float32BufferAttribute(c, 3)); s.add(new T.Mesh(g, new T.MeshBasicMaterial({ vertexColors: true, side: T.BackSide }))); return new T.PMREMGenerator(R).fromScene(s).texture; })();
  window.J = J; window.shot = (cam, at, o = {}) => {
    const s = new T.Scene(); s.background = new T.Color(o.bg ?? 0xa9c8e2); s.environment = env; s.environmentIntensity = o.inside ? .4 : .75; const sun = new T.DirectionalLight(0xffe9c8, o.inside ? 2.2 : 3.4), c0 = new T.Vector3(at[0], at[1], -at[2]); sun.position.copy(c0).add(new T.Vector3(-13, 20, 17)); sun.target.position.copy(c0); s.add(sun.target); sun.castShadow = true; sun.shadow.mapSize.set(4096, 4096); sun.shadow.normalBias = .02; const e = o.ext ?? 18; Object.assign(sun.shadow.camera, { left: -e, right: e, top: e, bottom: -e, far: 80 }); s.add(sun);
    if (o.items) { const f = new T.Mesh(new T.PlaneGeometry(60, 60), new T.MeshStandardMaterial({ color: 0xa9a49b, roughness: .8 })); f.rotation.x = -Math.PI / 2; f.receiveShadow = true; s.add(f); o.items.forEach((n, i) => { const hu = J.humans.some(h => h.n == n), g = hu ? human(n) : make('item:' + n); const b = new T.Box3().setFromObject(g); if (!hu) g.position.y = -b.min.y; g.position.x = o.gap * (i - (o.items.length - 1) / 2); g.rotation.y = Math.PI + (o.turn ?? .5); s.add(g); }); }
    else { s.add(make('level')); for (const q of J.spots) { const g = make('item:' + q[0]); g.position.set(q[1], q[2], -q[3]); g.rotation.y = -q[4] * Math.PI / 180; s.add(g); } for (const h of o.humans ?? []) { const g = human(h[4] ?? 'usta'); g.position.set(h[0], h[1], -h[2]); g.rotation.y = -h[3] * Math.PI / 180; s.add(g); }
      if (o.inside) J.lamps.filter(l => Math.hypot(l[0] - cam[0], l[1] - cam[1], l[2] - cam[2]) < 6).forEach(l => { const p = new T.PointLight(0xffd6a0, 9, 9, 1.8); p.position.set(l[0], l[1] - .2, -l[2]); s.add(p); }); }
    const c = new T.PerspectiveCamera(o.fov ?? 55, W / H, .06, 160); c.position.set(cam[0], cam[1], -cam[2]); c.lookAt(at[0], at[1], -at[2]);
    const k = new EffectComposer(R); k.addPass(new RenderPass(s, c)); const ao = new GTAOPass(s, c, W, H); ao.updateGtaoMaterial({ radius: .35, distanceExponent: 1.5, thickness: 1 }); k.addPass(ao); k.addPass(new UnrealBloomPass(new T.Vector2(W, H), .18, .5, 1)); k.addPass(new OutputPass()); k.render();
  };
};
