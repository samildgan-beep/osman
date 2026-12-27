import 'package:material_ui/material_ui.dart';

ThemeData appTheme(Brightness b) {
  final scheme = ColorScheme.fromSeed(seedColor: const Color(0xFF14584C), brightness: b);
  const button = ButtonStyle(
    minimumSize: WidgetStatePropertyAll(Size.fromHeight(54)),
    textStyle: WidgetStatePropertyAll(TextStyle(fontSize: 17, fontWeight: FontWeight.w600)),
  );
  return ThemeData(
    colorScheme: scheme,
    appBarTheme: const AppBarTheme(centerTitle: true, scrolledUnderElevation: 0),
    filledButtonTheme: const FilledButtonThemeData(style: button),
  );
}
