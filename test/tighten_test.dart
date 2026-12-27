import 'dart:typed_data';

import 'package:flutter_test/flutter_test.dart';
import 'package:vaaz_okuyucu/speech/tighten.dart';

void main() {
  test('uzun boşluk kısalır, ses ve kısa boşluk korunur', () {
    const rate = 1000; // 10 örnek = 10 ms
    Float32List tone(int ms) => Float32List(ms)..fillRange(0, ms, 0.5);
    final x = Float32List.fromList([
      ...Float32List(300), ...tone(200), ...Float32List(900), ...tone(100), ...Float32List(100), ...tone(100), ...Float32List(400), //
    ]);
    final y = tighten(x, rate);
    expect(y.where((v) => v != 0).length, 400);
    expect(y.length, 40 + 200 + 280 + 100 + 100 + 100 + 40);
    expect(tighten(Float32List(500), rate).length, 500);
  });
}
