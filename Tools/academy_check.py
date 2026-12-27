"""Validate the two street fronts, map selection, driving and pedestrian return."""
from pathlib import Path
import re
import struct
import sys

edition = sys.argv[1] if len(sys.argv)>1 else "crosswalk"
root = Path(__file__).resolve().parents[1] / "Reports" / edition


def verify(name, *patterns):
    log = (root / name / "player.log").read_text(errors="replace")
    if re.search(r"Exception:|Shader error|Assertion failed", log):
        raise ValueError(f"{name} runtime failure")
    for pattern in patterns:
        if not re.search("^" + pattern, log, re.M):
            raise ValueError(f"{name} missing result {pattern}")
    print(name, "OK")
    return log


log = verify("academy", r"AUDIT campus True gross 21112",
             r"SCHOOL wall [1-9]\d{3} leaks 0 roadOverlap 0 walk [1-9]\d{3} cars [1-9]\d{3} blocked 0$",
             r"SCHOOL B1 True", r"SCHOOL label True picked True preview [1-9]\d*",
             r"SCHOOL out True", r"SCHOOL crossed True", r"SCHOOL switch True back True boarded True",
             r"SCHOOL COMPLETE")
trip = re.search(r"SCHOOL planned ([\d.]+) parked True bay True .* gap ([\d.]+) clear True", log)
if not trip or float(trip[1]) < 350 or float(trip[2]) > 20:
    raise ValueError("Failed to reach the street turnout")
print(f"Route {trip[1]} m, parking to waypoint {trip[2]} m")
if edition in ("crosswalk", "reed", "fubin", "peakview", "ginkgo", "crown"):
    for site in ("zhixue", "lexue"):
        ramp = re.search(rf"^YIELD {site} step ([\d.]+) lip 0\.040 path 0\.133$", log, re.M)
        if not ramp or not 0 < float(ramp[1]) < 2:
            raise ValueError(f"Check {site} curb slope and landing height")
        for kind in (0, 5):
            for direction in (-1, 1):
                row = re.search(rf"^YIELD {site} kind {kind} dir {direction} gap ([\d.]+) "
                                r"stopped True held True clear True brake ([\d.]+)$", log, re.M)
                if not row or not 2.8 < float(row[1]) < 3.3 or float(row[2]) > 4.62:
                    raise ValueError(f"{site} kind {kind} direction {direction} did not yield smoothly")
        print(site, "both directions and lengths OK")
    live = re.search(r"^YIELD pair gap ([\d.]+) stoppedTicks (\d+) passed True", log, re.M)
    if not live or float(live[1]) < 2.7 or int(live[2]) < 25 or "YIELD reverse True" not in log:
        raise ValueError("Failed simultaneous traffic and return crossing")
    print("Walking pair and oncoming traffic OK")
shots = "campus name approach cross drive night lexue west map arrival wall"
if edition in ("crosswalk", "reed", "fubin", "peakview", "ginkgo", "crown"):
    shots += " yield yieldHigh court warning approachRoad evening curb"
for shot in shots.split():
    with (root / "academy" / (shot + ".png")).open("rb") as image:
        image.seek(16)
        if struct.unpack(">II", image.read(8)) != (2560, 1440):
            raise ValueError(f"{shot} is not QHD")
district = verify("district", r"DISTRICT shoulders [1-9]\d* broken 0", r"DISTRICT bends .*gaps 0 drops 0",
       r"DISTRICT walk True return True", r"DISTRICT COMPLETE")
verify("roam", r"ROAM walk True clear True boarded True", r"ROAM COMPLETE")
verify("trips", r"TRIP starts 13 pairs 13", r"TRIP pass .*blocked True clear True .*returned True error 0\.00",
       r"TRIP speed .*warning True", r"TRIP fleet 5", r"AUDIT market visits 4 barriers 4 cameras 4 return True")
if edition in ("crosswalk", "reed", "fubin", "peakview", "ginkgo", "crown"):
    verify("handling", r"HANDLING WanAn parked True .*hard 0", r"HANDLING COMPLETE")
    verify("driveplus", r"PLUS COMPLETE failures=0")
    verify("orchard", r"SHOP route True .*parked True",
           r"SHOP paid True visible True .*boarded True stowed 3", r"SHOP COMPLETE")
