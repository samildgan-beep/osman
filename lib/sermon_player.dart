import 'dart:async';

import 'package:flutter/foundation.dart';

import 'audio_queue.dart';
import 'sermon.dart';
import 'speech/speech.dart';
import 'text/sermon_text.dart';

const List<double> kSpeeds = [1, 1.25, 1.5, 1.75, 2];

typedef _Item = ({int page, int paragraph, List<Segment> speech});

/// Vaazı 10-20 saniyelik parçalar hâlinde seslendirir ve çalar. İlk parça hazır olur olmaz
/// çalmaya başlar, kalanları çalma sürerken sırayla hazırlar.
class SermonPlayer extends ChangeNotifier {
  SermonPlayer(this._queue, this._speech, this._store) {
    _subs = [
      _queue.index.listen(_onIndex),
      _queue.playing.listen((v) {
        _playing = v;
        // Kilit ekranından duraklatma/devam da niyeti değiştirir.
        if (_loaded > 0) _wantPlay = v;
        notifyListeners();
      }),
      _queue.completed.listen((_) => _onCompleted()),
    ];
  }

  final AudioQueue _queue;
  final Speech _speech;
  final SermonStore _store;
  late final List<StreamSubscription<void>> _subs;

  Sermon? _sermon;
  List<_Item> _items = const [];
  int _first = 0; // çalma listesindeki ilk parçanın _items içindeki sırası
  int _loaded = 0; // çalma listesine eklenmiş parça sayısı
  int _current = 0;
  int _generation = 0;
  bool _wantPlay = false;
  bool _starved = false; // liste bitti, sıradaki parça daha hazır değil
  bool _finished = false;
  bool _playing = false;
  double _speed = 1;
  String? _error;

  Sermon? get sermon => _sermon;
  double get speed => _speed;
  String? get error => _error;
  int get page => _items.isEmpty ? 0 : _items[_current].page;
  int get paragraph => _items.isEmpty ? 0 : _items[_current].paragraph;
  bool get preparing => _wantPlay && (_loaded == 0 || _starved);
  bool get playing => preparing || (_playing && _loaded > 0 && !_finished);
  double get progress => _items.isEmpty
      ? 0
      : _finished
          ? 1
          : _current / _items.length;

  Future<void> init() async {
    _speed = await _store.loadSpeed();
    await _queue.setSpeed(_speed);
    notifyListeners();
  }

  /// Vaazı ekrana getirir; aynı vaaz zaten açıksa çalmayı bozmaz.
  Future<void> open(Sermon s) async {
    if (_sermon?.id == s.id) return;
    final stopping = close();
    _sermon = s;
    _items = [
      for (var pg = 0; pg < s.pages.length; pg++)
        for (var i = 0; i < s.pages[pg].length; i++)
          for (final part in speechParts(s.pages[pg][i])) (page: pg, paragraph: i, speech: part),
    ];
    final at = _find(s.lastPage, s.lastParagraph);
    _current = at < 0 ? 0 : at;
    notifyListeners();
    await stopping;
  }

  Future<void> close() async {
    _generation++;
    _sermon = null;
    _items = const [];
    _current = _loaded = 0;
    _wantPlay = _starved = _finished = false;
    _error = null;
    notifyListeners();
    await _queue.stop();
  }

  Future<void> toggle() async {
    if (_items.isEmpty) return;
    if (playing) {
      _wantPlay = false;
      notifyListeners();
      await _queue.pause();
    } else if (_finished) {
      await _playIndex(0);
    } else if (_loaded == 0 || _error != null) {
      await _playIndex(_current);
    } else {
      _wantPlay = true;
      notifyListeners();
      if (!_starved) _queue.play();
    }
  }

  Future<void> playPage(int page) => playFrom(page, 0);

  Future<void> playFrom(int page, int paragraph) async {
    final i = _find(page, paragraph);
    if (i >= 0) await _playIndex(i);
  }

  /// Verilen yerdeki, okunacak metin yoksa ondan sonraki ilk parça.
  int _find(int page, int paragraph) => _items
      .indexWhere((e) => e.page > page || e.page == page && e.paragraph >= paragraph);

  Future<void> setSpeed(double v) async {
    _speed = v;
    notifyListeners();
    await _queue.setSpeed(v);
    await _store.saveSpeed(v);
  }

  Future<void> _playIndex(int i) async {
    _wantPlay = true;
    _finished = false;
    _current = i;
    _remember();
    if (_error == null && i >= _first && i < _first + _loaded) {
      _starved = false;
      notifyListeners();
      await _queue.jump(i - _first);
      if (_wantPlay) _queue.play();
      return;
    }
    final gen = ++_generation;
    _loaded = 0;
    _first = i;
    _starved = false;
    _error = null;
    notifyListeners();
    await _queue.pause();
    if (gen == _generation) unawaited(_fill(gen));
  }

  Future<void> _fill(int gen) async {
    final s = _sermon!;
    try {
      for (var i = _first; i < _items.length; i++) {
        final pos = _items[i];
        final path = await _speech.synthesize(pos.speech);
        if (gen != _generation) return;
        final track = Track(id: '${s.id}-$i', path: path, title: '${pos.page + 1}. sayfa', album: s.title);
        if (i == _first) {
          await _queue.start(track);
          if (gen != _generation) return;
          _loaded = 1;
          await _queue.setSpeed(_speed);
          if (_wantPlay) _queue.play();
        } else {
          await _queue.add(track);
          if (gen != _generation) return;
          _loaded++;
          if (_starved) {
            _starved = false;
            await _queue.jump(_loaded - 1);
            if (_wantPlay) _queue.play();
          }
        }
        notifyListeners();
      }
    } catch (e) {
      if (gen != _generation) return;
      debugPrint('Seslendirme hatası: $e');
      _error = 'Seslendirme hazırlanamadı. Tekrar denemek için oynat tuşuna basın.';
      _wantPlay = false;
      await _queue.pause();
      notifyListeners();
    }
  }

  void _onIndex(int i) {
    if (_loaded == 0 || i >= _loaded || _starved) return;
    final now = _first + i;
    if (now == _current) return;
    _current = now;
    _remember();
    notifyListeners();
  }

  void _onCompleted() {
    if (_loaded == 0) return;
    if (_first + _loaded < _items.length) {
      // Kullanıcı başa sarmadı; yalnızca sıradaki parça bekleniyor.
      _starved = true;
      _current = _first + _loaded;
    } else {
      _finished = true;
      _wantPlay = false;
      _current = 0;
      unawaited(_queue.pause());
    }
    _remember();
    notifyListeners();
  }

  void _remember() {
    final s = _sermon;
    if (s == null || _items.isEmpty) return;
    s.lastPage = page;
    s.lastParagraph = paragraph;
    unawaited(_store.save(s).catchError((Object e) => debugPrint('Kayıt hatası: $e')));
  }

  @override
  void dispose() {
    for (final s in _subs) {
      s.cancel();
    }
    super.dispose();
  }
}
