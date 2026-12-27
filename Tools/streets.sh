#!/bin/bash
# Rebuild and test the environment branch independently of other player builds.
set -euo pipefail
cd "$(dirname "$0")/.."
edition=${STREET_EDITION:-roam}
[[ "$edition" == streets || "$edition" == rivers || "$edition" == garden || "$edition" == quay || "$edition" == transfer || "$edition" == market || "$edition" == arbor || "$edition" == folio || "$edition" == crossing || "$edition" == sprout || "$edition" == isle || "$edition" == sky || "$edition" == hall || "$edition" == twins || "$edition" == stroll || "$edition" == terrace || "$edition" == peaks || "$edition" == bays || "$edition" == rise || "$edition" == roam ]] || exit 2
export DRIVE_BUILD_ROOT="$PWD/Builds/$edition"
export DRIVE_REPORT_ROOT="$PWD/Reports/$edition"
exe="$DRIVE_BUILD_ROOT/TianfuLife.app/Contents/MacOS/TianfuLife"
mkdir -p "$DRIVE_REPORT_ROOT/qhd" .cache/streets
run_player() {
    local destination=$1 width=$2 height=$3 log=$4
    if [[ ${FUNCTIONAL_ONLY:-0} != 1 ]] && pgrep -x 'TianfuLife' >/dev/null; then echo '已有游戏实例，未开始性能采样。'; return 2; fi
    "$exe" -screen-fullscreen 0 -screen-width "$width" -screen-height "$height" -logFile "$destination/$log" -audit "$destination" >".cache/streets/player-$height.log" 2>&1 &
    local pid=$!
    while kill -0 "$pid" 2>/dev/null;do
        ps -Ao pid=,rss=,comm= |awk -v game="$pid" -v age="$SECONDS" '/\/Contents\/MacOS\/TianfuLife$/ {n++; if($1==game)rss=$2} END{if(rss)print age","rss","n}'
        sleep 1
    done >"$destination/samples.csv"
    wait "$pid"
    grep -E '^AUDIT (moving|market |COMPLETE|residences|hexu True|.*False)' "$destination/$log"
    grep -q 'AUDIT COMPLETE' "$destination/$log"
}
case "${1:-all}" in
    all|test)
        if [[ ${1:-all} == all ]]; then bash Tools/unity.sh Mac; fi
        if pgrep -x "TianfuLife" >/dev/null && [[ ${FUNCTIONAL_ONLY:-0} != 1 ]]; then echo "已有游戏实例，未开始测试。"; exit 2; fi
        if [[ "$edition" == garden || "$edition" == quay || "$edition" == transfer || "$edition" == market || "$edition" == arbor || "$edition" == folio || "$edition" == crossing || "$edition" == sprout || "$edition" == isle || "$edition" == sky || "$edition" == hall || "$edition" == twins || "$edition" == stroll || "$edition" == terrace || "$edition" == peaks || "$edition" == bays || "$edition" == rise || "$edition" == roam ]]; then
            "$exe" -screen-fullscreen 0 -screen-width 960 -screen-height 540 -logFile "$DRIVE_REPORT_ROOT/handling.log" -handling >.cache/streets/handling.log 2>&1
            grep -q '^HANDLING COMPLETE' "$DRIVE_REPORT_ROOT/handling.log"
        fi
        if [[ "$edition" == rise || "$edition" == roam ]]; then
            mkdir -p "$DRIVE_REPORT_ROOT/final"
            "$exe" -screen-fullscreen 0 -screen-width 2560 -screen-height 1440 -logFile "$DRIVE_REPORT_ROOT/final/player.log" -district "$DRIVE_REPORT_ROOT/final" >.cache/streets/district.log 2>&1
            grep -q '^DISTRICT COMPLETE' "$DRIVE_REPORT_ROOT/final/player.log"
        fi
        if [[ "$edition" == roam ]]; then
            mkdir -p "$DRIVE_REPORT_ROOT/free"
            "$exe" -screen-fullscreen 0 -screen-width 2560 -screen-height 1440 -logFile "$DRIVE_REPORT_ROOT/free/player.log" -roam "$DRIVE_REPORT_ROOT/free" >.cache/streets/roam.log 2>&1
            grep -q '^ROAM COMPLETE' "$DRIVE_REPORT_ROOT/free/player.log"
        fi
        run_player "$DRIVE_REPORT_ROOT" 1920 1080 play.log
        run_player "$DRIVE_REPORT_ROOT/qhd" 2560 1440 player.log
        ;;
    qhd) run_player "$DRIVE_REPORT_ROOT/qhd" 2560 1440 player.log; exit ;;
    endurance)
        PLAYER="$exe" bash Tools/endurance.sh "${2:-360}" "${edition}Run"
        python3 - "${edition}Run" <<'PYTHON'
import sys
sys.path.insert(0,'Tools')
from endurance_report import read_run
run=read_run(sys.argv[1])
print('1440p isolated process check OK',run['summary'])
PYTHON
        exit ;;
    package) ;;
    *) echo 'usage: bash Tools/streets.sh [all|test|qhd|endurance [seconds]|package]' >&2;exit 2 ;;
esac
bash Tools/unity.sh Windows
bash Tools/package.sh "$edition"
shasum -a 256 -c "$DRIVE_REPORT_ROOT/SHA256SUMS"
python3 Tools/check.py "$edition" |tee "$DRIVE_REPORT_ROOT/verified.log"
