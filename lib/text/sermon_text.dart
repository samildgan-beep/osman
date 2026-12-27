/// Vaaz metnini sayfalara, paragraflara ve seslendirme parçalarına ayırır.
library;

import 'dart:convert';
import 'dart:typed_data';

enum Lang { tr, ar }

/// Tek dilde, tek nefeste okunacak metin parçası.
class Segment {
  const Segment(this.lang, this.text, {this.pauseAfterMs = 150});
  final Lang lang;
  final String text;
  final int pauseAfterMs;

  @override
  String toString() => '${lang.name}:$text';
}

const int kWordsPerPage = 330;

// Kürsüde ağır, vurgulu ve duraklı okuma için varsayılan hızlar (kelime/dk).
const double _trWordsPerMinute = 110;
const double _arWordsPerMinute = 65;
const double _paragraphPauseSeconds = 1.5;

final RegExp _arLetter =
    RegExp(r'[\u0620-\u064A\u066E-\u06D3\u06FA-\u06FC\u0750-\u077F\u08A0-\u08C9\uFB50-\uFDCF\uFDF0-\uFDFC\uFE70-\uFEFC]');
final RegExp _latin = RegExp(r'[A-Za-z\u00C0-\u024F\u1E00-\u1EFF]');

bool hasArabic(String s) => _arLetter.hasMatch(s);

/// Paragrafın çoğunluğu Arapça mı? (ekranda sağdan sola göstermek için)
bool isMostlyArabic(String s) =>
    _arLetter.allMatches(s).length > _latin.allMatches(s).length;

// ---------------------------------------------------------------- sayfalama

List<String> splitParagraphs(String text) => text
    .replaceAll('\r\n', '\n')
    .replaceAll('\r', '\n')
    .split('\n')
    .map((p) => p.replaceAll(RegExp(r'[ \t\u00A0]+'), ' ').trim())
    .where((p) => p.isNotEmpty)
    .toList();

int countWords(String s) => RegExp(r'\S+')
    .allMatches(s)
    .where((m) => _latin.hasMatch(m[0]!) || hasArabic(m[0]!) || m[0]!.contains(RegExp(r'\d')))
    .length;

/// Yapıştırılan metni sayfalara böler. Metinde sayfa sonu karakteri varsa ona
/// uyar; yoksa yaklaşık bir A4 dolduracak kadar paragrafı bir araya getirir.
List<List<String>> paginate(String text) {
  if (text.contains('\f')) {
    return text.split('\f').map(splitParagraphs).where((p) => p.isNotEmpty).toList();
  }
  return paginateParagraphs(splitParagraphs(text));
}

List<List<String>> paginateParagraphs(List<String> paragraphs) {
  final pages = <List<String>>[];
  var page = <String>[];
  var words = 0;
  for (final p in paragraphs.expand(_breakLongParagraph)) {
    final n = countWords(p);
    if (page.isNotEmpty && words + n > kWordsPerPage) {
      pages.add(page);
      page = [];
      words = 0;
    }
    page.add(p);
    words += n;
  }
  if (page.isNotEmpty) pages.add(page);
  return pages;
}

/// Hiç satır başı olmayan metinlerde bir sayfayı aşan paragrafı cümleden böler.
Iterable<String> _breakLongParagraph(String p) sync* {
  if (countWords(p) <= kWordsPerPage) {
    yield p;
    return;
  }
  var cur = '';
  for (final s in p.split(RegExp(r'(?<=[.!?…؟])\s+'))) {
    if (cur.isNotEmpty && countWords(cur) + countWords(s) > kWordsPerPage ~/ 3) {
      yield cur;
      cur = s;
    } else {
      cur = cur.isEmpty ? s : '$cur $s';
    }
  }
  if (cur.isNotEmpty) yield cur;
}

// ------------------------------------------------------------- süre tahmini

