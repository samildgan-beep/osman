import '../text/sermon_text.dart';

abstract class Speech {
  /// Metni seslendirip ses dosyasının yolunu döndürür. Aynı metin ikinci kez
  /// istenirse hazır dosya kullanılır.
  Future<String> synthesize(List<Segment> part);
}
