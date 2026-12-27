"""Local, single-writer Unity build copy. Nothing is synced back to the editor."""

import fcntl
import hashlib
import json
import os
import re
import signal
import subprocess
import time
from contextlib import contextmanager
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CACHE = ROOT / ".cache/unity-automation"
WORK = CACHE / "work"
INPUTS = ("Project/Assets", "Project/Packages", "Project/ProjectSettings", "Tools")


def wait_for_exit(proc, timeout, player_log):
    if player_log is None:
        return proc.wait(timeout=timeout)
    deadline = time.monotonic() + timeout
    offset = 0
    while proc.poll() is None:
        if player_log.exists():
            with player_log.open("rb") as stream:
                stream.seek(offset)
                chunk = stream.read()
                offset = max(0, stream.tell() - 256)
            error = re.search(rb"(?m)^(?:[\w.]+Exception:|Shader error|Assertion failed)[^\n]*", chunk)
            if error:
                raise RuntimeError(f"{error[0].decode(errors='replace')} — see {player_log}")
        if time.monotonic() >= deadline:
            raise TimeoutError(f"Player timed out, see {player_log}")
        time.sleep(0.5)
    return proc.returncode


def run_process(args, cwd, log, timeout, player_log=None, **env):
    """Limit only our process group, never an existing Editor or player."""
    with log.open("w") as out:
        proc = subprocess.Popen(
            args,
            cwd=cwd,
            env={**os.environ, **env},
            stdout=out,
            stderr=subprocess.STDOUT,
            start_new_session=True,
        )
        try:
            if wait_for_exit(proc, timeout, player_log):
                raise RuntimeError(f"{args[0]} exited {proc.returncode}, see {log}")
        finally:
            if proc.poll() is None:
                os.killpg(proc.pid, signal.SIGTERM)
                try:
                    proc.wait(8)
                except subprocess.TimeoutExpired:
                    os.killpg(proc.pid, signal.SIGKILL)
                    proc.wait()


def fingerprint(base):
    files = {}
    for name in INPUTS:
        folder = base / name
        if not folder.is_dir() or folder.resolve() != folder:
            raise RuntimeError(f"Missing or linked input: {folder}")
        for path in sorted(folder.rglob("*")):
            if path.name == ".DS_Store" or "__pycache__" in path.parts:
                continue
            if path.is_symlink():
                raise RuntimeError(f"Linked input: {path}")
            if path.is_file():
                files[str(path.relative_to(base))] = hashlib.sha256(path.read_bytes()).hexdigest()
    return hashlib.sha256(json.dumps(files, sort_keys=True).encode()).hexdigest()


@contextmanager
def workspace():
    if CACHE.resolve() != CACHE or WORK.is_symlink():
        raise RuntimeError("Refusing to build through a symlink")
    CACHE.mkdir(parents=True, exist_ok=True)
    with (CACHE / "build.lock").open("a") as lock:
        fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        marker = WORK / ".managed-copy"
        if not WORK.exists():
            WORK.mkdir()
            marker.write_text(str(ROOT))
        if not marker.is_file() or marker.read_text() != str(ROOT):
            raise RuntimeError("Not a managed build copy")
        if (WORK / "Project/Temp/UnityLockfile").exists():
            raise RuntimeError("Build copy locked by Unity")
        yield WORK


def sync(source, target):
    # Only reconcile whitelisted inputs inside a marked copy. Retain its Library.
    if (target / ".managed-copy").read_text() != str(source) or target == source:
        raise RuntimeError("Wrong build copy")
    for attempt in range(2):
        before = fingerprint(source)
        for name in INPUTS:
            dest = target / name
            if dest.resolve() != dest:
                raise RuntimeError(f"Linked output: {dest}")
            dest.mkdir(parents=True, exist_ok=True)
            subprocess.run(
                [
                    "rsync",
                    "-rc",
                    "--delete",
                    "--exclude=.DS_Store",
                    "--exclude=__pycache__",
                    f"{source / name}/",
                    f"{dest}/",
                ],
                check=True,
            )
        if before == fingerprint(target) == fingerprint(source):
            return before
    raise RuntimeError("Project changed during sync, try again after saving")


def build(work, platform, builds, report):
    log = report / f"{platform}.log"
    output = builds / (
        "TianfuLife.app/Contents/MacOS/TianfuLife" if platform == "Mac" else "Windows/TianfuLife.exe"
    )
    if log.exists() or output.exists():
        raise RuntimeError("Refusing to reuse an existing build or log")
    run_process(
        ["bash", "Tools/unity.sh", platform],
        work,
        report / f"{platform}.stdout",
        2400,
        DRIVE_BUILD_ROOT=str(builds),
        DRIVE_REPORT_ROOT=str(report),
    )
    target = "StandaloneOSX" if platform == "Mac" else "StandaloneWindows64"
    if not output.is_file() or not re.search(
        f"^DRIVE BUILD {target} Succeeded ", log.read_text(errors="replace"), re.MULTILINE
    ):
        raise RuntimeError(f"No confirmed {platform} output, see {log}")
    return output
