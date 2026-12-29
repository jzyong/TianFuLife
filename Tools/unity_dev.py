"""TianfuLife Unity automation. Run with .cache/env/bin/python Tools/unity_dev.py -h."""

import argparse
import datetime
import json
import re
import subprocess
import sys
import time
from pathlib import Path

from unity_build import ROOT, build, fingerprint, sync, workspace
from unity_checks import MARKERS, RELEASE, check, check_tide, package
from unity_editor import PROJECT, VERSION, Editor, cli, save


def select(files):
    """Suggest coverage for files touched by this task, not the entire dirty tree."""
    checks = []
    level = 1
    for path in files:
        name = Path(path).name.lower().removesuffix(".meta")
        if name.endswith(".md"):
            continue
        level = max(level, 2)
        if re.search("hud|opening|title|font", name):
            continue
        matched = []
        for pattern, cases in (
            ("orchard|market|xiaoman", ["orchard", "market", "roam"]),
            ("cruise|citysignals|traffic_signals|trafficsignals|localprogress", ["cruisecheck", "handling", "roam", "driveplus", "routes"]),
            ("traffic|guidance|junction|drive|route|pilot|road|extras", ["driveplus", "routes"]),
            ("contact|chassis|collision|handling|damage", ["handling", "driveplus"]),
            ("roam|walk|map", ["roam"]),
            ("local|split|parkbench|playcourt|parkcontact", ["local"]),
            ("metrohall|concourse|stationstreet|stationlift", ["concourse", "roam", "driveplus"]),
            ("jiaozi|halo|ginkgoroom|ringcoffee|ringground|ringspiral|ringlight|coffeeglass|coffeevisit", ["halo", "ginkgo", "roam"]),
            ("tide|plaza", ["tide"]),
            ("parkbench", ["parkbench"]),
        ):
            if re.search(pattern, name):
                matched.extend(cases)
        checks.extend(matched or ["driveplus"])
    return (3 if checks else level), list(dict.fromkeys(checks))


def ensure_open():
    instances = cli("pipeline", "editors")["data"]["instances"]
    matches = [i for i in instances if Path(i["projectPath"]).resolve() == PROJECT]
    if not matches:
        path = Path("/Applications/Unity/Hub/Editor") / VERSION / "Unity.app"
        subprocess.run(["open", "-ng", str(path), "--args", "-projectPath", str(PROJECT)], check=True)
    elif len(matches) > 1 or not matches[0]["hasPipelinePackage"]:
        raise RuntimeError("Ambiguous project or missing Pipeline")
    deadline = time.monotonic() + 180
    while time.monotonic() < deadline:
        try:
            if any(
                Path(i["projectPath"]).resolve() == PROJECT for i in cli("status")["data"]["instances"]
            ):
                return
        except RuntimeError:
            pass
        time.sleep(2)
    raise TimeoutError("Main project did not become reachable")


