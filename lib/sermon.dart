import 'dart:convert';
import 'dart:io';

import 'package:path/path.dart' as p;

import 'text/sermon_text.dart';

class Sermon {
  Sermon({required this.id, required this.title, required this.pages, this.lastPage = 0, this.lastParagraph = 0});

  factory Sermon.create(String title, List<List<String>> pages) {
    final now = DateTime.now().microsecondsSinceEpoch.toString();
    return Sermon(id: now, title: title, pages: pages);
  }

  factory Sermon.fromJson(Map<String, dynamic> j) => Sermon(
        id: j['id'] as String,
        title: j['title'] as String,
        pages: [for (final page in j['pages'] as List) (page as List).cast<String>()],
        lastPage: j['lastPage'] as int? ?? 0,
        lastParagraph: j['lastParagraph'] as int? ?? 0,
      );

  final String id;
  final String title;
  final List<List<String>> pages;

  /// Kalınan yer.
  int lastPage;
  int lastParagraph;

  late final Duration estimate = estimateDuration(pages.expand((e) => e));
  late final List<Duration> pageEstimates = [for (final page in pages) estimateDuration(page)];

  Map<String, dynamic> toJson() =>
      {'id': id, 'title': title, 'pages': pages, 'lastPage': lastPage, 'lastParagraph': lastParagraph};
}

/// Vaazları ve hız tercihini telefonda JSON olarak saklar; hiçbir yere göndermez.
class SermonStore {
  SermonStore(this.dir);
  final Directory dir;

  File _file(String id) => File(p.join(dir.path, '$id.vaaz.json'));
  File get _settings => File(p.join(dir.path, 'ayarlar.json'));

  Future<List<Sermon>> load() async {
    if (!await dir.exists()) return [];
    final out = <Sermon>[];
    await for (final f in dir.list()) {
      if (f is! File || !f.path.endsWith('.vaaz.json')) continue;
      try {
        out.add(Sermon.fromJson(jsonDecode(await f.readAsString()) as Map<String, dynamic>));
      } catch (_) {
        // Bozuk bir kayıt diğer vaazların açılmasını engellemesin.
      }
    }
    out.sort((a, b) => b.id.compareTo(a.id));
    return out;
  }

  // Yazmalar sıraya girer; yarım kalan yazma kaydı bozmasın diye önce geçici dosya.
  Future<void> _writes = Future.value();
  Future<void> _write(File f, Object json) {
    final text = jsonEncode(json);
    final done = _writes.then((_) async {
      await dir.create(recursive: true);
      final tmp = File('${f.path}.tmp');
      await tmp.writeAsString(text, flush: true);
      await tmp.rename(f.path);
    });
    _writes = done.catchError((_) {});
    return done;
  }

  Future<void> save(Sermon s) => _write(_file(s.id), s.toJson());

  Future<void> delete(Sermon s) => _writes.then((_) async {
        final f = _file(s.id);
        if (await f.exists()) await f.delete();
      });

  Future<double> loadSpeed() async {
    try {
      return ((jsonDecode(await _settings.readAsString()) as Map)['speed'] as num).toDouble();
    } catch (_) {
      return 1;
    }
  }

  Future<void> saveSpeed(double v) => _write(_settings, {'speed': v});
}