if edition in ("reed", "fubin", "peakview", "ginkgo", "crown"):
    water = verify("reed", r"REED samples 1419 blocked 0 wet 0 traffic 0 edge 0 flight 0$",
                   r"REED walk connect True through True takeoff True landed True benches 2 ",
                   r"REED return True boarded True ", r"REED map water [1-9]\d{3,}",
                   r"REED release True", r"REED COMPLETE")
    gaps = re.findall(r"^REED (?:walk|return) .* gap ([\d.]+)", water, re.M)
    if len(gaps) != 2 or max(map(float, gaps)) > 2.5:
        raise ValueError(f"Companion lost near Jiangtan {gaps}")
    for frame in "overview edge bank bend sunset wade flight blue trailhead rest".split():
        data = (root / "reed" / (frame + ".png")).read_bytes()
        if struct.unpack(">II", data[16:24]) != (2560, 1440):
            raise ValueError(f"Check resolution of {frame}")
    verify("river", r"AUDIT river crossing True True ", r"AUDIT bridge walk True lower True",
           r"AUDIT bridge rail True", r"AUDIT step climb True .*return True")
    verify("twins", r"TWINS plaza True axis True look True grove True seat True back True car True",
           r"TWINS COMPLETE")
if edition in ("fubin", "peakview", "ginkgo", "crown"):
    quay = verify("fubin", r"FUBIN houses 92 wall 15671 leak 0 road 0 strip 0 length 491\.84$",
                  r"FUBIN link True ", r"FUBIN story True end True toggle True leave True$",
                  r"FUBIN through True seats 3 ", r"FUBIN back True car True ", r"FUBIN COMPLETE")
    gaps = re.findall(r"^FUBIN (?:link|through|back) .*gap ([\d.]+)", quay, re.M)
    if len(gaps) != 3 or max(map(float, gaps)) > 2.5:
        raise ValueError(f"Companion lost near Fubin {gaps}")
    for frame in "bridge chart district garden gold houses lane night porch promenade seated shelter story terrace theatre".split():
        with (root / "fubin" / (frame + ".png")).open("rb") as image:
            image.seek(16)
            if struct.unpack(">II", image.read(8)) != (2560, 1440):
                raise ValueError(f"Check resolution of {frame}")
if edition in ("peakview", "ginkgo", "crown"):
    verify("sky", r"SKY walls 521 misses 0 streets 0$", r"SKY door True$",
           r"SKY walk True gate True switch True back True boarded True ", r"SKY COMPLETE")
    valley = verify("peakview", r"PEAK centre 31 gap 0\.336 ",
                    r"PEAK deck 100 stands 100 slips 0 towers 10 edge 4260 miss 0 road 0$",
                    r"PEAK bay True id 10 ",
                    r"PEAK lane 1 count 23 length 1494\.8 points 2229 gap 0 hit 0 wet 0$",
                    r"PEAK lane -1 count 21 length 1444\.3 points 2306 gap 0 hit 0 wet 0$",
                    r"PEAK north True ", r"PEAK south True ", r"PEAK alternate True$", r"PEAK COMPLETE")
    pair = re.search(r"^PEAK walk True boarded True peak ([\d.]+) metres ([\d.]+)$", valley, re.M)
    if not pair or not 0 < float(pair[1]) <= 2.5 or not 1100 < float(pair[2]) < 1110:
        raise ValueError("Check both park crossings, switch, sidewalk and return")
    frames = "arrival avenue bend blue chart court creek crest dusk gate gold lamps lobby median park river room terrace track verge walk"
    for frame in frames.split():
        with (root / "peakview" / (frame + ".png")).open("rb") as image:
            image.seek(16)
            if struct.unpack(">II", image.read(8)) != (2560, 1440):
                raise ValueError(f"Check resolution of {frame}")
    print(f"Century Road {pair[2]} m, peak separation {pair[1]} m")
