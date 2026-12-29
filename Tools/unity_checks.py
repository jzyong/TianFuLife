"""Run isolated builds and validate the evidence from this invocation only."""

import re
import shutil
import subprocess
import sys
import tempfile
import zipfile
from pathlib import Path

from unity_build import ROOT, run_process
from unity_editor import check_frame

DRIVE = ("driveplus", "handling", "roam", "routes", "audit", "contacts", "trips")
TIDE = (
    "tide",
    "garden",
    "routes",
    "trips",
    "driveplus",
    "crown",
    "roam",
    "ginkgo",
    "academy",
    "handling",
    "local",
)
RELEASE = (*TIDE, "audit", "contacts", "district", "parkbench")
PARKING_MARKERS = [
    *(f"AUDIT {stop} {trial} True " for trial in range(3) for stop in ("WanAn", "B1")),
    r"AUDIT midBay True gap \S+ clear True$",
    r"AUDIT COMPLETE$",
]
MARKERS = {
    "cruisecheck": [r"CRUISE COMPLETE resume=False errors=0$"],
    "orchard": [
        r"SHOP route True .*parked True ",
        "SHOP cancel True",
        "SHOP street True open True goods True meshes True",
        "SHOP child True kept True limit True unpaid True checkout True fen 1720",
        "SHOP paid True visible True exit True swap True returned True boarded True stowed 3 hidden True",
        "SHOP displays True shelves 4 return stock bag culling repeat loaded 10",
        "SHOP reset True",
        "SHOP COMPLETE",
    ],
    "market": [
        "AUDIT retail crossing blocked True cleared True",
        "AUDIT market visits 4 barriers 4 cameras 4 return True fixtures 47",
        "AUDIT retail high True low True",
    ],
    "driveplus": [
        r"PLUS one-priority True$",
        r"PLUS reverse-escape True$",
        r"PLUS lexue-lock True$",
        r"PLUS fuzhou-merge True$",
        r"PLUS COMPLETE failures=0$",
    ],
    "handling": ["HANDLING COMPLETE"],
    "roam": ["ROAM COMPLETE"],
    "routes": ["AUDIT arrival "],
    "audit": [r"AUDIT driveClock True ", *PARKING_MARKERS],
    "contacts": PARKING_MARKERS,
    "trips": ["TRIP fleet 5$", "TRIP pass .*blocked True clear True .*returned True"],
    "local": ["LOCAL COMPLETE failures=0$"],
    "tide": [
        "TIDE collision clear True road True walls True",
        "TIDE approach True",
        "TIDE pair back True switch True boarded True",
        "TIDE mural True released True restored True",
        "TIDE COMPLETE",
    ],
    "garden": ["AUDIT centreSun "],
    "crown": ["CROWN COMPLETE"],
    "ginkgo": ["GINKGO COMPLETE"],
    "concourse": ["CONCOURSE COMPLETE errors=0"],
    "halo": ["HALO COMPLETE errors=0"],
    "academy": ["SCHOOL COMPLETE"],
    "district": ["DISTRICT COMPLETE"],
    "parkbench": ["PARK COMPLETE"],
}
SHOTS = {
    "cruisecheck": ("straight", "red", "green"),
    "orchard": ("shelf0", "shelf1", "shelf2", "shelf3", "six", "select", "pay",
                "parcel", "carry", "bag", "bag1", "bag6", "loaded"),
    "market": ("fresh", "freshNight", "shops", "fruit", "salonVisit", "salonLow"),
    "driveplus": ("destination", "avenue"),
    "concourse": ("entry","atrium","hall","mezzanine","transfer","liftCourt","liftCab","liftMap","liftStreet","liftExit","liftDown"),
    "halo": ("axis", "aerial", "deck", "evening", "map", "home", "approach", "steps", "onring", "zebra", "hope", "shops", "folds", "west", "squaremap", "terrace", "pavilion", "eveningbar", "quarter", "coffeemap", "window", "pour", "twocups", "spiral", "coilnight", "spiralwalk", "silk", "silkvisit", "silkflow", "silklow", "coilmap"),
    "roam": ("mark", "route", "foot", "return"),
    "tide": (
        "axis",
        "sun",
        "portal",
        "night",
        "door",
        "forecourt",
        "arc",
        "play",
        "theme0",
        "motion",
        "theme1",
        "theme2",
    ),
}


def validate(name, log):
    if re.search(
        r"Exception:|Shader error|Assertion failed|^ROUTE stalled|^AUDIT arrival .* False|"
        r"^(PLUS|ROAM|LOCAL) .* False",
        log,
        re.MULTILINE,
    ):
        raise ValueError(f"{name}: runtime error or failed check")
    for marker in MARKERS[name]:
        if not re.search("^" + marker, log, re.MULTILINE):
            raise ValueError(f"{name}: missing {marker}")
    if name in ("routes", "contacts", "audit"):
        arrivals = re.findall(r"^AUDIT arrival (.+?) True ", log, re.MULTILINE)
        if len(set(arrivals)) != 11:
            raise ValueError(f"{name}: expected 11 distinct arrivals, got {len(set(arrivals))}")