Duration estimateDuration(Iterable<String> paragraphs) {
  var seconds = 0.0;
  for (final p in paragraphs) {
    for (final s in segmentParagraph(p)) {
      final wpm = s.lang == Lang.ar ? _arWordsPerMinute : _trWordsPerMinute;
      seconds += countWords(s.text) * 60 / wpm;
    }
    seconds += _paragraphPauseSeconds;
  }
  return Duration(seconds: seconds.round());
}

// ------------------------------------------------------ seslendirme parçaları

List<Segment> segmentParagraph(String paragraph) {
  final runs = <(Lang, StringBuffer)>[];
  for (final ch in _normalize(paragraph).split('')) {
    final lang = _arLetter.hasMatch(ch)
        ? Lang.ar
        : _latin.hasMatch(ch)
            ? Lang.tr
            : null;
    if (runs.isEmpty) {
      if (lang == null && ch.trim().isEmpty) continue;
      runs.add((lang ?? Lang.tr, StringBuffer(ch)));
    } else if (lang == null || lang == runs.last.$1) {
      runs.last.$2.write(ch);
    } else {
      runs.add((lang, StringBuffer(ch)));
    }
  }
  final out = <Segment>[];
  for (final (lang, buf) in runs) {
    final raw = buf.toString();
    final text = lang == Lang.ar ? _speakArabic(raw) : _speakTurkish(raw);
    for (final piece in _sentences(text)) {
      final t = _trimPunctuation(piece.replaceAll(RegExp(r'\s+'), ' '));
      if (!_arLetter.hasMatch(t) && !_latin.hasMatch(t)) continue;
      out.add(Segment(lang, t));
    }
  }
  return out;
}

/// Paragrafı 10-20 saniyelik parçalara toplar; böylece çalma, uzun paragrafın
/// tamamının hazırlanmasını beklemez. Aynı dildeki cümleler tek seferde
/// okunur; cümle cümle okumak noktalarda uzun beklemelere yol açıyordu.
List<List<Segment>> speechParts(String paragraph) {
  final parts = <List<Segment>>[];
  var size = 0;
  for (final s in segmentParagraph(paragraph)) {
    if (parts.isEmpty || size + s.text.length > 220) {
      parts.add([]);
      size = 0;
    }
    final part = parts.last;
    if (part.isNotEmpty && part.last.lang == s.lang) {
      final before = part.removeLast().text;
      final comma = RegExp(r'[.!?…؟:;؛]$').hasMatch(before) ? '' : (s.lang == Lang.ar ? '،' : ',');
      part.add(Segment(s.lang, '$before$comma ${s.text}'));
    } else {
      part.add(s);
    }
    size += s.text.length;
  }
  if (parts.isNotEmpty) {
    final last = parts.last.removeLast();
    parts.last.add(Segment(last.lang, last.text, pauseAfterMs: 550)); // paragraf arası
  }
  return parts;
}

/// Ses modelinin doğru okuması için Arapça yazımı sadeleştirir.
String _speakArabic(String s) => s
    .replaceAll('\u0627\u0670', '\u0622') // Türk mushaf imlası: ا + ٰ -> آ
    .replaceAllMapped(RegExp('\u0646([\u064B-\u0650]?)\u0651'), (m) => '\u0646\u0652\u0646${m[1]}'); // نّ -> نْن

String _normalize(String s) {
  s = s
      .replaceAll(RegExp(r'[\u200B-\u200F\u202A-\u202E\u2066-\u2069\uFEFF\u00AD\u0640]'), '')
      .replaceAll(RegExp(r'[﴾﴿]\s*[\d\u0660-\u0669\u06F0-\u06F9]+\s*[﴾﴿]'), ' ') // ayet no
      .replaceAll(RegExp(r'\u06DD\s*[\d\u0660-\u0669\u06F0-\u06F9]*'), ' ')
      .replaceAll(RegExp('[﴾﴿]'), ' ')
      .replaceAll('\u06E1', '\u0652') // mushaf cezmi -> cezm
      .replaceAll('\u06EA', '\u0650') // Diyanet mushafındaki ye öncesi kesre
      .replaceAll('\u0671', '\u0627') // vasıl elifi
      .replaceAll(RegExp(r'[\u06D6-\u06ED\u0610-\u061A]'), '') // secavend
      .replaceAll(RegExp('[’‘`´]'), "'")
      .replaceAll(RegExp('[“”„«»"]'), '');
  // ﷺ / ﷻ: hangi dilde geçiyorsa o dilde okunur.
  return s.replaceAllMapped(RegExp('[ﷺﷻ]'), (m) {
    final before = s.substring(0, m.start);
    final a = before.lastIndexOf(_arLetter), l = before.lastIndexOf(_latin);
    if (a > l) return m[0] == 'ﷺ' ? ' صلى الله عليه وسلم ' : ' جل جلاله ';
    return m[0] == 'ﷺ' ? ' sallallahu aleyhi ve sellem ' : ' celle celalühü ';
  });
}

