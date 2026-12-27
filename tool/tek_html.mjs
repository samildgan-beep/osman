// docs/ içindeki siteyi tek bir HTML dosyasında toplar.
// Kullanım: node tool/tek_html.mjs <node_modules klasörü> <çıktı.html>
// node_modules içinde onnxruntime-web ve esbuild bulunmalı.
import fs from 'node:fs';
import path from 'node:path';
import zlib from 'node:zlib';
import { createRequire } from 'node:module';

const [modules, out] = process.argv.slice(2).map((p) => path.resolve(p));
const esbuild = createRequire(modules + '/x.js')('esbuild');
const docs = new URL('../docs/', import.meta.url).pathname;
const read = (f) => fs.readFileSync(docs + f, 'utf8');
const safe = (js) => js.replace(/<\/script/gi, '<\\/script').replace(/<!--/g, '<\\!--');
const icon = 'data:image/png;base64,' + fs.readFileSync(docs + 'icon-192.png').toString('base64');

const worker = esbuild.buildSync({
  stdin: { contents: read('ses-worker.js').replace('./ort/ort.wasm.min.mjs', modules + '/onnxruntime-web/dist/ort.wasm.bundle.min.mjs'), resolveDir: docs },
  bundle: true, format: 'iife', minify: true, write: false, target: 'es2022', platform: 'browser',
  external: ['node:*', 'module', 'worker_threads'],
  define: { 'import.meta.url': 'self.location.href' },
  banner: { js: 'self.TEK_DOSYA=true;' },
}).outputFiles[0].text;
const wasm = zlib.gzipSync(fs.readFileSync(docs + 'ort/ort-wasm-simd-threaded.wasm'), { level: 9 }).toString('base64');

const boot = `window.tekDosyaWorker = () => {
  const w = new Worker(URL.createObjectURL(new Blob([document.getElementById('w-kod').textContent], { type: 'text/javascript' })));
  const s = atob(document.getElementById('w-motor').textContent);
  const b = new Uint8Array(s.length);
  for (let i = 0; i < b.length; i++) b[i] = s.charCodeAt(i);
  w.postMessage({ motor: b.buffer }, [b.buffer]);
  return w;
};`;
// Kod betik etiketi içinde metin olarak durduğundan kaçış yerine güvenli olduğu doğrulanır.
if (/<\/script|<!--/i.test(worker)) throw new Error('worker kodu HTML içine gömülemiyor');

const put = (html, from, to) => {
  if (!html.includes(from)) throw new Error('bulunamadı: ' + from);
  return html.replace(from, () => to);
};
let html = read('index.html');
html = put(html, '<link rel="manifest" href="manifest.webmanifest">\n', '');
html = put(html, 'href="icon-192.png"', `href="${icon}"`);
html = put(html, '<link rel="apple-touch-icon" href="icon-180.png">\n', '');
html = put(html, '<link rel="stylesheet" href="stil.css">', `<style>${read('stil.css')}</style>`);
html = put(html, '<script src="metin.js"></script>', `<script type="text/plain" id="w-kod">${worker}</script>
<script type="text/plain" id="w-motor">${wasm}</script>
<script>${boot}</script>
<script>${safe(read('metin.js'))}</script>`);
html = put(html, '<script type="module" src="uygulama.js"></script>', `<script type="module">${safe(read('uygulama.js'))}</script>`);
fs.writeFileSync(out, html);
console.log(out, (html.length / 1e6).toFixed(1) + ' MB');
