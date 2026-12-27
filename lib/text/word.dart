import 'dart:typed_data';

import 'doc.dart';
import 'docx.dart';

/// Word dosyasını, uzantısına değil içeriğine bakarak açar (.doc adlı .docx
/// dosyaları ya da tersi sık görülür).
List<List<String>> readWord(Uint8List b) {
  bool starts(List<int> magic) => b.length > magic.length && [for (var i = 0; i < magic.length; i++) b[i] == magic[i]].every((e) => e);
  if (starts(const [0xD0, 0xCF, 0x11, 0xE0])) return readDoc(b);
  if (starts('{\\rtf'.codeUnits)) {
    throw const FormatException('Bu dosya aslında RTF biçiminde. Word\'de açıp .docx olarak kaydedin.');
  }
  return readDocx(b);
}
