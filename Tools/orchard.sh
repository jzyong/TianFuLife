#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
export DRIVE_BUILD_ROOT="$PWD/Builds/orchard" DRIVE_REPORT_ROOT="$PWD/Reports/orchard"
case "${1:-test}" in
    Mac|Windows) bash Tools/unity.sh "$1" ;;
    test)
        exe="$DRIVE_BUILD_ROOT/TianfuLife.app/Contents/MacOS/TianfuLife"
        for test in orchard market roam handling driveplus trips; do
            dir="$DRIVE_REPORT_ROOT/final/$test"
            mkdir -p "$dir"
            "$exe" -screen-fullscreen 0 -screen-width 2560 -screen-height 1440 \
                -logFile "$dir/player.log" "-$test" "$dir"
        done
        python3 Tools/check_orchard.py ;;
    package) python3 Tools/check_orchard.py && bash Tools/package.sh orchard ;;
    *) echo "Usage: $0 [Mac|Windows|test|package]" >&2; exit 2 ;;
esac
