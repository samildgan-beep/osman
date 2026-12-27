import 'package:material_ui/material_ui.dart';

import '../sermon.dart';
import '../text/sermon_text.dart';
import 'format.dart';

class PastePage extends StatefulWidget {
  const PastePage({super.key});

  @override
  State<PastePage> createState() => _PastePageState();
}

class _PastePageState extends State<PastePage> {
  final _text = TextEditingController();
  List<List<String>> _pages = const [];
  Duration _estimate = Duration.zero;

  @override
  void initState() {
    super.initState();
    _text.addListener(() {
      final pages = paginate(_text.text);
      setState(() {
        _pages = pages;
        _estimate = estimateDuration(pages.expand((e) => e));
      });
    });
  }

  @override
  void dispose() {
    _text.dispose();
    super.dispose();
  }

  void _save() {
    // Başlık: Arapça olmayan ilk satır (besmeleyi başlık yapmamak için).
    final lines = _pages.expand((e) => e);
    final line = lines.firstWhere((l) => !isMostlyArabic(l), orElse: () => lines.first);
    final title = line.length <= 60 ? line : '${line.substring(0, line.lastIndexOf(' ', 57).clamp(20, 57))}…';
    Navigator.pop(context, Sermon.create(title, _pages));
  }

  @override
  Widget build(BuildContext context) => Scaffold(
        appBar: AppBar(title: const Text('Metin yapıştır')),
        body: SafeArea(
          child: Padding(
            padding: const EdgeInsets.fromLTRB(20, 8, 20, 16),
            child: Column(crossAxisAlignment: CrossAxisAlignment.stretch, children: [
              Expanded(
                child: TextField(
                  controller: _text,
                  autofocus: true,
                  expands: true,
                  maxLines: null,
                  textAlignVertical: TextAlignVertical.top,
                  style: const TextStyle(fontSize: 17, height: 1.5),
                  decoration: const InputDecoration(
                      hintText: 'Vaaz metnini buraya yapıştırın', border: OutlineInputBorder()),
                ),
              ),
              Padding(
                padding: const EdgeInsets.symmetric(vertical: 12),
                child: Text(
                    _pages.isEmpty ? ' ' : '${_pages.length} sayfa, vaaz üslubuyla yaklaşık ${minutes(_estimate)}',
                    textAlign: TextAlign.center,
                    style: const TextStyle(fontSize: 16)),
              ),
              FilledButton(onPressed: _pages.isEmpty ? null : _save, child: const Text('Kaydet')),
            ]),
          ),
        ),
      );
}
