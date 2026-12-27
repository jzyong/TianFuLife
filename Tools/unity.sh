#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
U="${UNITY_EDITOR:-/Applications/Unity/Hub/Editor/6000.6.7f1/Unity.app/Contents/MacOS/Unity}"
report="${DRIVE_REPORT_ROOT:-$PWD/Reports}"
mkdir -p "$report" Builds
op="${1:-Prepare}"
target=OSXUniversal
if [ "$op" = Windows ]; then target=Win64; fi
"$U" -batchmode -quit -projectPath "$PWD/Project" -buildTarget "$target" -executeMethod "DriveBuild.$op" -logFile "$report/$op.log"
