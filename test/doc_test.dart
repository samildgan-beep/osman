import 'dart:io';
import 'dart:typed_data';

import 'package:flutter_test/flutter_test.dart';
import 'package:vaaz_okuyucu/text/word.dart';

void main() {
  Uint8List file(String n) => File('test/dosyalar/$n').readAsBytesSync();

  test('.doc: Türkçe, Arapça ve sayfa sonu', () {
    final pages = readWord(file('vaaz.doc'));
    expect(pages.length, 2);
    expect(pages[0].length, 5);
    expect(pages[0][1], startsWith('Aziz müminler! Bugünkü sohbetimizin konusu sabırdır.'));
    expect(pages[0][2], 'يَا أَيُّهَا الَّذِينَ آمَنُوا اسْتَعِينُوا بِالصَّبْرِ وَالصَّلَاةِ إِنَّ اللَّهَ مَعَ الصَّابِرِينَ');
    expect(pages[0][3], '“Ey iman edenler! Sabır ve namazla Allah’tan yardım isteyin.” (Bakara, 2/153)');
    expect(pages[1], ['İkinci sayfadayız. Rabbim hepimizden razı olsun.', 'Üçüncü paragraf burada biter.']);
  });

  test('.doc: küçük dosya', () {
    expect(readWord(file('lamelif.doc')).first.first, 'والصلاة والسلام على رسول الله قال مال ملا الأعمال');
  });

  test('.doc: bozuk dosyalar anlaşılır hata verir', () {
    final good = file('vaaz.doc');
    for (final n in [9, 100, 600, 2000, 5000]) {
      expect(() => readWord(Uint8List.sublistView(good, 0, n)), throwsFormatException, reason: '$n bayt');
    }
    expect(() => readWord(Uint8List.fromList('{\\rtf1 merhaba}'.codeUnits)), throwsFormatException);
  });
}
