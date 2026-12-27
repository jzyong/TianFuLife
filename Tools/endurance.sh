#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
mkdir -p Reports .cache
build_root="${DRIVE_BUILD_ROOT:-$PWD/Builds}"
exe="${PLAYER:-$build_root/TianfuLife.app/Contents/MacOS/TianfuLife}"
length="${1:-360}"
name="${2:-repeat}"
[[ "$name" =~ ^[a-zA-Z0-9_-]+$ && "$length" =~ ^[1-9][0-9]{1,3}$ ]] || exit 1
if (( length < 30 || length > 3600 )); then echo "持续测试支持 30 至 3600 秒。" >&2; exit 1; fi
[[ -x "$exe" ]] || { echo "找不到程序 $exe" >&2; exit 1; }
if pgrep -x "TianfuLife" >/dev/null; then echo '已有游戏在运行，跳过并行测试。'; exit 2; fi
log="$PWD/Reports/$name.log"
stats="$PWD/Reports/$name.csv"
"$exe" -screen-fullscreen 0 -screen-width 2560 -screen-height 1440 -logFile "$log" -endurance "$length" >".cache/$name.out" 2>&1 &
pid=$!
echo "seconds,rssKiB,games" >"$stats"
start=$SECONDS
while kill -0 "$pid" 2>/dev/null;do
    ps -Ao pid=,rss=,comm= |awk -v game="$pid" -v age="$((SECONDS-start))" '/\/Contents\/MacOS\/TianfuLife$/ {n++; if($1==game)rss=$2} END {if(rss)print age","rss","n}'
    sleep 2
done >>"$stats"
wait "$pid"
awk -F, 'NR>1 && $3!=1 {exit 2} END{if(NR<2)exit 1}' "$stats" || { echo "实例数异常，请检查 $stats" >&2; exit 2; }
grep '^SOAK complete' "$log"
