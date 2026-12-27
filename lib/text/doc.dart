import 'dart:typed_data';

import 'sermon_text.dart';

const _broken = FormatException('Bu Word dosyası açılamadı. Dosya bozuk olabilir.');

/// Eski Word (.doc, Word 97-2003) dosyasının ana metnini okur.
///
/// Bu biçim sayfa sonlarını kaydetmez; yalnızca elle konmuş sayfa sonları
/// bilinir, uzun bölümler yaklaşık A4 boyunda sayfalara ayrılır.
List<List<String>> readDoc(Uint8List bytes) {
  final String text;
  try {
    text = _mainText(_CompoundFile(bytes));
  } on FormatException {
    rethrow;
  } catch (_) {
    throw _broken; // bozuk dosyada sınır dışı okuma
  }
  return text.split('\f').expand((p) => paginateParagraphs(splitParagraphs(p))).toList();
}

String _mainText(_CompoundFile file) {
  final doc = file.stream('WordDocument');
  final d = ByteData.sublistView(doc);
  if (d.getUint16(0, Endian.little) != 0xA5EC || d.getUint16(2, Endian.little) < 0xC1) {
    throw const FormatException('Bu dosya çok eski bir Word sürümünden. Word\'de açıp .docx olarak kaydedin.');
  }
  final flags = d.getUint16(0x0A, Endian.little);
  if (flags & 0x0100 != 0) throw const FormatException('Bu Word dosyası şifreli, açılamadı.');
  final length = d.getInt32(0x4C, Endian.little); // dipnotlar hariç ana metin
  final table = file.stream(flags & 0x0200 != 0 ? '1Table' : '0Table');
  final t = ByteData.sublistView(table);

  // Metin, dosyada parçalar hâlinde durur; parça tablosu sırasını verir.
  var at = d.getUint32(0x1A2, Endian.little);
  final end = at + d.getUint32(0x1A6, Endian.little);
  while (at < end && table[at] == 1) {
    at += 3 + t.getUint16(at + 1, Endian.little);
  }
  if (at >= end || table[at] != 2) throw _broken;
  final n = (t.getUint32(at + 1, Endian.little) - 4) ~/ 12;
  at += 5;
  final chars = <int>[];
  for (var i = 0; i < n && chars.length < length; i++) {
    final count = t.getUint32(at + 4 * (i + 1), Endian.little) - t.getUint32(at + 4 * i, Endian.little);
    final fc = t.getUint32(at + 4 * (n + 1) + 8 * i + 2, Endian.little);
    if (fc & 0x40000000 != 0) {
      final from = (fc & 0x3FFFFFFF) ~/ 2;
      chars.addAll(Uint8List.sublistView(doc, from, from + count).map(_cp1252));
    } else {
      for (var k = 0; k < count; k++) {
        chars.add(d.getUint16(fc + 2 * k, Endian.little));
      }
    }
  }
  return _clean(chars.take(length));
}

/// Denetim karakterlerini çevirir, alan kodlarını (ör. bağlantı adresi) atar.
String _clean(Iterable<int> chars) {
  final out = StringBuffer();
  final codeDepth = <bool>[]; // her açık alan için: kod kısmında mıyız
  for (final c in chars) {
    switch (c) {
      case 0x13:
        codeDepth.add(true);
      case 0x14:
        if (codeDepth.isNotEmpty) codeDepth.last = false;
      case 0x15:
        if (codeDepth.isNotEmpty) codeDepth.removeLast();
      case _ when codeDepth.contains(true):
        break;
      case 0x07 || 0x0B || 0x0D || 0x0A:
        out.write('\n');
      case 0x0C:
        out.write('\f');
      case 0x09 || 0xA0:
        out.write(' ');
      case 0x1E:
        out.write('-');
      case < 0x20:
        break;
      default:
        out.writeCharCode(c);
    }
  }
  return out.toString();
}

const _high = [
  0x20AC, 0x81, 0x201A, 0x0192, 0x201E, 0x2026, 0x2020, 0x2021, 0x02C6, 0x2030, 0x0160, 0x2039, 0x0152, 0x8D, 0x017D, 0x8F, //
  0x90, 0x2018, 0x2019, 0x201C, 0x201D, 0x2022, 0x2013, 0x2014, 0x02DC, 0x2122, 0x0161, 0x203A, 0x0153, 0x9D, 0x017E, 0x0178,
];
int _cp1252(int b) => b >= 0x80 && b < 0xA0 ? _high[b - 0x80] : b;

/// .doc dosyasının dış kabı (OLE bileşik dosya).
class _CompoundFile {
  _CompoundFile(this.bytes) : _d = ByteData.sublistView(bytes) {
    _size = 1 << _d.getUint16(30, Endian.little);
    final fatSectors = [
      for (var i = 0; i < 109; i++) _u32(76 + 4 * i),
    ];
    var next = _u32(68);
    for (var left = _u32(72); left > 0 && next < _endMark; left--) {
      final p = _offset(next);
      for (var i = 0; i < _size ~/ 4 - 1; i++) {
        fatSectors.add(_u32(p + 4 * i));
      }
      next = _u32(p + _size - 4);
    }
    for (final s in fatSectors.where((s) => s < _endMark)) {
      for (var i = 0; i < _size ~/ 4; i++) {
        _fat.add(_u32(_offset(s) + 4 * i));
      }
    }
    final dir = _chain(_u32(48));
    final dd = ByteData.sublistView(dir);
    for (var e = 0; e + 128 <= dir.length; e += 128) {
      final len = dd.getUint16(e + 64, Endian.little);
      if (len < 2 || len > 64) continue;
      final name = String.fromCharCodes([for (var i = 0; i < len ~/ 2 - 1; i++) dd.getUint16(e + 2 * i, Endian.little)]);
      _entries[name] = (dd.getUint32(e + 116, Endian.little), dd.getUint32(e + 120, Endian.little));
    }
  }

  static const _endMark = 0xFFFFFFF0;
  final Uint8List bytes;
  final ByteData _d;
  late final int _size;
  final List<int> _fat = [];
  final Map<String, (int, int)> _entries = {};

  int _u32(int at) => _d.getUint32(at, Endian.little);
  int _offset(int sector) => (sector + 1) * _size;

  Uint8List _chain(int sector) {
    final out = BytesBuilder(copy: false);
    for (var n = 0; sector < _endMark; n++) {
      if (n > _fat.length) throw _broken; // döngü
      final p = _offset(sector);
      out.add(Uint8List.sublistView(bytes, p, p + _size > bytes.length ? bytes.length : p + _size));
      sector = _fat[sector];
    }
    return out.takeBytes();
  }

  Uint8List stream(String name) {
    final (start, size) = _entries[name] ?? (throw _broken);
    if (size >= _u32(56)) return Uint8List.sublistView(_chain(start), 0, size);
    // Küçük akışlar kök kaydın içindeki mini sektörlerde durur.
    final mini = _chain(_entries['Root Entry']!.$1);
    final fat = ByteData.sublistView(_chain(_u32(60)));
    final step = 1 << _d.getUint16(32, Endian.little);
    final out = BytesBuilder(copy: false);
    for (var s = start; s < _endMark && out.length < size; s = fat.getUint32(4 * s, Endian.little)) {
      out.add(Uint8List.sublistView(mini, s * step, (s + 1) * step));
    }
    return Uint8List.sublistView(out.takeBytes(), 0, size);
  }
}
