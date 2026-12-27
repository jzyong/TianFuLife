#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
player="$PWD/Builds/TianfuLife.app/Contents/MacOS/TianfuLife"
test -x "$player"
for suite in roam driveplus handling district; do
    dest="$PWD/Reports/test/$suite"
    mkdir -p "$dest"
    echo "Running $suite"
    "$player" -screen-fullscreen 0 -screen-width 1280 -screen-height 720 \
        -logFile "$dest/player.log" "-$suite" "$dest" >"$dest/stdout.log" 2>&1
    grep 'COMPLETE' "$dest/player.log"
done
python3 Tools/check.py --logs
