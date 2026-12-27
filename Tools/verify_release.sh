#!/bin/bash
# Verify the shipped archive with the same opt-in gameplay audit used in the editor build.
set -euo pipefail
cd "$(dirname "$0")/.."
mkdir -p .cache Reports
if pgrep -x "TianfuLife" >/dev/null; then echo "已有游戏正在运行，未启动包复测。" >&2; exit 2; fi
shasum -a 256 -c Reports/SHA256SUMS
scratch="$(mktemp -d "$PWD/.cache/verify.XXXXXX")"
trap 'rm -rf -- "$scratch"' EXIT
ditto -x -k Builds/v8/TianfuLife-Mac.zip "$scratch"
app="$scratch/TianfuLife-Mac/TianfuLife.app"
codesign --verify --deep --strict "$app"
"$app/Contents/MacOS/TianfuLife" -screen-fullscreen 0 -screen-width 2560 -screen-height 1440 \
    -logFile "$scratch/package.log" -audit "$scratch/Audit" >"$scratch/stdout.txt" 2>&1 &
pid=$!
overlap=0
while kill -0 "$pid" 2>/dev/null; do
    if ps -Ao pid=,comm= | awk -v own="$pid" '$1!=own && /\/Contents\/MacOS\/TianfuLife$/ {found=1} END {exit !found}'; then
        overlap=1
    fi
    sleep 2
done
wait "$pid"
if (( overlap )); then echo "有其他游戏实例，本次数据未写入报告。" >&2; exit 2; fi
grep '^AUDIT COMPLETE' "$scratch/package.log"
grep '^AUDIT moving 2560x1440 ' "$scratch/package.log"
cp "$scratch/package.log" Reports/package-play.log
if [ -f Reports/endurance.log ]; then python3 Tools/endurance_report.py --timeline; fi
python3 Tools/check.py | tee Reports/check.log
