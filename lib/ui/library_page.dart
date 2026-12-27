import 'package:file_picker/file_picker.dart';
import 'package:material_ui/material_ui.dart';

import '../sermon.dart';
import '../sermon_player.dart';
import '../text/sermon_text.dart';
import '../text/word.dart';
import 'format.dart';
import 'paste_page.dart';
import 'player_page.dart';

class LibraryPage extends StatefulWidget {
  const LibraryPage({super.key, required this.store, required this.player});
  final SermonStore store;
  final SermonPlayer player;

  @override
  State<LibraryPage> createState() => _LibraryPageState();
}

class _LibraryPageState extends State<LibraryPage> {
  List<Sermon>? _sermons;

  @override
  void initState() {
    super.initState();
    widget.store.load().then((v) {
      if (mounted) setState(() => _sermons = v);
    });
  }

  Future<void> _open(Sermon s) => Navigator.of(context)
      .push(MaterialPageRoute<void>(builder: (_) => PlayerPage(sermon: s, player: widget.player)));

  Future<void> _add(Sermon s) async {
    await widget.store.save(s);
    if (!mounted) return;
    setState(() => _sermons = [s, ...?_sermons]);
    await _open(s);
  }

  void _say(String text) => ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(text)));

  Future<void> _pickFile() async {
    try {
      final f = await FilePicker.pickFile(type: FileType.custom, allowedExtensions: const ['docx', 'doc', 'txt']);
      if (f == null) return;
      final bytes = await f.readAsBytes();
      final isWord = RegExp(r'\.docx?$', caseSensitive: false).hasMatch(f.name);
      final pages = isWord ? readWord(bytes) : paginate(decodeText(bytes));
      if (pages.isEmpty) return _say('Dosyada okunacak metin bulunamadı.');
      await _add(Sermon.create(f.name.replaceAll(RegExp(r'\.[^.]+$'), ''), pages));
    } on FormatException catch (e) {
      _say(e.message);
    } catch (_) {
      _say('Dosya açılamadı.');
    }
  }

  Future<void> _paste() async {
    final s = await Navigator.of(context).push(MaterialPageRoute<Sermon>(builder: (_) => const PastePage()));
    if (s != null) await _add(s);
  }

  Future<void> _delete(Sermon s) async {
    final ok = await showDialog<bool>(
      context: context,
      builder: (c) => AlertDialog(
        title: const Text('Vaaz silinsin mi?'),
        content: Text(s.title),
        actions: [
          TextButton(onPressed: () => Navigator.pop(c, false), child: const Text('Vazgeç')),
          TextButton(onPressed: () => Navigator.pop(c, true), child: const Text('Sil')),
        ],
      ),
    );
    if (ok != true) return;
    if (widget.player.sermon?.id == s.id) await widget.player.close();
    await widget.store.delete(s);
    if (mounted) setState(() => _sermons!.remove(s));
  }

  @override
  Widget build(BuildContext context) {
    final list = _sermons;
    final scheme = Theme.of(context).colorScheme;
    return Scaffold(
      appBar: AppBar(title: const Text('Vaazlarım')),
      body: SafeArea(
        child: Column(children: [
          Expanded(
            child: list == null
                ? const SizedBox()
                : list.isEmpty
                    ? Center(
                        child: Padding(
                          padding: const EdgeInsets.all(40),
                          child: Text('Henüz vaaz yok.\nAşağıdan bir Word dosyası seçin\nya da metni yapıştırın.',
                              textAlign: TextAlign.center,
                              style: TextStyle(fontSize: 17, height: 1.5, color: scheme.onSurfaceVariant)),
                        ),
                      )
                    : ListenableBuilder(
                        listenable: widget.player,
                        builder: (context, _) => ListView.separated(
                          itemCount: list.length,
                          separatorBuilder: (_, _) => const Divider(height: 1, indent: 20, endIndent: 20),
                          itemBuilder: (context, i) {
                            final s = list[i];
                            final active = widget.player.playing && widget.player.sermon?.id == s.id;
                            return ListTile(
                              contentPadding: const EdgeInsets.fromLTRB(20, 8, 8, 8),
                              title: Text(s.title,
                                  maxLines: 2,
                                  overflow: TextOverflow.ellipsis,
                                  style: TextStyle(
                                      fontSize: 18,
                                      fontWeight: FontWeight.w600,
                                      color: active ? scheme.primary : null)),
                              subtitle: Padding(
                                padding: const EdgeInsets.only(top: 4),
                                child: Text('${s.pages.length} sayfa, yaklaşık ${minutes(s.estimate)}',
                                    style: const TextStyle(fontSize: 15)),
                              ),
                              trailing: IconButton(
                                  tooltip: 'Sil', icon: const Icon(Icons.delete_outline), onPressed: () => _delete(s)),
                              onTap: () => _open(s),
                            );
                          },
                        ),
                      ),
          ),
          Padding(
            padding: const EdgeInsets.fromLTRB(20, 12, 20, 16),
            child: Row(children: [
              Expanded(
                child: FilledButton(onPressed: _pickFile, child: const Text('Dosya seç')),
              ),
              const SizedBox(width: 12),
              Expanded(
                child: FilledButton.tonal(onPressed: _paste, child: const Text('Metin yapıştır')),
              ),
            ]),
          ),
        ]),
      ),
    );
  }
}