if edition in ("ginkgo", "crown"):
    street = verify("ginkgo", r"GINKGO gold True visible [1-9]\d* fall 134 carpet [1-9]\d*$",
                    r"GINKGO green True visible [1-9]\d* fall 0 carpet 0$",
                    r"GINKGO trees 378 carpet 366 water 0 asphalt 0 miss 0 zebra 0 wrong 0 blocked 0 active [1-9]\d* offPaving 0$",
                    r"GINKGO meshes 12 bad 0 texture True still True move True$",
                    r"GINKGO mirror True texture True$",
                    r"GINKGO guide True parked True door True glass True barrier True$",
                    r"GINKGO arrived True .* seat True$", r"GINKGO return True switched True ",
                    r"GINKGO alternate True$", r"GINKGO COMPLETE")
    for tier, budget in enumerate((34, 75, 134, 200)):
        if not re.search(rf"^GINKGO tier {tier} visible [1-9]\d* fall {budget} carpet [1-9]\d*$", street, re.M):
            raise ValueError(f"Check ginkgo detail tier {tier}")
    for kind in (0, 5):
        for direction in (-1, 1):
            row = re.search(rf"^GINKGO yield {kind} dir {direction} gap ([\d.]+) "
                            r"stopped True held True clear True ", street, re.M)
            if not row or not 2.8 < float(row[1]) < 3.3:
                raise ValueError(f"Jiaozi crossing kind {kind} direction {direction}")
    pair = re.search(r"^GINKGO walk True boarded True distance ([\d.]+) max ([\d.]+)$", street, re.M)
    if not pair or not 350 < float(pair[1]) < 365 or not 0 < float(pair[2]) <= 2.5:
        raise ValueError("Check kiosk round trip")
    frames = ("axis blue books canopy chart damp entrance evening floor fork foyer green kiosk "
              "landing light lit mirror north pair path promenade row sign tier0 tier1 tier2 tier3 west")
    for frame in frames.split():
        with (root / "ginkgo" / (frame + ".png")).open("rb") as image:
            image.seek(16)
            if struct.unpack(">II", image.read(8)) != (2560, 1440):
                raise ValueError(f"Check resolution of {frame}")
    print(f"Jiaozi crossing and kiosk {pair[1]} m, peak separation {pair[2]} m")
    trip_log = (root / "trips/player.log").read_text(errors="replace")
    for index in range(13):
        if not re.search(rf"^TRIP born {index} ready True board True pair {index + 1}$", trip_log, re.M):
            raise ValueError(f"Check arrival and boarding at start {index}")
    if not re.search(r"^TRIP chart True ", trip_log, re.M) or not re.search(
            r"^TRIP family outside True .* swap True return True .* boarded True$", trip_log, re.M):
        raise ValueError("Check remaining distance and companion handover")
    handling = (root / "handling/player.log").read_text(errors="replace")
    for grip in ("1", "0.66"):
        for sign in (-1, 1):
            row = re.search(rf"^HANDLING fast grip {re.escape(grip)} sign {sign} lateral (-?[\d.]+) "
                            r"yaw (-?[\d.]+) ", handling, re.M)
            if not row or float(row[1]) * sign < 2.5 or float(row[2]) * sign < 12:
                raise ValueError(f"Check 100 km/h steering at grip {grip}, direction {sign}")
    scrape = re.search(r"^HANDLING scrape after ([\d.]+) final ([\d.]+) .* clear True ", handling, re.M)
    impacts = re.findall(r"^HANDLING car tail .* retained ([\d.]+) transferred ([\d.]+) .* clear True$", handling, re.M)
    if not scrape or min(map(float, scrape.groups())) < 1 or len(impacts) != 2 or any(
            min(map(float, hit)) < 1 for hit in impacts):
        raise ValueError("Check scrape and momentum transfer")
    print("Route distance, companion, high speed steering and impact response OK")

if edition == "crown":
    verify("crown", r"CROWN rear True off True$",
           *(rf"CROWN quality {q} shadow True chase {q < 3}$" for q in range(4)),
           r"CROWN driver True$", r"CROWN impact True restored True shadow True$",
           r"CROWN foot True$", r"CROWN COMPLETE$")
    frames = ("left right bay ramp20 ramp34 ramp51 ramp66 quality0 quality1 quality2 quality3 "
              "driver chase impact fixed foot")
    for frame in frames.split():
        with (root / "crown" / (frame + ".png")).open("rb") as image:
            if image.read(8) != b"\x89PNG\r\n\x1a\n":
                raise ValueError(f"Invalid capture {frame}")
            image.seek(16)
            if struct.unpack(">II", image.read(8)) != (2560, 1440):
                raise ValueError(f"Check resolution of {frame}")
    if "DISTRICT counters tris True draws True resolution 2560x1440" not in district:
        raise ValueError("Missing 1440p render counters")
    passes = re.findall(r"^DISTRICT pass (\d+) frames 300 fps ([\d.]+) p95 ([\d.]+) "
                        r".* triangles ([1-9]\d*) draws ([1-9]\d*)$", district, re.M)
    if [p[0] for p in passes] != ["0", "1", "2"] or any(
            min(float(p[1]), float(p[2])) <= 0 for p in passes):
        raise ValueError("Check all three bend samples")
    print("Mirror, vehicle LOD, shadows, repair and 1440p bend samples OK")
    progress = re.search(r"^TRIP chart True distance ([\d.]+) now ([\d.]+)$", trip_log, re.M)
    if not progress or not 0 < float(progress[2]) < float(progress[1]):
        raise ValueError("Navigation distance did not decrease")
    passing = re.search(r"^TRIP pass .* blocked True clear True shift ([\d.]+) pitch ([\d.]+) "
                        r"returned True error 0\.00$", trip_log, re.M)
    if not passing or float(passing[2]) < 2 or abs(float(passing[1]) - float(passing[2])) > .05:
        raise ValueError("Passing manoeuvre did not span one lane")
    if not re.search(r"^TRIP starts 13 pairs 13 water [1-9]\d* poles [1-9]\d* cuts [1-9]\d*$",
                     trip_log, re.M):
        raise ValueError("Road cuts or lamp placement checks did not run")
    print("Distance update, one-lane pass, lamp exclusions and road cuts OK")
