"""Local unit tests. No Unity process or existing project is modified."""

import argparse
import contextlib
import io
import json
import sys
import tempfile
import unittest
from pathlib import Path
from unittest.mock import Mock, patch

from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import unity_build as ub
import unity_dev as dev
import unity_editor as ue
from unity_checks import validate


class SelectionTests(unittest.TestCase):
    def test_coverage_union(self):
        self.assertEqual(
            dev.select(["Orchard.cs", "Market.fbx.meta", "XiaomanMask.png"]),
            (3, ["orchard", "market", "roam"]),
        )
        self.assertEqual(dev.select(["Hud.cs"]), (2, []))
        self.assertEqual(dev.select(["Extras.cs"]), (3, ["driveplus", "routes"]))
        self.assertEqual(
            dev.select(["LocalMenu.cs", "Roam.cs", "LocalWorld.cs.meta"]), (3, ["local", "roam"])
        )

    def test_target(self):
        main = {"projectPath": str(ue.PROJECT), "pid": 10, "editorVersion": ue.VERSION}
        other = dict(main, projectPath=str(ub.WORK / "Project"))
        self.assertEqual(ue.target([other, main]), main)
        for choices in ([other], [main, main], [dict(main, editorVersion="other")]):
            with self.assertRaises(RuntimeError):
                ue.target(choices)

    def test_compilation(self):
        self.assertFalse(ue.compile_done({"status": "reloading"}))
        self.assertTrue(ue.compile_done({"status": "completed", "errors": []}))
        for bad in (
            {"status": "failed"},
            {"status": "superseded"},
            {"status": "completed", "compilationFailed": True},
        ):
            with self.assertRaises(RuntimeError):
                ue.compile_done(bad)

    def test_existing_session(self):
        editor = object.__new__(ue.Editor)
        editor.cmd = Mock()
        for mode, dirty in [("playing", False), ("stopped", True)]:
            editor.status = Mock(return_value={"playMode": mode, "sceneDirty": dirty})
            with self.assertRaises(RuntimeError):
                editor.play()
        editor.cmd.assert_not_called()

    def test_wait_timeout(self):
        with self.assertRaises(TimeoutError):
            object.__new__(ue.Editor).wait("playing", seconds=0)

    def test_routes(self):
        good = "".join(f"AUDIT arrival city{i} True (0,0)\n" for i in range(11))
        validate("routes", good)
        for bad in [
            good.replace("city10", "city1"),
            good + "ROUTE stalled",
            good + "Exception: invalid",
        ]:
            with self.assertRaises(ValueError):
                validate("routes", bad)

    def test_continuous_parking(self):
        log = "".join(f"AUDIT arrival city{i} True (0,0)\n" for i in range(11))
        for trial in range(3):
            log += f"AUDIT WanAn {trial} True (0,0)\nAUDIT B1 {trial} True (0,0)\n"
        log += "AUDIT midBay True gap 3.21 clear True\nAUDIT COMPLETE\n"
        validate("contacts", log)
        clock = "AUDIT driveClock True seconds 115.2\n"
        validate("audit", clock + log)
        for bad in (log, clock + log.replace("B1 2 True", "B1 2 False"),
                    clock + log.replace("clear True", "clear False"),
                    clock + log.replace("city10", "city1")):
            with self.assertRaises(ValueError):
                validate("audit", bad)

    def test_report_markers(self):
        for name, text in (
            ("orchard", "SHOP COMPLETE"),
            ("market", "AUDIT retail high True low True"),
            ("driveplus", "PLUS COMPLETE failures=0"),
            ("contacts", "AUDIT COMPLETE"),
            ("local", "LOCAL COMPLETE failures=1"),
            ("roam", "ROAM walk False\nROAM COMPLETE"),
        ):
            with self.assertRaises(ValueError):
                validate(name, text)


class SnapshotTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name).resolve()
        self.clone = self.root / "copy"
        self.clone.mkdir()
        (self.clone / ".managed-copy").write_text(str(self.root))
        for name in ub.INPUTS:
            (self.root / name).mkdir(parents=True)
        self.asset = self.root / "Project/Assets/未提交.cs"
        self.asset.write_text("first")

    def test_sync(self):
        shadow = self.clone / self.asset.relative_to(self.root)
        cache = self.clone / "Project/Library"
        cache.mkdir(parents=True)
        (cache / "keep").touch()
        self.asset.with_suffix(".cs.meta").write_text("guid")
        first = ub.sync(self.root, self.clone)
        shadow.write_text("build")
        self.assertEqual(self.asset.read_text(), "first")
        self.asset.unlink()
        self.assertNotEqual(first, ub.sync(self.root, self.clone))
        self.assertFalse(shadow.exists())
        self.assertEqual(shadow.with_suffix(".cs.meta").read_text(), "guid")
        self.assertTrue((cache / "keep").exists())

    def test_changing_snapshot(self):
        with (
            patch.object(ub, "fingerprint", side_effect=range(10)),
            self.assertRaisesRegex(RuntimeError, "changed"),
        ):
            ub.sync(self.root, self.clone)

    def test_linked_destination(self):
        (self.clone / "Project").symlink_to(self.root / "Project")
        with self.assertRaisesRegex(RuntimeError, "Linked"):
            ub.sync(self.root, self.clone)
        self.assertTrue(self.asset.exists())

    def test_reject_old_player(self):
        path = self.root / "TianfuLife.app/Contents/MacOS/TianfuLife"
        path.parent.mkdir(parents=True)
        path.touch()
        with self.assertRaisesRegex(RuntimeError, "reuse"):
            ub.build(self.clone, "Mac", self.root, self.root)

    def test_player_startup_exception_stops_run(self):
        log = self.root / "player.log"
        script = "from pathlib import Path; import time; Path('player.log').write_text('ArgumentException: null vehicle'); time.sleep(30)"
        with self.assertRaisesRegex(RuntimeError, "null vehicle"):
            ub.run_process(
                [sys.executable, "-c", script], self.root, self.root / "stdout", 5, player_log=log
            )

    def test_play_failure_restores_editor(self):
        editor = object.__new__(ue.Editor)
        editor.begin = Mock()
        editor.idle = Mock()
        editor.cmd = Mock(return_value={"path": ue.SCENE, "isDirty": False, "isActive": True})
        editor.wait = Mock(return_value={"frameCount": 1})
        editor.status = Mock(return_value={"playMode": "playing"})
        editor.capture = Mock(side_effect=RuntimeError("no image"))
        editor.evidence = Mock()
        with self.assertRaisesRegex(RuntimeError, "no image"):
            editor.play()
        editor.cmd.assert_called_with("editor.playmode", "stop")
        editor.wait.assert_called_with("stopped")

    def test_blank_scene_is_not_replaced(self):
        editor = object.__new__(ue.Editor)
        editor.begin = Mock()
        editor.cmd = Mock(return_value={"path": "", "isActive": True, "isDirty": True})
        with self.assertRaisesRegex(RuntimeError, "Chengdu"):
            editor.play()
        editor.cmd.assert_called_once_with("scene", "list_open")

    def test_empty_and_missing_frames(self):
        path = self.root / "blank.png"
        with self.assertRaises(FileNotFoundError):
            ue.check_frame(path)
        Image.new("RGB", (128, 128)).save(path)
        with self.assertRaisesRegex(RuntimeError, "blank"):
            ue.check_frame(path)

    def run_fake(self, error=None, final="input"):
        args = argparse.Namespace(action="build", files=[], open=False)
        with (
            patch.object(dev, "ROOT", self.root),
            patch.object(dev, "workspace", return_value=contextlib.nullcontext(self.clone)),
            patch.object(dev, "sync", return_value="input"),
            patch.object(dev, "build", side_effect=error, return_value=self.root / "player"),
            patch.object(dev, "check", return_value={}) as check,
            patch.object(dev, "fingerprint", return_value=final),
            contextlib.redirect_stdout(io.StringIO()),
            contextlib.redirect_stderr(io.StringIO()),
        ):
            run = dev.Run(args, 3, ["driveplus"])
            self.assertEqual(run.execute(args), 1)
            return json.loads(run.path.read_text()), check.call_count

    def test_build_failure_skips_player(self):
        data, count = self.run_fake(RuntimeError("build failed"))
        self.assertEqual(count, 0)
        self.assertEqual(data["steps"]["driveplus"]["status"], "not_run")
        self.assertEqual(data["status"], "failed")

    def test_stale_report(self):
        data, count = self.run_fake(final="new")
        self.assertEqual(count, 1)
        self.assertEqual(data["status"], "stale")


if __name__ == "__main__":
    unittest.main()
