/// Metin işleme kodunu web sitesine açar. Çıktı: docs/metin.js
/// (tool/web_derle.sh ile üretilir).
library;

import 'dart:convert';
import 'dart:js_interop';
import 'dart:typed_data';

import '../text/sermon_text.dart';
import '../text/word.dart';

@JS('vaazPaginate')
external set _paginate(JSFunction f);
@JS('vaazReadFile')
external set _readFile(JSFunction f);
@JS('vaazAnalyze')
external set _analyze(JSFunction f);

void main() {
  _paginate = ((String text) => _describe(paginate(text))).toJS;
  _readFile = ((JSUint8Array bytes, bool isWord) {
    try {
      final Uint8List b = bytes.toDart;
      return _describe(isWord ? readWord(b) : paginate(decodeText(b)));
    } on FormatException catch (e) {
      return jsonEncode({'error': e.message});
    }
  }).toJS;
  _analyze = ((String pagesJson) => jsonEncode([
        for (final page in jsonDecode(pagesJson) as List)
          {
            'seconds': estimateDuration((page as List).cast<String>()).inSeconds,
            'paragraphs': [
              for (final p in page.cast<String>())
                {
                  'text': p,
                  'arabic': isMostlyArabic(p),
                  'parts': [
                    for (final part in speechParts(p))
                      [
                        for (final s in part) {'lang': s.lang.name, 'text': s.text, 'pause': s.pauseAfterMs},
                      ],
                  ],
                },
            ],
          },
      ])).toJS;
}

String _describe(List<List<String>> pages) {
  final lines = pages.expand((e) => e);
  final title = lines.isEmpty ? '' : lines.firstWhere((l) => !isMostlyArabic(l), orElse: () => lines.first);
  return jsonEncode({
    'pages': pages,
    'title': title,
    'seconds': estimateDuration(lines).inSeconds,
  });
}
