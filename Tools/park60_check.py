"""Check complete four-view runs and aggregate frame times by elapsed duration."""
import argparse
import re
from pathlib import Path

SCENES = {"entry": 120, "garden": 600, "orbit": 600, "rides": 360}


def read(log):
    raw = log.read_text(errors="replace")
    if ("PARK COMPLETE" not in raw or "PARK start 1920x1080" not in raw
            or re.search(r"Exception:|Assertion failed|PARK FAIL|Can't destroy", raw)):
        raise SystemExit(f"Bad or incomplete run in {log}")
    result = {}
    for scene, count in SCENES.items():
        lines = re.findall(rf"^PARK {scene} (.+)$", raw, re.M)
        if len(lines) != 1:
            raise SystemExit(f"Expected one {scene} measurement in {log}")
        words = lines[0].split()
        row = {key: float(value) for key, value in zip(words[::2], words[1::2], strict=True)}
        if row["n"] != count or row["fps"] <= 0 or row["p95"] > row["p99"] or row["p99"] > row["peak"]:
            raise SystemExit(f"Inconsistent {scene} sample in {log}")
        result[scene] = row
    return result


def report(logs):
    runs = [read(path) for path in logs]
    for scene in (*SCENES, "gameplay"):
        # Report cold entry separately. Never average percentiles across runs.
        rows = [row for run in runs for name, row in run.items()
                if name == scene or (scene == "gameplay" and name != "entry")]
        frames = int(sum(r["n"] for r in rows))
        fps = frames / sum(r["n"] / r["fps"] for r in rows)
        slow = [int(sum(r[key] for r in rows)) for key in ("over20", "over33", "over50")]
        stats = [max(r[key] for r in rows) for key in ("p95", "p99", "peak")]
        print(f"{scene:10} n={frames} fps={fps:.2f} worst p95/p99/max ms={stats} >20/33.34/50ms={slow}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("logs", type=Path, nargs="+")
    report(parser.parse_args().logs)
