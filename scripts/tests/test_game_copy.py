"""Tests for scripts/game_root.py and scripts/game-copy.py (T-0641): which game a checkout drives, and
making a second copy without touching the install.

    python scripts/tests/test_game_copy.py
"""
import importlib.util
import os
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
            with open(full, encoding="latin-1") as f:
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
        with open(os.path.join(self.game, "TheForest_Data", "globalgamemanagers"), "wb") as f:
            f.write(b"\1\2" * 9 + C.product_bytes("TheForest") + b"TheForest tail")
        self.home = os.path.join(self.tmp, "home")
        self.saves = os.path.join(self.home, "AppData", "LocalLow", "SKS", "TheForest")
        put(self.saves, "7656/SinglePlayer/Slot1/__RESUME__", "one")
        put(self.saves, "7656/SinglePlayer/Slot3/info", "three")
        put(self.saves, "7656/SinglePlayer/Slot1.deter-backup/__RESUME__", "old")
        patch = mock.patch.dict(os.environ, {"HOME": self.home, "USERPROFILE": self.home})
        patch.start()
        self.addCleanup(patch.stop)
        put(self.game, "BepInEx/config/com.deter.forestoverlay.cfg", "[Site]\nToken = SECRET\n")

    def make(self, **kw):
        return C.make(self.game, kw.pop("dest", self.dest), kw.pop("number", 2), checkout=self.checkout,
                      checkouts=kw.pop("checkouts", []), **kw)


class Which(Base):
    def test_no_file_is_the_environment_then_the_default(self):
        with mock.patch.dict(os.environ, {"FOREST_ROOT": "X"}):
            self.assertEqual(G.game_root(self.checkout), "X")
        with mock.patch.object(G, "user_env", return_value=None):
            self.assertEqual(G.game_root(self.checkout), G.DEFAULT)

    def test_the_file_beats_the_environment(self):
        put(self.checkout, G.FILE, "\ufeffC:\\Forest Copies\\2\r\n")
        with mock.patch.dict(os.environ, {"FOREST_ROOT": "X"}):
            self.assertEqual(G.game_root(self.checkout), "C:\\Forest Copies\\2")

    def test_lock_per_game(self):
        self.assertEqual(G.lock_name(self.game), "game")
        self.make()
        self.assertEqual(G.lock_name(self.dest), "game-2")
        import loop
        self.assertIn("game-2", loop.LOCK_NAMES)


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
        self.assertEqual(G.read_file(self.checkout), os.path.abspath(self.dest))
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

    def test_refuses_another_copys_number(self):
        other, copy = os.path.join(self.tmp, "other"), os.path.join(self.tmp, "copy-a")
        put(copy, G.COPY_MARKER, "2")
        put(other, G.FILE, copy + "\n")
        self.refused("already drives", checkouts=[other])
        self.assertIsNone(C.taken_by([other], 3))

    def test_use_aims_another_checkout_at_a_copy_nobody_drives(self):
        self.make()
        second = os.path.join(self.tmp, "second")
        put(second, ".git", "gitdir: elsewhere")
        both = [self.checkout, second]
        with self.assertRaisesRegex(C.CopyError, "already drives"):
            C.use(self.dest, checkout=second, checkouts=both)
        os.remove(os.path.join(self.checkout, G.FILE))
        C.use(self.dest, checkout=second, checkouts=both)
        C.use(self.dest, checkout=second, checkouts=both)  # its own file never blocks it
        self.assertEqual(G.read_file(second), os.path.abspath(self.dest))
        with self.assertRaisesRegex(C.CopyError, "no test copy"):
            C.use(self.game, checkout=second, checkouts=[])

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
            C.make(self.dest, os.path.join(self.tmp, "3"), 3, checkout=self.checkout, checkouts=[])


class OwnSaves(Base):
    def managers(self, game):
        with open(os.path.join(game, "TheForest_Data", "globalgamemanagers"), "rb") as f:
            return f.read()

    def test_a_copy_gets_its_own_name_and_the_slots(self):
        before, install = tree(self.saves), self.managers(self.game)
        self.make()
        self.assertEqual(tree(self.saves), before)
        self.assertEqual(self.managers(self.game), install)
        mine = self.managers(self.dest)
        self.assertEqual(len(mine), len(install))
        self.assertIn(b"\x09\0\0\0TheFores2\0\0\0", mine)
        self.assertTrue(mine.endswith(b"TheForest tail"))  # only PlayerSettings' own field
        self.assertEqual(os.path.basename(G.saves_dir(self.dest)), "TheFores2")
        self.assertEqual(tree(G.saves_dir(self.dest)), {"7656/SinglePlayer/Slot1/__RESUME__": "one",
                                                       "7656/SinglePlayer/Slot3/info": "three"})
        self.assertEqual(G.saves_dir(self.game), self.saves)
        self.assertEqual(G.copy_number(self.dest), 2)

    def test_use_separates_a_copy_made_before_and_keeps_its_saves_after(self):
        self.make()
        shutil.rmtree(G.saves_dir(self.dest))
        shutil.copy(os.path.join(self.game, "TheForest_Data", "globalgamemanagers"), os.path.join(self.dest, "TheForest_Data"))
        put(self.dest, G.COPY_MARKER, "2\nmade by an older game-copy.py\n")
        self.assertIn("THE AUTHOR'S", C.status(self.checkout))
        C.use(self.dest, checkout=self.checkout, checkouts=[])
        self.assertNotIn("THE AUTHOR'S", C.status(self.checkout))
        slot = "7656/SinglePlayer/Slot1/__RESUME__"
        put(G.saves_dir(self.dest), slot, "played")
        C.use(self.dest, checkout=self.checkout, checkouts=[])
        self.assertEqual(tree(G.saves_dir(self.dest))[slot], "played")

    def test_an_unexpected_file_is_not_changed(self):
        path = os.path.join(self.game, "TheForest_Data", "globalgamemanagers")
        for data in (b"nothing here", C.product_bytes("TheForest") * 2):
            with open(path, "wb") as f:
                f.write(data)
            with self.assertRaisesRegex(C.CopyError, "not once"):
                C.rename_product(self.game, "TheFores2")
            self.assertEqual(self.managers(self.game), data)


if __name__ == "__main__":
    unittest.main()
