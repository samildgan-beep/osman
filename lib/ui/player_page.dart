import 'package:material_ui/material_ui.dart';

import '../sermon.dart';
import '../sermon_player.dart';
import '../text/sermon_text.dart';
import 'format.dart';

class PlayerPage extends StatefulWidget {
  const PlayerPage({super.key, required this.sermon, required this.player});
  final Sermon sermon;
  final SermonPlayer player;

  @override
  State<PlayerPage> createState() => _PlayerPageState();
}

class _PlayerPageState extends State<PlayerPage> {
  final _currentKey = GlobalKey();
  final _scroll = ScrollController();
  (int, int)? _shown;

  SermonPlayer get _player => widget.player;

  @override
  void initState() {
    super.initState();
    _player.addListener(_follow);
    WidgetsBinding.instance.addPostFrameCallback((_) => _player.open(widget.sermon));
  }

  @override
  void dispose() {
    _player.removeListener(_follow);
    _scroll.dispose();
    super.dispose();
  }

  /// Okunan paragrafı ekranda tutar.
  void _follow() {
    if (_player.sermon?.id != widget.sermon.id) return;
    final now = (_player.page, _player.paragraph);
    if (now == _shown) return;
    final pageChanged = _shown?.$1 != now.$1;
    _shown = now;
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (!mounted) return;
      if (pageChanged && _scroll.hasClients) _scroll.jumpTo(0);
      final c = _currentKey.currentContext;
      if (c != null && (now.$2 > 0 || !pageChanged)) {
        Scrollable.ensureVisible(c, alignment: 0.25, duration: const Duration(milliseconds: 300));
      }
    });
  }

  @override
  Widget build(BuildContext context) => ListenableBuilder(
        listenable: _player,
        builder: (context, _) {
          final s = widget.sermon;
          final ready = _player.sermon?.id == s.id;
          final page = ready ? _player.page : s.lastPage;
          final paragraph = ready ? _player.paragraph : s.lastParagraph;
          final scheme = Theme.of(context).colorScheme;
          return Scaffold(
            appBar: AppBar(
              title: Text(s.title, style: const TextStyle(fontSize: 19, fontWeight: FontWeight.w600)),
            ),
            body: SafeArea(
              child: Column(children: [
                Text('Vaaz üslubuyla yaklaşık ${minutes(s.estimate)}',
                    style: TextStyle(fontSize: 16, color: scheme.onSurfaceVariant)),
                const SizedBox(height: 12),
                _Pages(count: s.pages.length, current: page, onTap: _player.playPage),
                const SizedBox(height: 8),
                Expanded(
                  child: SingleChildScrollView(
                    controller: _scroll,
                    padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
                    child: Column(crossAxisAlignment: CrossAxisAlignment.stretch, children: [
                      Padding(
                        padding: const EdgeInsets.fromLTRB(12, 0, 12, 4),
                        child: Text('${page + 1}. sayfa, yaklaşık ${minutes(s.pageEstimates[page])}',
                            style: TextStyle(fontSize: 14, color: scheme.onSurfaceVariant)),
                      ),
                      for (var i = 0; i < s.pages[page].length; i++)
                        _Paragraph(
                          key: i == paragraph ? _currentKey : null,
                          text: s.pages[page][i],
                          active: i == paragraph,
                          onTap: () => _player.playFrom(page, i),
                        ),
                    ]),
                  ),
                ),
                if (_player.error case final e?)
                  Padding(
                    padding: const EdgeInsets.fromLTRB(20, 8, 20, 0),
                    child: Text(e, textAlign: TextAlign.center, style: TextStyle(color: scheme.error)),
                  ),
                LinearProgressIndicator(value: ready ? _player.progress : 0, minHeight: 3),
                const SizedBox(height: 14),
                _Speeds(value: _player.speed, onChanged: _player.setSpeed),
                const SizedBox(height: 10),
                Row(mainAxisAlignment: MainAxisAlignment.center, children: [
                  IconButton(
                    tooltip: 'Önceki sayfa',
                    iconSize: 38,
                    icon: const Icon(Icons.skip_previous_rounded),
                    onPressed: page > 0 ? () => _player.playPage(page - 1) : null,
                  ),
                  const SizedBox(width: 22),
                  SizedBox.square(
                    dimension: 76,
                    child: IconButton.filled(
                      tooltip: _player.playing ? 'Duraklat' : 'Oynat',
                      iconSize: 44,
                      onPressed: ready ? _player.toggle : null,
                      icon: _player.preparing
                          ? SizedBox.square(
                              dimension: 30,
                              child: CircularProgressIndicator(strokeWidth: 3, color: scheme.onPrimary))
                          : Icon(_player.playing ? Icons.pause_rounded : Icons.play_arrow_rounded),
                    ),
                  ),
                  const SizedBox(width: 22),
                  IconButton(
                    tooltip: 'Sonraki sayfa',
                    iconSize: 38,
                    icon: const Icon(Icons.skip_next_rounded),
                    onPressed: page < s.pages.length - 1 ? () => _player.playPage(page + 1) : null,
                  ),
                ]),
                const SizedBox(height: 14),
              ]),
            ),
          );
        },
      );
}

