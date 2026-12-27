import 'dart:typed_data';

/// Bir paragrafın parçalarını araya duraklama koyarak tek ses dosyasında toplar.
class WavBuilder {
  WavBuilder(this.sampleRate);
  final int sampleRate;
  final BytesBuilder _pcm = BytesBuilder(copy: false);

  Duration get duration => Duration(microseconds: _pcm.length ~/ 2 * 1000000 ~/ sampleRate);

  void addSamples(Float32List samples) {
    final out = Int16List(samples.length);
    for (var i = 0; i < samples.length; i++) {
      out[i] = (samples[i].clamp(-1.0, 1.0) * 32767).round();
    }
    _pcm.add(out.buffer.asUint8List());
  }

  void addSilence(int ms) => _pcm.add(Uint8List(sampleRate * ms ~/ 1000 * 2));

  Uint8List build() {
    final data = _pcm.takeBytes();
    final h = ByteData(44);
    void tag(int at, String s) {
      for (var i = 0; i < 4; i++) {
        h.setUint8(at + i, s.codeUnitAt(i));
      }
    }

    tag(0, 'RIFF');
    h.setUint32(4, 36 + data.length, Endian.little);
    tag(8, 'WAVE');
    tag(12, 'fmt ');
    h.setUint32(16, 16, Endian.little);
    h.setUint16(20, 1, Endian.little); // PCM
    h.setUint16(22, 1, Endian.little); // mono
    h.setUint32(24, sampleRate, Endian.little);
    h.setUint32(28, sampleRate * 2, Endian.little);
    h.setUint16(32, 2, Endian.little);
    h.setUint16(34, 16, Endian.little);
    tag(36, 'data');
    h.setUint32(40, data.length, Endian.little);
    return (BytesBuilder(copy: false)
          ..add(h.buffer.asUint8List())
          ..add(data))
        .takeBytes();
  }
}
