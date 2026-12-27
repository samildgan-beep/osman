import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import * as pdfjs from '../../docs/pdf/pdf.min.mjs';
import { readPdf } from '../../docs/pdf-oku.js';

pdfjs.GlobalWorkerOptions.workerSrc = new URL('../../docs/pdf/pdf.worker.min.mjs', import.meta.url).href;
const read = (f) => readPdf(pdfjs, new Uint8Array(fs.readFileSync(new URL(f, import.meta.url))));
const plain = (s) => s.replace(/[\u064B-\u0652\u0670]/g, '');

for (const file of ['chrome.pdf', 'libreoffice.pdf']) {
  test(`${file}: paragraflar, Türkçe ve Arapça`, async () => {
    const p = (await read(file)).flat();
    assert.equal(p.length, 7);
    assert.match(p[1], /^Aziz müminler!.*müminin en büyük azığıdır.*sebat etmektir\.$/);
    assert.equal(plain(p[2]), 'يا أيها الذين آمنوا استعينوا بالصبر والصلاة إن الله مع الصابرين');
    assert.equal(plain(p[4]).slice(0, 72), 'Peygamberimiz (s.a.s.) şöyle buyurmuştur: إنما الأعمال بالنيات yani “Ame');
    assert.ok(!p.some((x) => /^\d+$/.test(x)), 'sayfa numarası okunmamalı');
  });
}
test('sayfalar korunur', async () => assert.equal((await read('chrome.pdf')).length, 2));
test('harekesiz lamelif ters dönmez', async () =>
  assert.match((await read('lamelif.pdf')).flat().join(' '), /^والصلاة والسلام على رسول الله قال مال ملا الأعمال/));
