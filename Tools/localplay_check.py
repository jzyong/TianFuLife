"""Check a local multiplayer replay and its actual night driving captures."""
import argparse
import re
from pathlib import Path
from PIL import Image, ImageStat

EXPECTED = {
    "night beams", "takeoff", "return", "lobby", "four seats",
    "independent movement", "personal menu", "no multiplayer flight",
    "disconnected", "rebind", "drive", "gather park",
    "ride 0", "ride 1", "ride 2", "ride 3", "pet", "hunt", "run", "run finish",
    "invite sent", "invite reply", "isolated", "skip denied", "lap finish",
    "finish cannot repeat", "withdraw", "resume", "sprint", "sprint finish",
    "cross town", "reunite", "different devices", "single restored", "mixed 2", "mixed 3",
}


def check_drive(log):
    content = log.read_text(errors="replace")
    for marker in ("HANDLING COMPLETE", "WanAn parked True", "transfer red True green True",
                   "reroute True recover True", "return 17093 out True B1 True shifts 2 inner True",
                   "return 17095 out True B1 True shifts 2 inner True"):
        if marker not in content:
            raise SystemExit(f"{log}: missing {marker}")
    if re.search(r"Exception:|clear False|RETURN timeout", content):
        raise SystemExit(f"{log}: unexpected error during drive")
    print(f"{log}: junctions, lane changes, parking and both B1 returns passed")


def check(log):
    content = log.read_text(errors="replace")
    passed = set(re.findall(r"^LOCAL (.+) True$", content, re.M))
    errors = re.findall(r"^.*(?:Exception:|Can't destroy|LOCAL .* False|Assertion failed|NullReferenceException|LOCAL .*failed).*", content, re.M)
    if errors or "LOCAL COMPLETE failures=0" not in content or EXPECTED - passed:
        raise SystemExit(f"{log}: {errors[:5]}, missing {sorted(EXPECTED - passed)}")
    folder = log.with_suffix("")
    for shot in ("night", "night-off", "cab", "lobby", "park", "sky-day", "sky-night",
                 "menu", "rides", "circuit", "sprint", "mixed2", "mixed3", "across", "reunion"):
        with Image.open(folder / f"{shot}.png") as frame:
            if ImageStat.Stat(frame.convert("L")).stddev[0] < 5:
                raise SystemExit(f"Blank frame in {shot}")

    def road(name):
        with Image.open(folder / f"{name}.png") as frame:
            w, h = frame.size
            # Fixed street, chase camera. Exclude the HUD, horizon and bonnet.
            area = frame.crop((int(.41*w), int(.38*h), int(.59*w), int(.438*h)))
            return ImageStat.Stat(area.convert("L")).mean[0]

    lit, unlit = road("night"), road("night-off")
    if lit - unlit < 10:
        raise SystemExit(f"Insufficient visible headlight contribution: {lit:.1f} vs {unlit:.1f}")
    print(f"{log}: {len(passed)} checks, road luminance {unlit:.1f} -> {lit:.1f} / 255")
    for line in content.splitlines():
        if line.startswith("LOCAL PERF "):
            print(line)


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("logs", type=Path, nargs="+")
    parser.add_argument("--handling", type=Path)
    parser.add_argument("--routes", type=Path)
    args = parser.parse_args()
    if args.handling:
        check_drive(args.handling)
    if args.routes:
        content = args.routes.read_text(errors="replace")
        arrivals = set(re.findall(r"^AUDIT arrival (.+) True ", content, re.M))
        if len(arrivals) != 11 or re.search(r"ROUTE stalled|Exception:|AUDIT arrival .* False", content):
            raise SystemExit(f"{args.routes}: only {len(arrivals)} distinct confirmed arrivals or a route error")
        print(f"{args.routes}: all {len(arrivals)} destinations reached")
    for path in args.logs:
        check(path)
