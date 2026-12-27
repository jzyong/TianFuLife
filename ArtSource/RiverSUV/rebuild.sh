#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
b="${BLENDER:-/Applications/Blender.app/Contents/MacOS/Blender}"
mkdir -p game
"$b" -b --factory-startup --python-exit-code 1 -P source/make.py
for pass in uv game; do "$b" -b --factory-startup SUV.blend --python-exit-code 1 -P "source/$pass.py"; done
for level in 1 2; do
    if [ "$level" = 1 ]; then ratio=0.41; err=0.0025; else ratio=0.185; err=0.0031; fi
    npm exec --yes --package=gltfpack@1.3.0 -- gltfpack -i game/SUV_LOD0.glb -o "game/SUV_LOD$level.glb" -si "$ratio" -se "$err" -sp -kn -noq -v
done
