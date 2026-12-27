import 'dart:math';
import 'dart:typed_data';

const double _quiet = 0.01;
const int _edgeMs = 40; // başta ve sonda kalan boşluk
const int _gapMs = 280; // cümle aralarında kalan en uzun boşluk

/// Seslendirmedeki uzun boşlukları kısaltır (docs/sessizlik.js ile aynı).
Float32List tighten(Float32List x, int rate) {
  final w = rate ~/ 100; // 10 ms
  final loud = [
    for (var i = 0; i * w < x.length; i++)
      if (Float32List.sublistView(x, i * w, min(x.length, (i + 1) * w)).any((v) => v.abs() > _quiet)) i,
  ];
  if (loud.isEmpty) return x;
  const edge = _edgeMs ~/ 10, half = _gapMs ~/ 20;
  final keep = <(int, int)>[];
  var from = max(0, loud.first - edge);
  for (var i = 1; i < loud.length; i++) {
    if (loud[i] - loud[i - 1] - 1 <= 2 * half) continue;
    keep.add((from, loud[i - 1] + 1 + half));
    from = loud[i] - half;
  }
  keep.add((from, loud.last + 1 + edge));
  return Float32List.fromList([
    for (final (a, b) in keep) ...Float32List.sublistView(x, a * w, min(x.length, b * w)),
  ]);
}
