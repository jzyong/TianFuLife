#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
export DRIVE_BUILD_ROOT="$PWD/Builds/pigment" DRIVE_REPORT_ROOT="$PWD/Reports/pigment"
py="${PYTHON:-$PWD/.cache/env/bin/python}"
if [[ ! -x $py ]]; then py=python3; fi
case "${1:-test}" in
    Mac|Windows) bash Tools/unity.sh "$1" ;;
    test)
        exe="$DRIVE_BUILD_ROOT/TianfuLife.app/Contents/MacOS/TianfuLife"
        for test in pigment trips district driveplus handling roam orchard; do
            out="$DRIVE_REPORT_ROOT/$test"
            if [[ $test == pigment ]]; then out="$DRIVE_REPORT_ROOT/joint"; fi
            mkdir -p "$out"
            "$exe" -screen-fullscreen 0 -screen-width 2560 -screen-height 1440 \
                -logFile "$out/player.log" "-$test" "$out"
        done
        "$py" Tools/pigment_check.py | tee "$DRIVE_REPORT_ROOT/verified.log" ;;
    package) "$py" Tools/pigment_check.py && bash Tools/package.sh pigment ;;
    clip) bash Tools/pigment_clip.sh ;;
    *) echo "Usage: $0 [Mac|Windows|test|package|clip]" >&2; exit 2 ;;
esac
