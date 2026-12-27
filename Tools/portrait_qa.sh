#!/bin/bash
# Run read-only structural checks against both sources and fresh FBX imports.
set -eu
cd "$(dirname "$0")/.."
p="${1:-$PWD}"
out="${2:-$PWD/Reports/Portrait26/qa}"
mkdir -p "$out"
for n in Lin Xiao LinWalk XiaoWalk; do
  run=(python3 .agents/skills/blender-core/scripts/run_in_blender.py --blend "$p/ArtSource/$n.blend" --require-pass)
  "${run[@]}" .agents/skills/aaa-character-qa/scripts/check_tianfulife.py > "$out/$n.json"
  "${run[@]}" --tool check_export -- --file "$p/Project/Assets/Resources/Models/$n.fbx" --require skin morphs materials --names Face Cornea Head FarHead FarFace FarGarment SeatRig > "$out/$n-fbx.json"
  echo "$n OK"
done