class Run:
    def __init__(self, args, level, tests):
        batch = datetime.datetime.now().strftime("%Y%m%d-%H%M%S-%f")
        self.report = ROOT / "Reports/automation" / batch
        self.builds = ROOT / "Builds/automation" / batch
        self.report.mkdir(parents=True)
        self.data = {
            "batch": batch,
            "unity": VERSION,
            "action": args.action,
            "level": level,
            "files": args.files,
            "checks": tests,
            "status": "running",
            "steps": {},
        }
        self.steps = self.data["steps"]
        self.path = self.report / "result.json"
        print(self.path, flush=True)

    def step(self, name, action):
        print(name, flush=True)
        self.steps[name] = {"status": "running"}
        save(self.path, self.data)
        try:
            result = action()
        except (Exception, KeyboardInterrupt) as exc:
            self.steps[name] = {"status": "failed", "reason": str(exc)}
            raise
        self.steps[name] = {
            "status": "passed",
            "result": str(result) if isinstance(result, Path) else result,
        }
        save(self.path, self.data)
        return result

    def execute(self, args):
        tests = self.data["checks"]
        release = args.action == "release"
        editor = args.action != "build"
        play = editor and self.data["level"] >= 2
        plan = (["doctor"] if editor else []) + (
            ["compile"] if editor and args.action != "doctor" else []
        )
        if play:
            plan += ["play"]
        if tests:
            plan += ["sync", "Mac", *tests]
        if release:
            plan += ["tide-suite", "driveplus-hd", "Windows", "package"]
        self.steps.update({k: {"status": "not_run"} for k in plan})
        try:
            if editor:
                if args.open:
                    self.step("open", ensure_open)
                ed = Editor(self.report)
                self.step("doctor", ed.doctor)
                if args.action != "doctor":
                    self.step("compile", ed.compile)
                if play:
                    self.step("play", ed.play)
            if tests:
                with workspace() as work:
                    snap = self.step("sync", lambda: sync(ROOT, work))
                    self.builds.mkdir(parents=True)
                    player = self.step("Mac", lambda: build(work, "Mac", self.builds, self.report))
                    size = (2560, 1440) if release or "tide" in tests else (1920, 1080)
                    for test in tests:
                        self.step(test, lambda test=test: check(work, player, self.report, test, size))
                    if release:
                        self.step("tide-suite", lambda: check_tide(work, self.report))
                        self.step(
                            "driveplus-hd", lambda: check(work, player, self.report / "hd", "driveplus")
                        )
                        self.step("Windows", lambda: build(work, "Windows", self.builds, self.report))
                        self.step(
                            "package", lambda: package(work, self.builds, self.report, args.edition)
                        )
                    if fingerprint(ROOT) != snap:
                        self.data["status"] = "stale"
                        raise RuntimeError("Saved inputs changed. Rerun with the current snapshot.")
            self.data["status"] = "passed"
            if play or tests:
                self.data["review"] = (
                    "Automated checks only. Inspect relevant frames and reproduce the original case."
                )
        except (Exception, KeyboardInterrupt) as exc:  # noqa: BLE001 - persist failure even for malformed tool output
            if self.data["status"] != "stale":
                self.data["status"] = "failed"
            self.data["reason"] = f"{type(exc).__name__}: {exc}"
            print(self.data["reason"], file=sys.stderr)
            return 1
        finally:
            save(self.path, self.data)
        return 0


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("action", choices=["doctor", "compile", "play", "build", "verify", "release", "plan"])
    p.add_argument("--open", action="store_true", help="open the pinned editor if not running")
    p.add_argument("--files", nargs="+", default=[], help="paths changed by this task")
    p.add_argument("--checks", nargs="+", choices=sorted(MARKERS), help="explicit player checks")
    p.add_argument("--edition", help="package.sh release name, required for release")
    a = p.parse_args()
    if a.action == "release":
        editions = (ROOT / "Tools/package.sh").read_text().split("<<'GUIDES'")[1].split("\nGUIDES")[0]
        if not a.edition or a.edition not in {
            line.split()[0] for line in editions.splitlines() if line.strip()
        }:
            p.error("release requires a named edition from Tools/package.sh GUIDES")
    if a.checks and a.action not in ("verify", "build", "plan"):
        p.error("--checks applies to verify, build or plan")
    level, tests = select(a.files)
    if a.checks:
        tests = list(dict.fromkeys(a.checks))
        level = 3
    if a.action == "plan" and not a.files and not a.checks:
        level, tests = 3, ["driveplus"]
    if a.action == "plan":
        print(json.dumps({"level": level, "checks": tests}))
        return 0
    if a.action in ("doctor", "compile", "play"):
        level, tests = {"doctor": 0, "compile": 1, "play": 2}[a.action], []
    elif a.action == "release":
        level, tests = 4, list(RELEASE)
    elif a.action == "build" or not a.files:
        level, tests = 3, tests or ["driveplus"]
    return Run(a, level, tests).execute(a)


if __name__ == "__main__":
    sys.exit(main())
