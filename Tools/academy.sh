#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
edition="${2:-crosswalk}"
case "$edition" in academy|crosswalk|reed|fubin|peakview|ginkgo|crown) ;; *) exit 2 ;; esac
export DRIVE_BUILD_ROOT="$PWD/Builds/$edition" DRIVE_REPORT_ROOT="$PWD/Reports/$edition"
case "${1:-test}" in
    Mac|Windows) bash Tools/unity.sh "$1" ;;
    test)
        exe="$DRIVE_BUILD_ROOT/TianfuLife.app/Contents/MacOS/TianfuLife"
        scenes=(academy district roam trips)
        if [[ $edition != academy ]]; then scenes+=(handling driveplus orchard); fi
        if [[ $edition == reed || $edition == fubin || $edition == peakview || $edition == ginkgo || $edition == crown ]]; then scenes=(reed river twins "${scenes[@]}"); fi
        if [[ $edition == fubin || $edition == peakview || $edition == ginkgo || $edition == crown ]]; then scenes=(fubin "${scenes[@]}"); fi
        if [[ $edition == peakview || $edition == ginkgo || $edition == crown ]]; then scenes=(peakview sky "${scenes[@]}"); fi
        if [[ $edition == ginkgo || $edition == crown ]]; then scenes=(ginkgo "${scenes[@]}"); fi
        if [[ $edition == crown ]]; then scenes=(crown "${scenes[@]}"); fi
        for scene in "${scenes[@]}"; do
            out="$DRIVE_REPORT_ROOT/$scene"
            mkdir -p "$out"
            "$exe" -screen-fullscreen 0 -screen-width 2560 -screen-height 1440 \
                -logFile "$out/player.log" "-$scene" "$out"
        done
        python3 Tools/academy_check.py "$edition" | tee "$DRIVE_REPORT_ROOT/verified.log" ;;
    package) python3 Tools/academy_check.py "$edition" && bash Tools/package.sh "$edition" ;;
    *) echo "Usage: $0 [Mac|Windows|test|package] [crown|ginkgo|peakview|fubin|reed|crosswalk|academy]" >&2; exit 2 ;;
esac
