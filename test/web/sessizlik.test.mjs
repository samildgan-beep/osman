import test from 'node:test';
import assert from 'node:assert/strict';
import { tighten } from '../../docs/sessizlik.js';

test('uzun boşluk kısalır, ses ve kısa boşluk korunur', () => {
  const x = Float32Array.from([[300, 0], [200, 0.5], [900, 0], [100, 0.5], [100, 0], [100, 0.5], [400, 0]].flatMap(([n, v]) => Array(n).fill(v)));
  const y = tighten(x, 1000);
  assert.equal(y.filter((v) => v).length, 400);
  assert.equal(y.length, 40 + 200 + 280 + 100 + 100 + 100 + 40);
});
