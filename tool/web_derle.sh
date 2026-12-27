#!/usr/bin/env bash
# Metin işleme kodunu web sitesi için JavaScript'e çevirir.
set -euo pipefail
cd "$(dirname "$0")/.."
dart compile js -O2 --no-source-maps -o docs/metin.js lib/web/metin.dart
rm -f docs/metin.js.deps
