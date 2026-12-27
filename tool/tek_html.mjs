// docs/ içindeki siteyi tek bir HTML dosyasında toplar.
// Kullanım: node tool/tek_html.mjs <node_modules klasörü> <çıktı.html> [--parcali]
// --parcali: ses modelini ve motoru HTML'nin yanına, 24 MB'lık dosyalar hâlinde
// koyar; böylece sayfa başka siteye bağlanmadan çalışır.
// node_modules içinde onnxruntime-web ve esbuild bulunmalı.
import fs from 'node:fs';
import path from 'node:path';
import zlib from 'node:zlib';
import { createRequire } from 'node:module';

const [modules, out] = process.argv.slice(2, 4).map((p) => path.resolve(p));
const split = process.argv[4] === '--parcali';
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
const engine = fs.readFileSync(docs + 'ort/ort-wasm-simd-threaded.wasm');
const source = read('ses-worker.js');
const files = Object.fromEntries([...source.matchAll(/'([\w.]+)': (\d+)/g)].map((m) => [m[1], +m[2]]));
const PART = 24 * 1024 * 1024;
const config = { base: source.match(/BASE = '(.*?)'/)[1], files: [] };
if (split) {
  config.base = '';
  const dir = path.join(path.dirname(out), 'ses');
  fs.mkdirSync(dir, { recursive: true });
  const write = (name, buf) => {
    const parts = [];
    for (let at = 0; at < buf.length; at += PART) {
      parts.push(`ses/${name.replace(/\W/g, '-')}-${parts.length + 1}.bin`);
      fs.writeFileSync(path.join(path.dirname(out), parts.at(-1)), buf.subarray(at, at + PART));
    }
    config.files.push({ name, size: buf.length, parts });
  };
  write('motor', engine);
  for (const name of Object.keys(files)) write(name, fs.readFileSync(docs + '../assets/voice/' + name));
} else {
  config.files = Object.entries(files).map(([name, size]) => ({ name, size, parts: [name] }));
}
const wasm = split ? '' : zlib.gzipSync(engine, { level: 9 }).toString('base64');
const boot = `const SES = ${JSON.stringify(config)};\n` + fs.readFileSync(new URL('./tek_html_ses.js', import.meta.url), 'utf8');
// Kod betik etiketi içinde metin olarak durduğundan kaçış yerine güvenli olduğu doğrulanır.
if (/<\/script|<!--/i.test(worker)) throw new Error('worker kodu HTML içine gömülemiyor');

const put = (html, from, to) => {
  if (!html.includes(from)) throw new Error('bulunamadı: ' + from);
  return html.replace(from, () => to);
};
let html = read('index.html');
html = put(html, '<title>Vaaz Okuyucu</title>\n', '<title>Vaaz Okuyucu</title>\n<meta name="claude:search" content="Türkçe ve Arapça karışık vaaz metinlerini erkek sesiyle okuyan sade bir sesli okuma sayfası. Metin yapıştırılır ya da Word dosyası seçilir; istenen sayfadan, 1 ile 2 kat arası hızda dinlenir ve yaklaşık süre görülür. Metin seslendirme, sesli kitap, text to speech.">\n');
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
