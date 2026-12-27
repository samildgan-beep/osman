import 'package:audio_session/audio_session.dart';
import 'package:just_audio/just_audio.dart';
import 'package:just_audio_background/just_audio_background.dart';

class Track {
  const Track({required this.id, required this.path, required this.title, required this.album});
  final String id, path, title, album;
}

/// Oynatıcının ihtiyaç duyduğu kadar bir çalma listesi (testte taklit edilebilsin diye ayrı).
abstract class AudioQueue {
  Stream<int> get index;
  Stream<bool> get playing;

  /// Listenin sonuna gelindiğinde tetiklenir.
  Stream<void> get completed;

  Future<void> start(Track first);
  Future<void> add(Track track);
  Future<void> jump(int index);
  void play();
  Future<void> pause();
  Future<void> stop();
  Future<void> setSpeed(double speed);
}

class JustAudioQueue implements AudioQueue {
  final AudioPlayer _player = AudioPlayer();

  static Future<JustAudioQueue> create() async {
    final session = await AudioSession.instance;
    await session.configure(const AudioSessionConfiguration.speech());
    return JustAudioQueue();
  }

  AudioSource _source(Track t) => AudioSource.file(t.path, tag: MediaItem(id: t.id, title: t.title, album: t.album));

  @override
  Stream<int> get index => _player.currentIndexStream.where((i) => i != null).cast<int>();
  @override
  Stream<bool> get playing => _player.playingStream;
  @override
  Stream<void> get completed =>
      _player.processingStateStream.where((s) => s == ProcessingState.completed).map((_) {});

  @override
  Future<void> start(Track first) => _player.setAudioSources([_source(first)]);
  @override
  Future<void> add(Track track) => _player.addAudioSource(_source(track));
  @override
  Future<void> jump(int index) => _player.seek(Duration.zero, index: index);
  @override
  void play() => _player.play();
  @override
  Future<void> pause() => _player.pause();
  @override
  Future<void> stop() => _player.stop();
  @override
  Future<void> setSpeed(double speed) => _player.setSpeed(speed);
}
