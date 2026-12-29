"""Project-scoped Unity Pipeline 1.2 editor commands, with evidence per run."""

import json
import re
import subprocess
import tempfile
import time
from pathlib import Path

from unity_build import ROOT

PROJECT = ROOT / "Project"
SCENE = "Assets/Scenes/Chengdu.unity"
VERSION = (PROJECT / "ProjectSettings/ProjectVersion.txt").read_text().split()[1]


def save(path, data):
    path.write_text(json.dumps(data, indent=2, ensure_ascii=False) + "\n")


def cli(*args, timeout=60):
    result = subprocess.run(
        ["unity", *args, "--json"],
        cwd=ROOT,
        text=True,
        capture_output=True,
        timeout=timeout,
        check=False,
    )
    if result.returncode:
        raise RuntimeError((result.stderr or result.stdout)[:1200])
    # Pipeline start/stop can succeed without a payload. Confirm via editor status.
    obj = json.loads(result.stdout or "{}")
    if isinstance(obj, dict) and (obj.get("error") or obj.get("success") is False):
        raise RuntimeError(str(obj)[:900])
    return obj


def target(instances):
    found = [
        i
        for i in instances
        if Path(i["projectPath"]).resolve() == PROJECT and i.get("role", "main") == "main"
    ]
    if len(found) != 1 or found[0]["editorVersion"] != VERSION:
        raise RuntimeError(f"Expected one Unity {VERSION} main instance for {PROJECT}")
    return found[0]


def check_frame(path):
    from PIL import Image, ImageStat

    with Image.open(path) as frame:
        if (
            frame.format != "PNG"
            or min(frame.size) < 100
            or ImageStat.Stat(frame.convert("L")).stddev[0] < 4
        ):
            raise RuntimeError(f"Invalid or blank capture: {path}")
        return list(frame.size)


def compile_done(state):
    if state.get("failed") or state.get("compilationFailed") or state.get("errors"):
        raise RuntimeError(f"Compilation failed: {state.get('errors')}")
    if state["status"] == "failed":
        raise RuntimeError("Compilation failed")
    if state["status"] == "superseded":
        raise RuntimeError("Compilation superseded")
    return state["status"] in ("up_to_date", "completed")


