import 'dart:convert';
import 'dart:io';
import 'dart:isolate';

import 'package:archive/archive.dart' show getCrc32;
import 'package:flutter/services.dart';
import 'package:path/path.dart' as p;
import 'package:sherpa_onnx/sherpa_onnx.dart' as sherpa;

import '../text/sermon_text.dart';
import 'speech.dart';
import 'tighten.dart';
import 'wav.dart';

/// Supertonic 3'ün "M2" erkek sesi (dosyadaki sıra: F1-F5, M1-M5).
const int _voice = 6;
const int _steps = 5;

/// Model dosyaları değişince artırılır.
const String _version = 'supertonic3-m2-1';

/// Ses ayarı değişince artırılır; eski ses dosyaları kullanılmaz.
const String _audioVersion = 'supertonic3-m2-2';

const List<String> voiceFiles = [
  'duration_predictor.int8.onnx',
  'text_encoder.int8.onnx',
  'vector_estimator.int8.onnx',
  'vocoder.int8.onnx',
  'tts.json',
  'unicode_indexer.bin',
  'voice.bin',
];

/// Seslendirmeyi internete bağlanmadan, telefonda, ayrı bir isolate'te yapar.
class SupertonicSpeech implements Speech {
  SupertonicSpeech({required this.modelDir, required this.cacheDir});

  /// Uygulama paketindeki ses modelini ilk açılışta diske çıkarır.
  static Future<SupertonicSpeech> create({required Directory support, required Directory cache}) async {
    final dir = Directory(p.join(support.path, _version));
    final done = File(p.join(dir.path, 'tamam'));
    if (!await done.exists()) {
      await dir.create(recursive: true);
      for (final name in voiceFiles) {
        final data = await rootBundle.load('assets/voice/$name');
        await File(p.join(dir.path, name)).writeAsBytes(Uint8List.sublistView(data), flush: true);
        rootBundle.evict('assets/voice/$name');
      }
      await done.create();
    }
    final audio = Directory(p.join(cache.path, 'ses'));
    await audio.create(recursive: true);
    await _trim(audio);
    return SupertonicSpeech(modelDir: dir, cacheDir: audio);
  }

  /// Eski ses dosyalarını siler (yaklaşık bir saatlik ses saklanır).
  static Future<void> _trim(Directory dir, {int maxBytes = 320 * 1024 * 1024}) async {
    final files = [
      await for (final f in dir.list())
        if (f is File) (f, await f.stat()),
    ]..sort((a, b) => b.$2.modified.compareTo(a.$2.modified));
    var total = 0;
    for (final (f, stat) in files) {
      total += stat.size;
      if (total > maxBytes || f.path.endsWith('.tmp')) await f.delete();
    }
  }

  final Directory modelDir;
  final Directory cacheDir;
  Future<SendPort>? _worker;

  @override
  Future<String> synthesize(List<Segment> part) async {
    final text = utf8.encode('$_audioVersion|${part.map((s) => '$s~${s.pauseAfterMs}').join('|')}');
    // Object.hash her açılışta değişebildiği için kalıcı bir sağlama kullanılır.
    final name = '${getCrc32(text).toRadixString(16)}-${getCrc32(text.reversed.toList()).toRadixString(16)}-${text.length}';
    final path = p.join(cacheDir.path, '$name.wav');
    if (await File(path).exists()) return path;

    final worker = await (_worker ??= _spawn());
    final reply = ReceivePort();
    worker.send((part, path, reply.sendPort));
    final error = await reply.first;
    if (error != null) throw StateError(error as String);
    return path;
  }

  Future<SendPort> _spawn() async {
    final ready = ReceivePort();
    try {
      await Isolate.spawn(_run, (modelDir.path, ready.sendPort), debugName: 'seslendirme');
      final first = await ready.first;
      if (first is SendPort) return first;
      throw StateError('$first');
    } catch (_) {
      _worker = null; // sonraki denemede baştan kurulsun
      rethrow;
    }
  }
}

void _run((String, SendPort) args) {
  final (dir, ready) = args;
  final sherpa.OfflineTts tts;
  try {
    sherpa.initBindings();
    tts = sherpa.OfflineTts(sherpa.OfflineTtsConfig(
      model: sherpa.OfflineTtsModelConfig(
        supertonic: sherpa.OfflineTtsSupertonicModelConfig(
          durationPredictor: p.join(dir, voiceFiles[0]),
          textEncoder: p.join(dir, voiceFiles[1]),
          vectorEstimator: p.join(dir, voiceFiles[2]),
          vocoder: p.join(dir, voiceFiles[3]),
          ttsJson: p.join(dir, voiceFiles[4]),
          unicodeIndexer: p.join(dir, voiceFiles[5]),
          voiceStyle: p.join(dir, voiceFiles[6]),
        ),
        numThreads: 2,
      ),
    ));
  } catch (e) {
    ready.send('$e');
    return;
  }
  final inbox = ReceivePort();
  ready.send(inbox.sendPort);
  inbox.listen((message) {
    final (part, path, reply) = message as (List<Segment>, String, SendPort);
    try {
      final wav = WavBuilder(tts.sampleRate);
      for (final s in part) {
        final audio = tts.generateWithConfig(
          text: s.text,
          config: sherpa.OfflineTtsGenerationConfig(sid: _voice, numSteps: _steps, extra: {'lang': s.lang.name}),
        );
        if (audio.samples.isEmpty) throw StateError('Ses üretilemedi: ${s.text}');
        wav
          ..addSamples(tighten(audio.samples, tts.sampleRate))
          ..addSilence(s.pauseAfterMs);
      }
      // Yarım kalmış dosya hazır sanılmasın.
      File('$path.tmp')
        ..writeAsBytesSync(wav.build(), flush: true)
        ..renameSync(path);
      reply.send(null);
    } catch (e) {
      reply.send('$e');
    }
  });
}
