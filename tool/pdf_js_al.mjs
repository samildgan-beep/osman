// pdf.js dosyalarını docs/pdf/ altına kopyalar ve Arapça için tek bir düzeltme yapar:
// PDF'te birden çok harfi tek parça tutan harfler (لا gibi) ters çıkmasın.
// Kullanım: node tool/pdf_js_al.mjs <node_modules klasörü>   (pdfjs-dist 6.5.438)
import fs from 'node:fs';
const from = process.argv[2] + '/pdfjs-dist/';
const to = new URL('../docs/pdf/', import.meta.url);
fs.mkdirSync(to, { recursive: true });
fs.copyFileSync(from + 'legacy/build/pdf.min.mjs', new URL('pdf.min.mjs', to));
fs.copyFileSync(from + 'LICENSE', new URL('LICENSE', to));
const src = fs.readFileSync(from + 'legacy/build/pdf.worker.min.mjs', 'utf8');
const spot = /(\b\w+\|\|\w+\.str\.push\()(\w+)(\))/g;
if ([...src.matchAll(spot)].length !== 1) throw new Error('pdf.js değişmiş, düzeltilecek yer bulunamadı');
fs.writeFileSync(new URL('pdf.worker.min.mjs', to),
  src.replace(spot, (_, a, v, b) => `${a}/^[\\u0600-\\u08FF]{2,}$/.test(${v})?[...${v}].reverse().join(""):${v}${b}`));
