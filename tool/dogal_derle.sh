#!/bin/sh
# docs/dogal/ses-dogal.js dosyasını üretir.
# Kullanım: tool/dogal_derle.sh <ZONOS3-Mini klonu> <vite kurulu klasör>
set -e
kok=$(cd "$(dirname "$0")/.." && pwd)
cat > "$2/dogal.config.mjs" <<S
export default {
  configFile: false, root: '$kok/tool', logLevel: 'warn',
  resolve: { alias: { zonos: '$1/servers/web/src' } },
  build: { outDir: '$kok/docs/dogal', emptyOutDir: false, copyPublicDir: false, target: 'es2022',
    rollupOptions: { input: '$kok/tool/dogal_ses.ts', output: { format: 'es', entryFileNames: 'ses-dogal.js', inlineDynamicImports: true } } },
};
S
"$2/node_modules/.bin/vite" build --config "$2/dogal.config.mjs"
cp "$1/LICENSE" "$kok/docs/dogal/LICENSE"
