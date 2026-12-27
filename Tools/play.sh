#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
mkdir -p Reports
build_root="${DRIVE_BUILD_ROOT:-$PWD/Builds}"
exe="${PLAYER:-$build_root/TianfuLife.app/Contents/MacOS/TianfuLife}"
"$exe" -screen-fullscreen 0 -screen-width "${WIDTH:-1920}" -screen-height "${HEIGHT:-1080}" -logFile "$PWD/Reports/play.log" -audit "$PWD/Reports"
