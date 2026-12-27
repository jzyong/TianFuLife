"""Inspect the independent player logs AND captured frames from the east plaza."""
import re
from pathlib import Path

from PIL import Image, ImageChops, ImageStat
from localplay_check import check, check_drive

root = Path(__file__).resolve().parents[1] / "Reports" / "tide"


def replay(name, *patterns):
    log = (root / name / "player.log").read_text(errors="replace")
    if re.search(r"Exception:|Shader error|Assertion failed|NullReferenceException", log):
        raise ValueError(f"{name} runtime failure")
    for pattern in patterns:
        if not re.search("^" + pattern, log, re.M):
            raise ValueError(f"{name} missing {pattern}")
    print(name, "OK")
    return log


def capture(scene, name):
    with Image.open(root / scene / (name + ".png")) as frame:
        if frame.size != (2560, 1440) or ImageStat.Stat(frame.convert("L")).stddev[0] < 4:
            raise ValueError(f"{scene}/{name} blank or unexpected resolution")
        return frame.convert("RGB")


plaza = replay("tide", r"TIDE east 122\.0 dome 99\.9$", r"TIDE collision clear True road True walls True$",
               r"TIDE approach True at ", r"TIDE mural True released True restored True$", r"TIDE COMPLETE$")
trip = re.search(r"^TIDE pair back True switch True boarded True length ([\d.]+) max ([\d.]+)", plaza, re.M)
if not trip or not 175 < float(trip[1]) < 220 or not 0.5 < float(trip[2]) < 2.6:
    raise ValueError("Check the two walkers, theme switching and return to car")
print(f"Round trip {trip[1]} m / maximum gap {trip[2]} m")

for name in "arc axis door forecourt night play portal sun".split():
    capture("tide", name)
# The inner rectangle excludes signs, animated pedestrians, sky and HUD.
def panel(key):
    return capture("tide", key).crop((320, 520, 2240, 925))


dawn = panel("theme0")
for key in ("motion", "theme1", "theme2"):
    frame = panel(key)
    delta = sum(ImageStat.Stat(ImageChops.difference(dawn, frame)).mean) / 3
    if delta < (2 if key == "motion" else 15) or ImageStat.Stat(frame.convert("L")).stddev[0] < 10:
        raise ValueError("Check display animation and theme selection: " + key)
    print(f"{key} mean absolute RGB difference {delta:.2f} / 255")

replay("garden", r"AUDIT centre outline 35 trees [1-9]\d* ", r"AUDIT arrival 锦城广场 True ",
       r"AUDIT plaza parking walk True ", r"AUDIT plaza walkway True wall True road True",
       r"AUDIT centreSun ")
for key in "centre centreSun crest plaza entrance loop eastLot".split():
    capture("garden", key)
routes = replay("routes", r"AUDIT plaza parking walk True ")
arrivals = re.findall(r"^AUDIT arrival (\S+) (True|False) ", routes, re.M)
if len(set(x for x, _ in arrivals)) != 11 or any(ok != "True" for _, ok in arrivals):
    raise ValueError(f"Check navigation routes {arrivals}")
print("11 city destinations reached")
replay("trips", r"TRIP starts 13 pairs 13 ", r"TRIP family outside True .* swap True .*boarded True$",
       r"TRIP pass .*blocked True clear True .*returned True error 0\.00$", r"TRIP speed .*warning True$", r"TRIP fleet 5$")
replay("driveplus", r"PLUS COMPLETE failures=0$")
replay("crown", r"CROWN driver True$", r"CROWN foot True$", r"CROWN COMPLETE$")
replay("roam", r"ROAM walk True clear True boarded True$", r"ROAM COMPLETE$")
replay("ginkgo", r"GINKGO walk True boarded True ", r"GINKGO COMPLETE$")
replay("academy", r"AUDIT campus True gross 21112", r"SCHOOL planned .* parked True bay True ", r"SCHOOL crossed True ", r"SCHOOL COMPLETE$")
check_drive(root / "handling/player.log")
check(root / "local.log")
