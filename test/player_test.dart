import 'dart:async';
import 'dart:io';

import 'package:flutter_test/flutter_test.dart';
import 'package:vaaz_okuyucu/audio_queue.dart';
import 'package:vaaz_okuyucu/sermon.dart';
import 'package:vaaz_okuyucu/sermon_player.dart';
import 'package:vaaz_okuyucu/speech/speech.dart';
import 'package:vaaz_okuyucu/text/sermon_text.dart';

class FakeQueue implements AudioQueue {
  final _i = StreamController<int>.broadcast(sync: true);
  final _p = StreamController<bool>.broadcast(sync: true);
  final _c = StreamController<void>.broadcast(sync: true);
  final tracks = <String>[];
  int at = 0;
  bool on = false;
  double speed = 1;
  @override
  Stream<int> get index => _i.stream;
  @override
  Stream<bool> get playing => _p.stream;
  @override
  Stream<void> get completed => _c.stream;
  @override
  Future<void> start(Track t) async {
    tracks..clear()..add(t.path);
    _i.add(at = 0);
  }
  @override
  Future<void> add(Track t) async => tracks.add(t.path);
  @override
  Future<void> jump(int i) async => _i.add(at = i);
  @override
  void play() => _p.add(on = true);
  @override
  Future<void> pause() async => _p.add(on = false);
  @override
  Future<void> stop() async => _p.add(on = false);
  @override
  Future<void> setSpeed(double s) async => speed = s;

  /// Çalan paragraf biter.
  void finishTrack() => at + 1 < tracks.length ? _i.add(++at) : _c.add(null);
  String get now => tracks[at];
}

class FakeSpeech implements Speech {
  final pending = <String, Completer<String>>{};
  bool auto = true;
  bool fail = false;
  @override
  Future<String> synthesize(List<Segment> part) {
    final p = part.map((e) => e.text).join(' ');
    if (fail) return Future.error('x');
    if (auto) return Future.value(p);
    return (pending[p] = Completer()).future;
  }
  void finish(String p) => pending.remove(p)!.complete(p);
}

void main() {
  late FakeQueue q;
  late FakeSpeech sp;
  late SermonPlayer pl;
  late Sermon s;
  late Directory dir;
  late SermonStore store;
  Future<void> tick() => Future.delayed(const Duration(milliseconds: 5));

  setUp(() async {
    dir = await Directory.systemTemp.createTemp('vaaz');
    q = FakeQueue();
    sp = FakeSpeech();
    store = SermonStore(dir);
    pl = SermonPlayer(q, sp, store);
    s = Sermon(id: '1', title: 't', pages: [['a', 'b'], ['c', 'd'], ['e']]);
    await pl.open(s);
  });
  tearDown(() async {
    await tick();
    await dir.delete(recursive: true);
  });

  test('istenen sayfadan başlar ve sona kadar sürer', () async {
    await pl.playPage(1);
    await tick();
    expect(q.tracks, ['c', 'd', 'e']);
    expect(q.on, true);
    q.finishTrack();
    q.finishTrack();
    expect((pl.page, pl.paragraph), (2, 0));
    q.finishTrack();
    expect(pl.playing, false);
    expect(pl.progress, 1);
    await pl.toggle();
    await tick();
    expect(q.now, 'a');
    expect(pl.playing, true);
  });

  test('ses hazır değilse bekler, hazır olunca kendiliğinden sürer', () async {
    sp.auto = false;
    await pl.toggle();
    await tick();
    expect(pl.preparing, true);
    sp.finish('a');
    await tick();
    expect(pl.preparing, false);
    q.finishTrack();
    expect(pl.preparing, true);
    sp.finish('b');
    await tick();
    expect(q.now, 'b');
    expect((pl.preparing, pl.playing), (false, true));
  });

  test('beklerken duraklatılırsa kendiliğinden çalmaz', () async {
    sp.auto = false;
    await pl.toggle();
    await tick();
    sp.finish('a');
    await tick();
    q.finishTrack();
    await pl.toggle();
    sp.finish('b');
    await tick();
    expect((q.on, pl.playing), (false, false));
    await pl.toggle();
    expect((q.on, q.now), (true, 'b'));
  });

  test('hazırlık sürerken başka sayfaya geçilirse eskisi karışmaz', () async {
    sp.auto = false;
    await pl.toggle();
    await tick();
    await pl.playPage(2);
    await tick();
    sp.finish('a');
    await tick();
    expect(q.tracks, isEmpty);
    sp.finish('e');
    await tick();
    expect(q.tracks, ['e']);
    expect(pl.page, 2);
  });

  test('hata gösterilir, oynat ile yeniden denenir', () async {
    sp.fail = true;
    await pl.toggle();
    await tick();
    expect(pl.error, isNotNull);
    expect(pl.playing, false);
    sp.fail = false;
    await pl.toggle();
    await tick();
    expect((pl.error, q.now), (null, 'a'));
  });

  test('kalınan yer ve hız saklanır', () async {
    await pl.playPage(1);
    await pl.setSpeed(1.75);
    await tick();
    expect(q.speed, 1.75);
    await Future<void>.delayed(const Duration(milliseconds: 100));
    expect((await store.load()).single.lastPage, 1);
    expect(await store.loadSpeed(), 1.75);
  });

  test('vaaz silinince geri gelmez', () async {
    await pl.playPage(1);
    await pl.close();
    await store.delete(s);
    await Future<void>.delayed(const Duration(milliseconds: 100));
    expect(await store.load(), isEmpty);
  });
}
