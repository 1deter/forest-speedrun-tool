"""Tests for scripts/game_root.py and scripts/game-copy.py (T-0641): which game a checkout drives, and
making a second copy without touching the install.

    python scripts/tests/test_game_copy.py
"""
import importlib.util
import os
import re
import shutil
import sys
import tempfile
import unittest
from unittest import mock

SCRIPTS = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
sys.path.insert(0, SCRIPTS)
import game_root as G  # noqa: E402

_spec = importlib.util.spec_from_file_location("game_copy_under_test", os.path.join(SCRIPTS, "game-copy.py"))
C = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(C)


def put(root, path, text="x"):
    full = os.path.join(root, *path.split("/"))
    os.makedirs(os.path.dirname(full), exist_ok=True)
    with open(full, "w", encoding="utf-8") as f:
        f.write(text)


def tree(root):
    out = {}
    for folder, _, files in os.walk(root):
        for name in files:
            full = os.path.join(folder, name)
            with open(full, encoding="utf-8") as f:
                out[os.path.relpath(full, root).replace(os.sep, "/")] = f.read()
    return out


class Base(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.mkdtemp(prefix="game-copy-")
        self.addCleanup(shutil.rmtree, self.tmp, True)
        self.game = os.path.join(self.tmp, "The Forest")
        self.dest = os.path.join(self.tmp, "copies", "2")
        self.checkout = os.path.join(self.tmp, "worktree")
        put(self.checkout, ".git", "gitdir: elsewhere")  # a worktree's .git is a file
        for path in ("TheForest.exe", "winhttp.dll", "TheForest_Data/level1", "TheForest_Data/output_log.txt",
                     "2026-12-19_005604/crash.dmp", "BepInEx/core/BepInEx.dll", "BepInEx/LogOutput.log",
                     "BepInEx/plugins/ForestOverlay.dll", "BepInEx/patchers/ForestOverlay.Updater.dll",
                     "BepInEx/config/BepInEx.cfg", "BepInEx/config/ForestOverlay/segments/mine.txt",
                     "BepInEx/config/ForestOverlay/uploads/attempts/sent.txt"):
            put(self.game, path)
        put(self.game, "BepInEx/config/com.deter.forestoverlay.cfg", "[Site]\nToken = SECRET\n")

    def make(self, **kw):
        return C.make(self.game, kw.pop("dest", self.dest), kw.pop("number", 2), 4, checkout=self.checkout,
                      checkouts=kw.pop("checkouts", []), **kw)


class Which(Base):
    def test_no_file_is_the_environment_then_the_default(self):
        with mock.patch.dict(os.environ, {"FOREST_ROOT": "X"}):
            self.assertEqual(G.game_root(self.checkout), "X")
        with mock.patch.object(G, "user_env", return_value=None):
            self.assertEqual(G.game_root(self.checkout), G.DEFAULT)
        self.assertEqual(G.slot(self.checkout), 1)

    def test_the_file_beats_the_environment(self):
        put(self.checkout, G.FILE, "\ufeffC:\\Forest Copies\\2\r\nslot = 4\r\n")
        with mock.patch.dict(os.environ, {"FOREST_ROOT": "X"}):
            self.assertEqual(G.game_root(self.checkout), "C:\\Forest Copies\\2")
        self.assertEqual(G.slot(self.checkout), 4)

    def test_lock_per_game(self):
        self.assertEqual(G.lock_name(self.game), "game")
        self.make()
        self.assertEqual(G.lock_name(self.dest), "game-2")
        import loop
        self.assertIn("game-2", loop.LOCK_NAMES)


class MayPlay(Base):
    """T-2617: which install and which settings a test may start."""

    def test_the_install(self):
        self.assertIn("add --main", G.wrong_install(self.game))
        self.assertIsNone(G.wrong_install(self.game, main=True))
        put(self.dest, G.COPY_MARKER, "2")
        self.assertIsNone(G.wrong_install(self.dest))
        self.assertIn("copy 2", G.wrong_install(self.dest, main=True))

    def test_the_settings(self):
        bridge = "[Diagnostics]\nTestBridge = true\n"
        self.assertEqual(G.settings_faults(C.CONFIG), [])             # a copy's own
        self.assertEqual(G.settings_faults("\ufeff" + bridge), [])    # every send is off until asked for
        self.assertEqual(len(G.settings_faults(None)), 1)
        self.assertEqual(G.settings_faults(None, bridge=False), [])
        self.assertEqual(G.settings_faults("[Other]\nTestBridge = true\n"), ["[Diagnostics] TestBridge is off"])
        for key in ("SendProblems", "SpeedrunSend", "SendRuns", "SendRunAttempts"):
            faults = G.settings_faults(bridge + "[Site]\n# %s = false\n%s = True\nUrl = https://forest.deter.cloud\nToken = abc\n" % (key, key))
            self.assertEqual(len(faults), 1, key)
            self.assertIn(key + " is on", faults[0])
            self.assertNotIn("abc", faults[0])
        own = bridge + "[Site]\nSendRuns = true\nSendRunAttempts = true\nUrl = http://127.0.0.1:5099\n"
        self.assertEqual(G.settings_faults(own), [])                  # a round's own website
        self.assertEqual(len(G.settings_faults(own + "SendProblems = true\n")), 1)
        self.assertEqual(len(G.settings_faults(own.replace("127.0.0.1", "127.0.0.1.example.com"))), 2)


class Make(Base):
    def test_copies_the_game_but_no_token_log_or_upload(self):
        before = tree(self.game)
        self.make()
        got = tree(self.dest)
        self.assertEqual(tree(self.game), before)
        for path in ("TheForest.exe", "winhttp.dll", "TheForest_Data/level1", "BepInEx/core/BepInEx.dll",
                     "BepInEx/plugins/ForestOverlay.dll", "BepInEx/patchers/ForestOverlay.Updater.dll",
                     "BepInEx/config/BepInEx.cfg", "BepInEx/config/ForestOverlay/segments/mine.txt"):
            self.assertIn(path, got)
        for path in ("TheForest_Data/output_log.txt", "2026-12-19_005604/crash.dmp", "BepInEx/LogOutput.log",
                     "BepInEx/config/ForestOverlay/uploads/attempts/sent.txt"):
            self.assertNotIn(path, got)
        self.assertFalse([p for p, text in got.items() if "SECRET" in text])
        cfg = got["BepInEx/config/com.deter.forestoverlay.cfg"]
        self.assertIn("TestBridge = true", cfg)
        self.assertIn("Url = http://127.0.0.1:1", cfg)
        self.assertEqual(got["steam_appid.txt"], "242760")

    def test_aims_this_checkout_at_the_copy(self):
        self.make()
        self.assertEqual(G.read_file(self.checkout), (os.path.abspath(self.dest), 4))
        self.assertIn("test copy 2", C.status(self.checkout))

    def refused(self, why, **kw):
        with self.assertRaisesRegex(C.CopyError, why):
            self.make(**kw)
        self.assertFalse(os.path.exists(os.path.join(self.checkout, G.FILE)))

    def test_refuses_an_existing_folder(self):
        put(self.dest, "theirs.txt")
        self.refused("exists already")
        self.assertEqual(tree(self.dest), {"theirs.txt": "x"})

    def test_refuses_the_main_checkout(self):
        os.remove(os.path.join(self.checkout, ".git"))
        os.makedirs(os.path.join(self.checkout, ".git"))
        self.refused("main checkout")
        self.assertFalse(os.path.exists(self.dest))

    def test_refuses_a_copy_inside_the_game_no_space_and_number_one(self):
        self.refused("outside the game", dest=os.path.join(self.game, "copy"))
        self.refused("GB free", free=1)
        self.refused("starts at 2", number=1)

    def test_refuses_the_installs_slot_and_another_copys_number_or_slot(self):
        with self.assertRaisesRegex(C.CopyError, "slot 1"):
            C.make(self.game, self.dest, 2, 1, checkout=self.checkout, checkouts=[])
        other, copy = os.path.join(self.tmp, "other"), os.path.join(self.tmp, "copy-a")
        put(copy, G.COPY_MARKER, "2")
        put(other, G.FILE, copy + "\nslot=5\n")
        self.refused("already drives", checkouts=[other])
        self.assertIsNone(C.taken_by([other], 3, 4))
        self.assertEqual(C.taken_by([other], 3, 5), other)

    def test_use_aims_another_checkout_at_a_copy_nobody_drives(self):
        self.make()
        second = os.path.join(self.tmp, "second")
        put(second, ".git", "gitdir: elsewhere")
        frees = 'python "%s" off' % os.path.join(self.checkout, "scripts", "game-copy.py")
        with self.assertRaisesRegex(C.CopyError, "already drives.*" + re.escape(frees)):
            C.use(self.dest, 5, checkout=second, checkouts=[self.checkout, second])
        os.remove(os.path.join(self.checkout, G.FILE))
        C.use(self.dest, 5, checkout=second, checkouts=[self.checkout, second])
        self.assertEqual(G.read_file(second), (os.path.abspath(self.dest), 5))
        C.use(self.dest, 4, checkout=second, checkouts=[self.checkout, second])  # its own file never blocks it
        self.assertEqual(G.slot(second), 4)
        with self.assertRaisesRegex(C.CopyError, "no test copy"):
            C.use(self.game, 4, checkout=second, checkouts=[])

    def test_worktrees_come_from_git_and_a_failing_git_is_said(self):
        repo = os.path.join(self.tmp, "repo")
        os.makedirs(repo)
        with self.assertRaisesRegex(C.CopyError, "cannot list"):
            C.worktrees(repo)
        C.subprocess.run(["git", "init", "-q", repo], check=True)
        self.assertEqual([os.path.realpath(p) for p in C.worktrees(repo)], [os.path.realpath(repo)])

    def test_a_copy_is_not_copied(self):
        self.make()
        with self.assertRaisesRegex(C.CopyError, "test copy itself"):
            C.make(self.dest, os.path.join(self.tmp, "3"), 3, 5, checkout=self.checkout, checkouts=[])


if __name__ == "__main__":
    unittest.main()
