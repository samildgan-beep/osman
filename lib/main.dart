import 'package:just_audio_background/just_audio_background.dart';
import 'package:material_ui/material_ui.dart';
import 'package:path_provider/path_provider.dart';

import 'audio_queue.dart';
import 'sermon.dart';
import 'sermon_player.dart';
import 'speech/supertonic_speech.dart';
import 'ui/library_page.dart';
import 'ui/theme.dart';

Future<void> main() async {
  WidgetsFlutterBinding.ensureInitialized();
  await JustAudioBackground.init(
    androidNotificationChannelId: 'com.vaazokuyucu.ses',
    androidNotificationChannelName: 'Vaaz seslendirme',
    androidNotificationOngoing: true,
  );
  runApp(const VaazApp());
}

class VaazApp extends StatefulWidget {
  const VaazApp({super.key});

  @override
  State<VaazApp> createState() => _VaazAppState();
}

class _VaazAppState extends State<VaazApp> {
  late Future<(SermonStore, SermonPlayer)> _start = _setUp();

  Future<(SermonStore, SermonPlayer)> _setUp() async {
    final support = await getApplicationSupportDirectory();
    final speech = await SupertonicSpeech.create(support: support, cache: await getApplicationCacheDirectory());
    final store = SermonStore(await getApplicationDocumentsDirectory());
    final player = SermonPlayer(await JustAudioQueue.create(), speech, store);
    await player.init();
    return (store, player);
  }

  @override
  Widget build(BuildContext context) => MaterialApp(
        title: 'Vaaz Okuyucu',
        theme: appTheme(Brightness.light),
        darkTheme: appTheme(Brightness.dark),
        home: FutureBuilder(
          future: _start,
          builder: (context, snap) {
            if (snap.data case (final store, final player)) return LibraryPage(store: store, player: player);
            return Scaffold(
              body: Center(
                child: Padding(
                  padding: const EdgeInsets.all(32),
                  child: snap.hasError
                      ? Column(mainAxisSize: MainAxisSize.min, children: [
                          const Text('Ses hazırlanamadı. Telefonda yaklaşık 500 MB boş yer olduğundan emin olun.',
                              textAlign: TextAlign.center),
                          const SizedBox(height: 16),
                          FilledButton(
                              onPressed: () => setState(() => _start = _setUp()), child: const Text('Tekrar dene')),
                        ])
                      : const Column(mainAxisSize: MainAxisSize.min, children: [
                          CircularProgressIndicator(),
                          SizedBox(height: 16),
                          Text('Ses hazırlanıyor'),
                        ]),
                ),
              ),
            );
          },
        ),
      );
}
