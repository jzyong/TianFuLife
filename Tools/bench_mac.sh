#!/bin/bash
# Re-run the exact shipping player. Detect concurrent games without changing
# their state. Keep contaminated measurements separate from the single-player logs.
set -euo pipefail
cd "$(dirname "$0")/.."
mkdir -p .cache Reports
build_root="${DRIVE_BUILD_ROOT:-$PWD/Builds}"
exe="${PLAYER:-$build_root/TianfuLife.app/Contents/MacOS/TianfuLife}"
if [ ! -x "$exe" ]; then echo "找不到可执行文件 $exe" >&2; exit 1; fi
others(){
    ps -Ao pid=,comm= | awk -v own="${1:-0}" '$1!=own && /\/Contents\/MacOS\/TianfuLife$/ {print $1}'
}
if [ -n "$(others)" ]; then echo '检测到已有游戏实例，本次不启动并行测试。' >&2; exit 2; fi
run_bench(){
    local scratch label pid overlapped
    label="$1"
    scratch="$(mktemp -d "$PWD/.cache/measurement.XXXXXX")"
    "$exe" -screen-fullscreen 0 -screen-width "$2" -screen-height "$3" -logFile "$scratch/player.log" -audit "$scratch" >"$scratch/console.txt" 2>&1 &
    pid=$!
    overlapped=0
    while kill -0 "$pid" 2>/dev/null; do
        if [ -n "$(others "$pid")" ]; then overlapped=1; fi
        sleep 1
    done
    wait "$pid"
    grep 'AUDIT COMPLETE' "$scratch/player.log"
    grep "AUDIT moving ${2}x${3} frames 380" "$scratch/player.log"
    if [ "$overlapped" = 1 ]; then echo "测试中出现另一个游戏实例，日志保留在 $scratch" >&2; return 2; fi
    cp "$scratch/player.log" "Reports/solo-$label.log"
}
run_bench qhd 2560 1440
if [ "${1:-both}" != qhd ]; then run_bench play 1920 1080; fi
