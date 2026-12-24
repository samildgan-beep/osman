#!/bin/bash
# ./look.sh ad ad ...  Ağları yeniden döker ve görüntüleri paralel çizer (out/all.png).
cd "$(dirname "$0")" && (cd ../CoreTests && dotnet build -v q 2>&1 | grep -E "error" | sort -u; dotnet run --no-build -- dump ../Preview/out) && npm run -s build && { n=0; for v in "$@"; do node shot.js "$v" & n=$((n+1)); [ $((n % 4)) = 0 ] && wait; done; wait; python3 sheet.py "$@"; }