def check(work, player, root, name, size=(1920, 1080)):
    path = root / name
    path.mkdir(parents=True, exist_ok=False)
    if name == "parkbench":
        if (
            subprocess.run(["pgrep", "-x", "TianfuLife"], check=False, capture_output=True).returncode
            == 0
        ):
            raise RuntimeError("Another TianfuLife player is running. Cannot isolate performance data.")
        size = (1920, 1080)
    width, height = map(str, size)
    log = root / "local.log" if name == "local" else path / "player.log"
    if name in DRIVE:
        run_process(
            ["bash", "Tools/drive_checks.sh", name],
            work,
            path / "runner.log",
            1200,
            player_log=log,
            PLAYER=str(player),
            DRIVE_REPORT_ROOT=str(root),
            WIDTH=width,
            HEIGHT=height,
        )
    else:
        option = "-localtest" if name == "local" else "-" + name
        run_process(
            [
                str(player),
                "-screen-fullscreen",
                "0",
                "-screen-width",
                width,
                "-screen-height",
                height,
                "-logFile",
                str(log),
                option,
                str(path),
            ],
            work,
            path / "console.log",
            1200,
            player_log=log,
        )
    validate(name, log.read_text(errors="replace"))
    if name == "cruisecheck":
        # A new process must pick up the first player's isolated red-light save.
        reload_log = path / "reload.log"
        run_process(
            [str(player), "-screen-fullscreen", "0", "-screen-width", width,
             "-screen-height", height, "-logFile", str(reload_log),
             "-cruisecheck", str(path), "-reloadjourney"],
            work, path / "reload-console.log", 300, player_log=reload_log,
        )
        replay = reload_log.read_text(errors="replace")
        if "CRUISE COMPLETE resume=True errors=0" not in replay or "Exception:" in replay:
            raise ValueError("Local journey reload failed")

    if name in ("local", "parkbench"):
        validator = "localplay_check.py" if name == "local" else "park60_check.py"
        run_process([sys.executable, "Tools/" + validator, str(log)], work, path / "validation.log", 120)
    images = []
    for key in SHOTS.get(name, ()):
        shot = path / (key + ".png")
        if tuple(check_frame(shot)) != size:
            raise RuntimeError(f"Unexpected resolution: {shot}")
        images.append(str(shot.relative_to(root)))
    return {"log": str(log), "captures": images, "resolution": size}


def check_tide(work, report):
    # This validator expects a fixed Reports/tide directory adjacent to Tools.
    with tempfile.TemporaryDirectory(dir=work) as tmp:
        stage = Path(tmp)
        (stage / "Tools").mkdir()
        (stage / "Reports").mkdir()
        for module in ("localplay_check.py", "tide_check.py"):
            shutil.copy2(work / "Tools" / module, stage / "Tools" / module)
        (stage / "Reports/tide").symlink_to(report)
        run_process([sys.executable, "Tools/tide_check.py"], stage, report / "tide-validation.log", 240)


def package(work, builds, report, edition):
    # Use a disposable layout because package.sh has edition-specific paths.
    if not re.fullmatch(r"[a-z][a-z0-9]+", edition) or edition == "v8":
        raise ValueError("Choose an explicit supported named edition from Tools/package.sh")
    with tempfile.TemporaryDirectory(dir=work) as tmp:
        stage = Path(tmp)
        for name in ("NOTICE.md", "OFL.txt", "README.md"):
            shutil.copy2(ROOT / name, stage)
        (stage / "Tools").mkdir()
        shutil.copy2(work / "Tools/package.sh", stage / "Tools")
        (stage / "Project").symlink_to(work / "Project")
        (stage / "Builds").mkdir()
        (stage / "Builds" / edition).symlink_to(builds)
        for guide in (ROOT / "Reports").glob("*/*.md"):
            dest = stage / guide.relative_to(ROOT)
            dest.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(guide, dest)
        run_process(["bash", "Tools/package.sh", edition], stage, report / "package.log", 900)
        output = stage / "Reports" / edition / "SHA256SUMS"
        run_process(["shasum", "-a", "256", "-c", str(output)], stage, report / "checksums.log", 180)
        (report / "SHA256SUMS").write_text(
            output.read_text().replace(f"Builds/{edition}/", str(builds) + "/")
        )
        for platform, binary in (
            ("Mac", "TianfuLife.app/Contents/MacOS/TianfuLife"),
            ("Windows", "TianfuLife.exe"),
        ):
            prefix = "TianfuLife-" + platform
            with zipfile.ZipFile(builds / (prefix + ".zip")) as archive:
                for file in (binary, "README.md", "NOTICE.md", "MapData/Roads.txt"):
                    if not archive.getinfo(f"{prefix}/{file}").file_size:
                        raise ValueError(f"Empty {platform} file: {file}")
    return {"edition": edition, "windows_runtime": "not executed on macOS"}
