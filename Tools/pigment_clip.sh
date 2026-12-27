#!/bin/bash
# Encode the raw RGB readbacks at a slower cadence, without synthetic frames.
set -euo pipefail
cd "$(dirname "$0")/.."
ff="${FFMPEG:-ffmpeg}"
dir=Reports/pigment
in=(-f rawvideo -pixel_format rgb24 -video_size 896x216 -framerate 24)
tmp="$(mktemp -d "$PWD/.cache/lanes.XXXXXX")"
trap 'rm -rf -- "$tmp"' EXIT
for id in tianfu2 dingan2 tianfu0 dingan0; do
    case "$id" in
        tianfu*) road=天府大道北段 ;;
        dingan*) road=定安路 ;;
    esac
    case "$id" in
        *2) quality=高画质 ;;
        *0) quality=流畅 ;;
    esac
    title="drawtext=fontfile=.cache/Noto.ttf:fontsize=26:fontcolor=white:x=20"
    "$ff" -hide_banner -loglevel error -y "${in[@]}" -i "$dir/before/$id.rgb" "${in[@]}" -i "$dir/joint/$id.rgb" -filter_complex \
      "[0:v]vflip,scale=1792:432:flags=neighbor,pad=1792:492:0:60:color=0x13292c,$title:y=17:text='旧版    /    $road    ·    $quality'[old];[1:v]vflip,scale=1792:432:flags=neighbor,pad=1792:492:0:60:color=0x193a32,$title:y=17:text='新版    /    $road    ·    $quality'[new];[old][new]vstack=inputs=2" \
      -an -pix_fmt yuv420p -c:v libx264 -crf 13 -preset veryfast "$tmp/$id.mp4"
    echo "file '$id.mp4'" >>"$tmp/list"
done
"$ff" -loglevel error -y -f concat -safe 0 -i "$tmp/list" -c copy -movflags +faststart "$dir/lanes.mp4"