class _Pages extends StatelessWidget {
  const _Pages({required this.count, required this.current, required this.onTap});
  final int count, current;
  final ValueChanged<int> onTap;

  @override
  Widget build(BuildContext context) => SizedBox(
        height: 48,
        child: Center(
          child: ListView.separated(
            shrinkWrap: true,
            scrollDirection: Axis.horizontal,
            padding: const EdgeInsets.symmetric(horizontal: 20),
            itemCount: count,
            separatorBuilder: (_, _) => const SizedBox(width: 8),
            itemBuilder: (_, i) => _Choice(
                label: '${i + 1}',
                semantics: '${i + 1}. sayfadan başlat',
                selected: i == current,
                onTap: () => onTap(i)),
          ),
        ),
      );
}

class _Speeds extends StatelessWidget {
  const _Speeds({required this.value, required this.onChanged});
  final double value;
  final ValueChanged<double> onChanged;

  @override
  Widget build(BuildContext context) => Padding(
        padding: const EdgeInsets.symmetric(horizontal: 20),
        child: Row(children: [
          for (final v in kSpeeds)
            Expanded(
              child: Padding(
                padding: const EdgeInsets.symmetric(horizontal: 3),
                child: _Choice(
                    label: speedLabel(v),
                    semantics: 'Hız ${speedLabel(v)}',
                    selected: v == value,
                    onTap: () => onChanged(v)),
              ),
            ),
        ]),
      );
}

class _Choice extends StatelessWidget {
  const _Choice({required this.label, required this.semantics, required this.selected, required this.onTap});
  final String label, semantics;
  final bool selected;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    return Semantics(
      button: true,
      selected: selected,
      label: semantics,
      excludeSemantics: true,
      child: Material(
        color: selected ? scheme.primary : scheme.surfaceContainerHighest,
        borderRadius: BorderRadius.circular(12),
        child: InkWell(
          borderRadius: BorderRadius.circular(12),
          onTap: onTap,
          child: Container(
            constraints: const BoxConstraints(minWidth: 48, minHeight: 48),
            alignment: Alignment.center,
            child: Text(label,
                maxLines: 1,
                style: TextStyle(
                    fontSize: 16,
                    fontWeight: FontWeight.w600,
                    color: selected ? scheme.onPrimary : scheme.onSurface)),
          ),
        ),
      ),
    );
  }
}

class _Paragraph extends StatelessWidget {
  const _Paragraph({super.key, required this.text, required this.active, required this.onTap});
  final String text;
  final bool active;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final arabic = isMostlyArabic(text);
    final scheme = Theme.of(context).colorScheme;
    return Material(
      color: active ? scheme.primaryContainer : Colors.transparent,
      borderRadius: BorderRadius.circular(12),
      child: InkWell(
        borderRadius: BorderRadius.circular(12),
        onTap: onTap,
        child: Padding(
          padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 10),
          child: Text(text,
              textDirection: arabic ? TextDirection.rtl : TextDirection.ltr,
              textAlign: TextAlign.start,
              style: TextStyle(
                  fontSize: arabic ? 23 : 18,
                  height: arabic ? 1.9 : 1.55,
                  color: active ? scheme.onPrimaryContainer : scheme.onSurface)),
        ),
      ),
    );
  }
}
