#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
test -x Builds/TianfuLife.app/Contents/MacOS/TianfuLife
test -f Builds/Windows/TianfuLife.exe
stage="$(mktemp -d "$PWD/Builds/.staging.XXXXXX")"
trap 'rm -rf -- "$stage"' EXIT
for platform in Mac Windows; do
    out="$stage/TianfuLife-$platform"
    mkdir -p "$out/MapData" "$out/Reports/roam"
    cp NOTICE.md LICENSE OFL.txt README.md "$out/"
    cp Reports/roam/*.md "$out/Reports/roam/"
    cp Project/Assets/Resources/{BookWalk,Campus,Lakeside,Districts,Footprints,Parking,Rails,Roads,Urban,Hexu,Jinjiang,GlobalCentre,Wanan,Market,RoadRules,Furong,Skyline,Outskirts,WanHomes,WanWalks}.txt "$out/MapData/"
    if [[ "$platform" = Mac ]]; then
        ditto Builds/TianfuLife.app "$out/TianfuLife.app"
        codesign --verify --deep --strict "$out/TianfuLife.app"
    else
        for entry in Builds/Windows/*; do
            case $entry in *BackUpThisFolder*|*BurstDebugInformation*|*.pdb) continue;; esac
            ditto "$entry" "$out/$(basename "$entry")"
        done
    fi
    ditto -c -k --norsrc --keepParent "$out" "$out.zip"
    unzip -tq "$out.zip"
done
mv "$stage"/TianfuLife-*.zip Builds/
(cd Builds && shasum -a 256 TianfuLife-{Mac,Windows}.zip > SHA256SUMS)