final List<(RegExp, String)> _abbreviations = [
  (r'\(?(?<!\p{L})s\.?\s?a\.?\s?[vs]\.?(?![\p{L}])\)?', ' sallallahu aleyhi ve sellem '),
  (r'\(?(?<!\p{L})c\.\s?c\.?(?![\p{L}])\)?', ' celle celalühü '),
  (r'\(?(?<!\p{L})a\.\s?s\.?(?![\p{L}])\)?', ' aleyhisselam '),
  (r'\(?(?<!\p{L})r\.\s?anhüm[aâ](?![\p{L}])\.?\)?', ' radıyallahu anhüma '),
  (r'\(?(?<!\p{L})r\.\s?anh[aâ](?![\p{L}])\.?\)?', ' radıyallahu anha '),
  (r'\(?(?<!\p{L})r\.\s?a\.?(?![\p{L}])\)?', ' radıyallahu anh '),
  (r'(?<!\p{L})Hz\.?(?![\p{L}])', 'Hazreti'),
  (r'(?<!\p{L})vb\.(?![\p{L}])', 've benzeri'),
  (r'(?<!\p{L})vs\.(?![\p{L}])', 'vesaire'),
  (r'(?<!\p{L})bkz\.', 'bakınız'),
  (r'(?<!\p{L})Dr\.', 'Doktor'),
  (r'(?<!\p{L})Prof\.', 'Profesör'),
  (r'(?<!\p{L})M\.\s?S\.', 'milattan sonra'),
  (r'(?<!\p{L})M\.\s?Ö\.', 'milattan önce'),
].map((e) => (RegExp(e.$1, caseSensitive: e.$1.startsWith(r'(?<!\p{L})M'), unicode: true), e.$2)).toList();

String _speakTurkish(String s) {
  for (final (re, to) in _abbreviations) {
    s = s.replaceAll(re, to);
  }
  s = s
      .replaceAllMapped(RegExp(r'\b(\d{1,3}(?:\.\d{3})+)\b'), (m) => m[1]!.replaceAll('.', ''))
      .replaceAllMapped(RegExp(r'%\s?(\d+)'), (m) => 'yüzde ${m[1]}')
      .replaceAllMapped(RegExp(r'(\d+),(\d+)'), (m) => '${m[1]} virgül ${m[2]}')
      // Bakara, 2/153-155 -> "iki, yüz elli üç, yüz elli beş"
      .replaceAllMapped(RegExp(r'(\d)\s?[/–-]\s?(?=\d)'), (m) => '${m[1]}, ')
      .replaceAllMapped(RegExp(r"(\d+)\.(?=\s+[a-zçğıöşüâîû])"), (m) => ordinalTr(int.parse(m[1]!)))
      .replaceAllMapped(RegExp(r"\d{1,12}'?"), (m) {
    final n = m[0]!.replaceAll("'", '');
    return numberTr(int.parse(n));
  });
  return s
      .replaceAll(RegExp(r'[()\[\]{}*_#|•·]'), ', ')
      .replaceAll(RegExp(r'\s*,(\s*,)+'), ',')
      .replaceAllMapped(RegExp(r'\s+([,.;:!?])'), (m) => m[1]!)
      .replaceAllMapped(RegExp(r'([.!?;:]),'), (m) => m[1]!)
      .replaceAllMapped(RegExp(r',\s*([.!?;:])'), (m) => m[1]!)
      .replaceAll(RegExp(r'\s+'), ' ')
      .trim();
}

