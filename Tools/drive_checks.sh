#!/bin/bash
# Run functional coverage in a separate output directory; never touch a live game.
set -eu
cd "$(dirname "$0")/.."
exe="${PLAYER:-$PWD/Builds/driveplus/TianfuLife.app/Contents/MacOS/TianfuLife}"
root="${DRIVE_REPORT_ROOT:-$PWD/Reports/driveplus}"
mkdir -p "$root"
fail=0
for check in "${@:-driveplus}"; do
    out="$root/$check"
    mkdir -p "$out"
    options=("-$check")
    case "$check" in
      driveplus|roam|trips|audit|crossing|arbor) options+=("$out");;
      handling|contacts|routes) ;;
      *) echo "Unknown check $check"; exit 2;;
    esac
    if ! "$exe" -screen-fullscreen 0 -screen-width "${WIDTH:-1920}" -screen-height "${HEIGHT:-1080}" -logFile "$out/player.log" "${options[@]}" >"$out/console.log" 2>&1; then fail=1; fi
    grep -E '^(PLUS|TRIP pass|HANDLING return|ROAM |AUDIT arrival|ROUTE stalled|.*Exception:|AUDIT .* False)' "$out/player.log" || true
    if grep -Eq '^(PLUS .* False|AUDIT (arrival |WanAn |B1 )?[^ ]+ False|ROAM .* False|HANDLING (return|reroute|transfer|WanAn|scrape).* False|ROUTE stalled|[[:alnum:].]+Exception:)' "$out/player.log"; then fail=1; fi
    case "$check" in
      driveplus) grep -q '^PLUS COMPLETE failures=0' "$out/player.log" || fail=1;;
      handling) grep -q '^HANDLING COMPLETE' "$out/player.log" || fail=1;;
      roam) grep -q '^ROAM COMPLETE' "$out/player.log" || fail=1;;
      contacts|audit) grep -q '^AUDIT COMPLETE' "$out/player.log" || fail=1;;
      routes) [[ $(grep -c '^AUDIT arrival .* True ' "$out/player.log") -eq 11 ]] || fail=1;;
    esac
done
exit "$fail"
