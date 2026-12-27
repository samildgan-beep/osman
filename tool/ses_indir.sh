#!/usr/bin/env bash
# Ses modelini (Supertonic 3, ~145 MB) assets/voice/ altına indirir.
# Derlemeden önce bir kez çalıştırın.
set -euo pipefail
cd "$(dirname "$0")/../assets/voice"
URL=https://huggingface.co/csukuangfj2/sherpa-onnx-supertonic-3-tts-int8-2026-05-11/resolve/cca5a0e6c96e1d2c720986bf7e75fcc81dee3ae4
sha256sum --status -c SHA256SUMS 2>/dev/null && { echo "Ses modeli hazır."; exit 0; }
while read -r _ f; do curl -fL --retry 3 -sS -o "$f" "$URL/$f"; done < SHA256SUMS
if command -v sha256sum >/dev/null; then sha256sum -c SHA256SUMS; else shasum -a 256 -c SHA256SUMS; fi