const _ones = ['', 'bir', 'iki', 'üç', 'dört', 'beş', 'altı', 'yedi', 'sekiz', 'dokuz'];
const _tens = ['', 'on', 'yirmi', 'otuz', 'kırk', 'elli', 'altmış', 'yetmiş', 'seksen', 'doksan'];

String numberTr(int n) {
  if (n == 0) return 'sıfır';
  final parts = <String>[];
  for (final (value, name) in [(1000000000, 'milyar'), (1000000, 'milyon'), (1000, 'bin')]) {
    final q = n ~/ value;
    if (q > 0) {
      if (!(value == 1000 && q == 1)) parts.add(numberTr(q));
      parts.add(name);
      n %= value;
    }
  }
  if (n >= 100) {
    if (n ~/ 100 > 1) parts.add(_ones[n ~/ 100]);
    parts.add('yüz');
    n %= 100;
  }
  if (n >= 10) parts.add(_tens[n ~/ 10]);
  if (n % 10 > 0) parts.add(_ones[n % 10]);
  return parts.join(' ');
}

String ordinalTr(int n) {
  const map = {
    'bir': 'birinci', 'iki': 'ikinci', 'üç': 'üçüncü', 'dört': 'dördüncü', 'beş': 'beşinci',
    'altı': 'altıncı', 'yedi': 'yedinci', 'sekiz': 'sekizinci', 'dokuz': 'dokuzuncu',
    'on': 'onuncu', 'yirmi': 'yirminci', 'otuz': 'otuzuncu', 'kırk': 'kırkıncı', 'elli': 'ellinci',
    'altmış': 'altmışıncı', 'yetmiş': 'yetmişinci', 'seksen': 'sekseninci', 'doksan': 'doksanıncı',
    'yüz': 'yüzüncü', 'bin': 'bininci', 'milyon': 'milyonuncu', 'milyar': 'milyarıncı',
    'sıfır': 'sıfırıncı',
  };
  final words = numberTr(n).split(' ');
  words.last = map[words.last]!;
  return words.join(' ');
}

const int _maxChars = 220;

/// Cümlelere böler; çok uzun cümleleri virgülden, o da yoksa boşluktan ayırır.
Iterable<String> _sentences(String text) sync* {
  for (final s in text.split(RegExp(r'(?<=[.!?…؟;:؛])\s+'))) {
    var rest = s.trim();
    while (rest.length > _maxChars) {
      final head = rest.substring(0, _maxChars);
      var cut = head.lastIndexOf(RegExp('[,،]'));
      if (cut < 60) cut = head.lastIndexOf(' ');
      if (cut < 1) cut = _maxChars - 1;
      yield rest.substring(0, cut + 1).trim();
      rest = rest.substring(cut + 1).trim();
    }
    if (rest.isNotEmpty) yield rest;
  }
}

String _trimPunctuation(String s) =>
    s.replaceAll(RegExp(r"^[\s,;:.\-–—)'،(\[\]]+"), '').replaceAll(RegExp(r"[\s,;\-–—('،)\[\]]+$"), '');

/// .txt dosyaları: UTF-8, değilse eski Windows (UTF-16) kayıtları.
String decodeText(Uint8List b) {
  if (b.length >= 2 && (b[0] == 0xFF && b[1] == 0xFE || b[0] == 0xFE && b[1] == 0xFF)) {
    final little = b[0] == 0xFF;
    return String.fromCharCodes([
      for (var i = 2; i + 1 < b.length; i += 2) little ? b[i] | b[i + 1] << 8 : b[i] << 8 | b[i + 1],
    ]);
  }
  try {
    return utf8.decode(b);
  } on FormatException {
    throw const FormatException('Dosyanın karakter kodlaması tanınmadı. Metni kopyalayıp yapıştırmayı deneyin.');
  }
}
