String minutes(Duration d) {
  if (d.inSeconds < 60) return '1 dk\'dan az';
  final m = (d.inSeconds / 60).round();
  if (m < 60) return '$m dk';
  return m % 60 == 0 ? '${m ~/ 60} sa' : '${m ~/ 60} sa ${m % 60} dk';
}

String speedLabel(double v) => '${v.toString().replaceAll(RegExp(r'\.0$'), '').replaceAll('.', ',')}×';
