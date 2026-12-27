import 'dart:convert';
import 'dart:typed_data';

import 'package:archive/archive.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vaaz_okuyucu/text/docx.dart';
import 'package:vaaz_okuyucu/text/sermon_text.dart';

String say(String s) => segmentParagraph(s).map((e) => e.toString()).join(' | ');

Uint8List docx(String body) {
  final xml = utf8.encode('<?xml version="1.0"?><w:document '
      'xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:body>$body</w:body></w:document>');
  return Uint8List.fromList(
      ZipEncoder().encode(Archive()..addFile(ArchiveFile('word/document.xml', xml.length, xml))));
}

void main() {
  test('Türkçe ve Arapça ayrılır', () {
    expect(say('Rabbimiz şöyle buyurur: إِنَّ اللّٰهَ مَعَ الصَّابِرِينَ “Allah sabredenlerle beraberdir.” (Bakara, 2/153)'),
        'tr:Rabbimiz şöyle buyurur: | ar:إِنْنَ اللّٰهَ مَعَ الصَّابِرِينَ | tr:Allah sabredenlerle beraberdir. | tr:Bakara, iki, yüz elli üç');
  });

  test('kısaltmalar açılır, cümleyi bölmez', () {
    expect(say('Hz. Peygamber (s.a.s.) buyurdu. Hz. Ebû Bekir (r.a.) geldi.'),
        'tr:Hazreti Peygamber sallallahu aleyhi ve sellem buyurdu. | tr:Hazreti Ebû Bekir radıyallahu anh geldi.');
    expect(say('Hz. Âişe (r.anhâ) ve Hz. Musa (a.s.)'), 'tr:Hazreti Âişe radıyallahu anha ve Hazreti Musa aleyhisselam');
    expect(say('Resûlullah (sav) geldi'), 'tr:Resûlullah sallallahu aleyhi ve sellem geldi');
    expect(say('Savaş bitti, o savı reddetti.'), 'tr:Savaş bitti, o savı reddetti.');
  });

  test('ﷺ bulunduğu dilde okunur', () {
    expect(say('Peygamberimiz ﷺ geldi'), 'tr:Peygamberimiz sallallahu aleyhi ve sellem geldi');
    expect(say('قال رسول الله ﷺ'), 'ar:قال رسول الله صلى الله عليه وسلم');
  });

  test('ayet numarası ve secavend okunmaz', () {
    expect(say('قُلْ هُوَ اللَّهُ أَحَدٌ ﴿١﴾ اللَّهُ الصَّمَدُۚ ﴿٢﴾').contains(RegExp('[١٢ۚ﴾]')), false);
  });

  test('Diyanet mushafı kesresi korunur', () {
    expect(say('الَّذ\u06EAينَ'), 'ar:الَّذ\u0650ينَ');
  });

  test('sayılar', () {
    expect(numberTr(1453), 'bin dört yüz elli üç');
    expect(numberTr(2100005), 'iki milyon yüz bin beş');
    expect(ordinalTr(24), 'yirmi dördüncü');
    expect(say("632'de %40 ve 1.400 kişi, 5. ayet"), 'tr:altı yüz otuz ikide yüzde kırk ve bin dört yüz kişi, beşinci ayet');
  });

  test('uzun cümle bölünür, kelime kaybolmaz', () {
    final s = List.filled(120, 'kelime').join(' ');
    final segs = segmentParagraph(s);
    expect(segs.every((e) => e.text.length <= 220), true);
    expect(segs.map((e) => countWords(e.text)).reduce((a, b) => a + b), 120);
  });

  test('uzun paragraf parçalara ayrılır', () {
    final parts = speechParts(List.filled(20, 'Bu bir cümledir, burada biter.').join(' '));
    expect(parts.length, greaterThan(2));
    expect(parts.every((p) => p.length == 1), true); // cümleler birlikte okunur
    expect(parts.expand((p) => p).map((s) => countWords(s.text)).reduce((a, b) => a + b), 100);
    expect(speechParts('***'), isEmpty);
  });

  test('yapıştırılan metin sayfalanır', () {
    final p = List.filled(100, 'kelime').join(' ');
    expect(paginate(List.filled(10, p).join('\n')).length, 4);
    expect(paginate('bir\fiki\füç').length, 3);
    expect(paginate(List.filled(200, 'Bu bir cümledir burada.').join(' ')).length, greaterThan(1));
    expect(paginate('  \n '), isEmpty);
  });

  test('süre tahmini: 1100 Türkçe kelime ~10 dk, Arapça daha ağır', () {
    final tr = estimateDuration([List.filled(1100, 'kelime').join(' ')]);
    expect(tr.inMinutes, 10);
    expect(estimateDuration([List.filled(100, 'الله').join(' ')]) > estimateDuration([List.filled(100, 'kelime').join(' ')]), true);
  });

  test('docx: Word sayfa sonları', () {
    final pages = readDocx(docx('<w:p><w:r><w:t>Bir </w:t></w:r><w:r><w:lastRenderedPageBreak/><w:t>devam</w:t></w:r></w:p>'
        '<w:p><w:r><w:t>İki</w:t></w:r></w:p>'
        '<w:p><w:r><w:br w:type="page"/></w:r></w:p>'
        '<w:p><w:r><w:lastRenderedPageBreak/><w:t>Üç</w:t></w:r></w:p>'));
    expect(pages, [['Bir devam'], ['İki'], ['Üç']]);
  });

  test('docx: bozuk dosya anlaşılır hata verir', () {
    expect(() => readDocx(Uint8List.fromList([1, 2, 3])), throwsFormatException);
  });
}
