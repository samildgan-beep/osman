import 'dart:convert';
import 'dart:typed_data';

import 'package:archive/archive.dart';
import 'package:xml/xml.dart';

import 'sermon_text.dart';

const _w = 'http://schemas.openxmlformats.org/wordprocessingml/2006/main';

/// Word dosyasını okur. Word'ün kaydettiği sayfa sonlarını kullanır; dosyada
/// sayfa bilgisi yoksa metni kendisi sayfalar.
///
/// Sayfa ortasında bölünen paragraf, okuma yarıda kesilmesin diye başladığı
/// sayfada bütün olarak kalır.
List<List<String>> readDocx(Uint8List bytes) {
  final ArchiveFile? file;
  try {
    file = ZipDecoder().decodeBytes(bytes).findFile('word/document.xml');
  } catch (_) {
    throw const FormatException('Bu dosya geçerli bir Word (.docx) dosyası değil.');
  }
  if (file == null) {
    throw const FormatException('Bu dosya geçerli bir Word (.docx) dosyası değil.');
  }
  final doc = XmlDocument.parse(utf8.decode(file.content as List<int>));

  final pages = <List<String>>[[]];
  var breakPending = false;

  for (final p in doc.descendants.whereType<XmlElement>().where((e) => _is(e, 'p'))) {
    if (_inFallback(p)) continue;
    final text = StringBuffer();
    var breakBefore = p.descendants.whereType<XmlElement>().any((e) =>
        _is(e, 'pageBreakBefore') && !['0', 'false'].contains(e.getAttribute('val', namespaceUri: _w)));
    var breakAfter = false;

    void visit(XmlNode node) {
      for (final e in node.childElements) {
        if (_is(e, 'p') || e.localName == 'Fallback') continue; // metin kutusu ayrıca gezilir
        if (_is(e, 't')) {
          text.write(e.innerText);
        } else if (_is(e, 'tab')) {
          text.write(' ');
        } else if (_is(e, 'lastRenderedPageBreak') ||
            (_is(e, 'br') && e.getAttribute('type', namespaceUri: _w) == 'page')) {
          if (text.toString().trim().isEmpty) {
            breakBefore = true;
          } else {
            breakAfter = true;
          }
        } else if (_is(e, 'br') || _is(e, 'cr')) {
          text.write('\n');
        } else if (_is(e, 'noBreakHyphen')) {
          text.write('-');
        } else {
          visit(e);
        }
      }
    }

    visit(p);
    final paragraphs = splitParagraphs(text.toString());
    if ((breakPending || breakBefore) && pages.last.isNotEmpty) pages.add([]);
    pages.last.addAll(paragraphs);
    breakPending = breakAfter;
  }
  pages.removeWhere((p) => p.isEmpty);
  return pages.length > 1 ? pages : paginateParagraphs(pages.expand((p) => p).toList());
}

bool _is(XmlElement e, String name) => e.localName == name && e.namespaceUri == _w;

bool _inFallback(XmlElement e) => e.ancestors.whereType<XmlElement>().any((a) => a.localName == 'Fallback');
