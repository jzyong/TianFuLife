#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
case "${1:-v8}" in
    v8) source_dir=Builds; outdir=Builds/v8; report=Reports ;;
    drive9) source_dir=Builds/drive9; outdir=$source_dir; report=Reports/drive9 ;;
    streets|rivers|garden|quay|transfer|market|arbor|folio|crossing|sprout|isle|sky|hall|twins|stroll|terrace|peaks|bays|rise|roam|orchard|pigment|academy|crosswalk|reed|fubin|peakview|ginkgo|crown|localplay|park60|tide|cedar) source_dir=Builds/$1; outdir=$source_dir; report=Reports/$1 ;;
    *) echo "usage: $0 [v8|drive9|streets|rivers|garden|quay|transfer|market|arbor|folio|crossing|sprout|isle|sky|hall|twins|stroll|terrace|peaks|bays|rise|roam|orchard|pigment|academy|crosswalk|reed|fubin|peakview|ginkgo|crown|localplay|park60|tide|cedar]" >&2; exit 2 ;;
esac
mkdir -p "$outdir"
stage="$(mktemp -d "$PWD/$outdir/.staging.XXXXXX")"
trap 'rm -rf -- "$stage"' EXIT
for platform in Mac Windows; do
    out="$stage/TianfuLife-$platform"
    mkdir -p "$out/MapData"
    cp NOTICE.md OFL.txt README.md "$out/"
    if [[ $report == Reports/drive9 ]]; then cp "$report/试驾说明.md" "$out/SUV.md"; fi
    cp Project/Assets/Resources/{BookWalk,Campus,Lakeside,Districts,Footprints,Parking,Rails,Roads,TrafficSignals,Urban}.txt "$out/MapData/"
    # Each release inherits earlier guides and map datasets.
    include_guide() {
        local folder="$report"
        if [[ $folder == Reports/cedar && $1 != CEDAR ]]; then folder=Reports/tide; fi
        if [[ $folder == Reports/tide && $1 != TIDE ]]; then folder=Reports/park60; fi
        if [[ $folder == Reports/park60 && $1 != PARK60 ]]; then folder=Reports/localplay; fi
        if [[ $folder == Reports/localplay && $1 != LOCALPLAY ]]; then folder=Reports/crown; fi
        if [[ $folder == Reports/crown && $1 != CROWN ]]; then folder=Reports/ginkgo; fi
        if [[ $folder == Reports/ginkgo && $1 != GINKGO ]]; then folder=Reports/peakview; fi
        if [[ $folder == Reports/peakview && $1 != PEAKVIEW ]]; then folder=Reports/fubin; fi
        if [[ $folder == Reports/fubin && $1 != FUBIN ]]; then folder=Reports/reed; fi
        if [[ $folder == Reports/reed && $1 != REED ]]; then folder=Reports/crosswalk; fi
        if [[ $folder == Reports/crosswalk && $1 != CROSSWALK ]]; then folder=Reports/academy; fi
        if [[ $folder == Reports/academy && $1 != ACADEMY ]]; then folder=Reports/pigment; fi
        if [[ $folder == Reports/pigment && $1 != PIGMENT ]]; then folder=Reports/orchard; fi
        cp "$folder/$1.md" "$out/"
        if [[ -n ${2:-} ]]; then cp "Project/Assets/Resources/$2.txt" "$out/MapData/"; fi
    }
    # Guides are cumulative. Stop at the requested release so a later
    # addition never changes the files bundled for an older build.
    if [[ $report != Reports && $report != Reports/drive9 ]]; then
        while read -r edition guide dataset; do
            include_guide "$guide" "$dataset"
            if [[ $edition == bays ]]; then cp Project/Assets/Resources/WanWalks.txt "$out/MapData/"; fi
            if [[ $report == "Reports/$edition" ]]; then break; fi
        done <<'GUIDES'
streets STREETS Hexu
rivers RIVERS Jinjiang
garden GARDEN GlobalCentre
quay QUAY
transfer TRANSFER Wanan
market MARKET Market
arbor ARBOR RoadRules
folio FOLIO
crossing CROSSING
sprout SPROUT
isle ISLE Furong
sky SKY Skyline
hall HALL
twins TWINS
stroll STROLL
terrace TERRACE
peaks PEAKS Outskirts
bays BAYS WanHomes
rise RISE
roam ROAM
orchard ORCHARD
pigment PIGMENT
academy ACADEMY
crosswalk CROSSWALK
reed REED
fubin FUBIN Fubin
peakview PEAKVIEW Century
ginkgo GINKGO
crown CROWN
localplay LOCALPLAY
park60 PARK60
tide TIDE
cedar CEDAR
GUIDES
    fi
    if [ "$platform" = Mac ]; then
        ditto "$source_dir/TianfuLife.app" "$out/TianfuLife.app"
        codesign --verify --deep --strict "$out/TianfuLife.app"
        ditto -c -k --sequesterRsrc --keepParent "$out" "$out.zip"
    else
        for entry in "$source_dir"/Windows/*; do
            case $entry in *BackUpThisFolder*|*BurstDebugInformation*) continue;; esac
            ditto "$entry" "$out/$(basename "$entry")"
        done
        ditto -c -k --norsrc --keepParent "$out" "$out.zip"
    fi
    unzip -tq "$out.zip"
done
mv "$stage"/TianfuLife-*.zip "$outdir"/
shasum -a 256 "$outdir"/TianfuLife-*.zip >"$report/SHA256SUMS"