class Editor:
    def __init__(self, report):
        self.report = report
        self.instance = target(cli("status")["data"]["instances"])
        self.pid = self.instance["pid"]
        self.status()

    def cmd(self, *args):
        return cli(
            "command",
            "--project-path",
            str(PROJECT),
            "--pid",
            str(self.pid),
            "--timeout",
            "90",
            *args,
            timeout=100,
        )

    def status(self):
        state = self.cmd("editor", "status")
        if not isinstance(state, dict) or not state.get("projectPath"):
            raise RuntimeError("Editor still reloading or unavailable")
        if (
            Path(state["projectPath"]).resolve() != PROJECT
            or state["unityVersion"] != VERSION
            or state.get("role") != "main"
        ):
            raise ValueError("Editor target changed")
        return state

    def doctor(self):
        commands = self.cmd("pipeline", "list_commands", "--detail", "compact")["commands"]
        names = sorted(item["command"] for item in commands)
        needed = {
            "editor status",
            "editor.playmode start",
            "editor.playmode stop",
            "script recompile",
            "script recompile_status",
            "asset refresh",
            "capture game_view",
            "scene list_open",
            "console get",
            "console status",
        }
        save(self.report / "commands.json", names)
        if needed.difference(names):
            raise RuntimeError(f"Missing Pipeline commands: {needed.difference(names)}")
        return {
            "instance": self.instance,
            "editor": self.status(),
            "scenes": self.cmd("scene", "list_open"),
            "command_count": len(names),
        }

    def wait(self, mode, seconds=120):
        deadline = time.monotonic() + seconds
        while time.monotonic() < deadline:
            try:
                state = self.status()
            except (RuntimeError, subprocess.TimeoutExpired):
                # Reloading temporarily interrupts the transport. Never retarget a new PID.
                time.sleep(1)
                continue
            if (
                not state["compiling"]
                and not state["domainReloadInProgress"]
                and state["playMode"] == mode
            ):
                return state
            time.sleep(0.6)
        raise TimeoutError(f"Unity did not reach {mode}")

    def idle(self):
        state = self.status()
        if (
            state["playMode"] != "stopped"
            or state["sceneDirty"]
            or state["status"] not in ("ready", "compiling")
        ):
            raise RuntimeError("Existing Play session or unsaved scene, leaving it untouched")
        if state["compiling"] or state["domainReloadInProgress"]:
            self.wait("stopped")

    def begin(self):
        self.idle()
        self.log = PROJECT / "Logs/Editor.log"
        self.offset = self.log.stat().st_size
        self.before = self.cmd("console", "status")

    def evidence(self, name):
        with self.log.open("rb") as stream:
            stream.seek(self.offset)
            delta = stream.read().decode(errors="replace")
        delta = re.sub(r"(?m)^  Id: .*", "  Id: [omitted]", delta)
        (self.report / f"{name}.log").write_text(delta)
        events = self.cmd(
            "console",
            "get",
            "--since",
            str(self.before["cursor"]),
            "--since-session",
            self.before["session"],
            "--tail",
            "500",
        )
        save(self.report / f"{name}-console.json", events)
        truth = events["groundTruth"]
        if (
            truth["compilationFailed"]
            or truth["consoleErrors"] > self.before["groundTruth"]["consoleErrors"]
            or truth["compiling"]
            or events.get("dropped")
            or events.get("reset")
            or any(e["level"] == "error" for e in events["entries"])
            or re.search(r"(?m)^.*\berror CS\d+:|^\w+Exception:|^Shader error", delta)
        ):
            raise RuntimeError(f"Unity errors or incomplete Console evidence, see {name}-console.json")
        return {
            "events": events["returned"],
            "console": truth,
            "previous_errors": self.before["groundTruth"]["consoleErrors"],
        }

    def compile(self):
        self.begin()
        try:
            self.cmd("asset", "refresh")
            self.wait("stopped")
            request = self.cmd("script", "recompile")
            self.wait("stopped")
            opts = ["--id", request["id"]] if request.get("id") else []
            deadline = time.monotonic() + 150
            while True:
                state = self.cmd("script", "recompile_status", *opts)
                save(self.report / "compilation.json", state)
                if compile_done(state):
                    break
                if time.monotonic() >= deadline:
                    raise TimeoutError("Script compilation never completed")
                time.sleep(1)
        finally:
            evidence = self.evidence("compile")
        return {"compilation": state, **evidence}

    def capture(self, name):
        file = self.report / f"{name}.png"
        info = self.cmd("capture", "game_view", "--source", "screen", "--output-path", str(file))
        if info.get("source") != "screen" or info.get("savedPath") != str(file):
            raise RuntimeError("Unexpected capture source")
        return {"file": file.name, "size": check_frame(file)}

    def play(self):
        self.begin()
        scenes = self.cmd("scene", "list_open")
        if isinstance(scenes, dict):
            scenes = [scenes]
        if (
            len(scenes) != 1
            or scenes[0]["path"] != SCENE
            or not scenes[0]["isActive"]
            or scenes[0]["isDirty"]
        ):
            raise RuntimeError(f"Open the saved {SCENE} scene alone first")
        self.idle()
        started = False
        try:
            # The game's Awake checks this transient flag before opening a local save.
            with tempfile.NamedTemporaryFile(dir=PROJECT / "Temp", prefix="TianfuAutomation-"):
                self.cmd("editor.playmode", "start")
                started = True
                first = self.wait("playing")
            opening = self.capture("opening")
            time.sleep(3.3)
            driving = self.capture("game")
            last = self.status()
            if (self.report / "opening.png").read_bytes() == (self.report / "game.png").read_bytes():
                raise RuntimeError("Game captures are identical, check for a stalled view")
            if last["playMode"] != "playing" or last["frameCount"] <= first["frameCount"]:
                raise RuntimeError("Game loop did not advance")
        finally:
            if started and self.status()["playMode"] in ("playing", "paused"):
                self.cmd("editor.playmode", "stop")
                self.wait("stopped")
            evidence = self.evidence("play")
        return {
            "screens": [opening, driving],
            "frames": [first["frameCount"], last["frameCount"]],
            "review": "Check the captured UI visually. H shortcut requires a real key.",
            **evidence,
        }
