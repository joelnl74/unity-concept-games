"""Run with python -B Tools/Orangutan/test_build.py. No Unity, GitHub or network required."""
import os
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch
from zipfile import ZipFile

import build


class PlaytestTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)
        self.out = self.root / "archive.zip"
        self.player = self.root / "player"
        self.player.mkdir()
        self.label = "abcdef123456"
        (self.player / "playtest-id.txt").write_text(self.label)

        (self.player / "playtest-mode.txt").write_text("relay")

    def test_no_unlabelled_build(self):
        mode = self.player / "playtest-mode.txt"
        mode.unlink()
        with self.assertRaisesRegex(RuntimeError, "network mode"):
            build.network_mode(self.player)

    def test_reject_unrecognized_mode(self):
        (self.player / "playtest-mode.txt").write_text("production")
        with self.assertRaisesRegex(RuntimeError, "network mode"):
            build.network_mode(self.player)

    def test_local_instructions_have_no_online_invite(self):
        self.populate()
        (self.player / "playtest-mode.txt").write_text("local-only")
        build.package(self.player, "Windows", self.out, self.label)
        with ZipFile(self.out) as z:
            self.assertIn(b"-osLocal", z.read("PLAY.txt"))
            self.assertNotIn(b"Copy invite", z.read("PLAY.txt"))

    def populate(self):
        for name in ("Orangutan.exe", "UnityPlayer.dll", "Orangutan_Data/boot.config",
                     "Game.pdb", "Stuff_BackUpThisFolder_ButDontShipItWithYourGame/a.txt",
                     "DoNotShip/test.txt"):
            f = self.player / name
            f.parent.mkdir(parents=True, exist_ok=True)
            f.write_text("fixture")

    def test_windows_layout(self):
        self.populate()
        build.package(self.player, "Windows", self.out, self.label)
        with ZipFile(self.out) as z:
            self.assertEqual(set(z.namelist()), {"Orangutan.exe", "UnityPlayer.dll",
                              "Orangutan_Data/boot.config", "PLAY.txt", "playtest-id.txt", "playtest-mode.txt"})
            self.assertIn(b"Copy invite", z.read("PLAY.txt"))

    def test_existing_zip_is_safe(self):
        self.populate()
        self.out.write_bytes(b"keep")
        with self.assertRaises(RuntimeError):
            build.package(self.player, "Windows", self.out, self.label)
        self.assertEqual(self.out.read_bytes(), b"keep")

    def test_wrong_stamp(self):
        self.populate()
        with self.assertRaisesRegex(RuntimeError, "expected ID"):
            build.package(self.player, "Windows", self.out, "other")

    def test_incomplete_player(self):
        for target in build.TARGETS:
            with self.assertRaisesRegex(RuntimeError, "Incomplete"):
                build.package(self.player, target, self.out, self.label)

    def test_mac_packaging_contract(self):
        app = self.player / "Orangutan.app"
        (app / "Contents/MacOS").mkdir(parents=True)
        (app / "Contents/Info.plist").touch()
        def fake(*args):
            if args[0] == "/usr/bin/ditto":
                self.assertIn("--keepParent", args)
                with ZipFile(args[-1], "w") as z:
                    z.writestr("Orangutan.app/Contents/Info.plist", "fixture")
        with patch.object(build, "run", side_effect=fake) as calls:
            build.package(self.player, "macOS", self.out, self.label, True)
            self.assertEqual([c.args[0] for c in calls.call_args_list],
                             ["codesign", "xcrun", "spctl", "/usr/bin/ditto"])
        with ZipFile(self.out) as z:
            self.assertIn("Orangutan.app/Contents/Info.plist", z.namelist())

    def test_dispatch_main(self):
        with patch.object(build, "run") as call:
            build.request("Both")
            self.assertEqual(call.call_args.args, ("gh", "workflow", "run", build.WORKFLOW,
                                                  "--ref", "main", "-f", "platform=Both"))

    def test_wrong_branch(self):
        with patch.object(build, "preflight", return_value="version"), \
             patch.dict(os.environ, {"GITHUB_ACTIONS":"true", "GITHUB_REF":"refs/heads/other"}), \
             patch("sys.argv", ["build.py", "--target", "Windows"]):
            with self.assertRaisesRegex(RuntimeError, "Only main"):
                build.main()

    def test_wrong_revision(self):
        with patch.object(build, "preflight", return_value="version"), \
             patch.object(build, "commit", return_value="deadbeef" * 5), \
             patch.dict(os.environ, {"GITHUB_ACTIONS":"true", "GITHUB_REF":"refs/heads/main",
                                     "GITHUB_SHA":"12345678" * 5}), \
             patch("sys.argv", ["build.py", "--target", "macOS"]):
            with self.assertRaisesRegex(RuntimeError, "Checkout differs"):
                build.main()


if __name__ == "__main__":
    unittest.main()
