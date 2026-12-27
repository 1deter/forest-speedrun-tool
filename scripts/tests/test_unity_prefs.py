"""scripts/unity_prefs.py: the game's settings come back byte for byte, also after a play that was cut off."""
import os
import struct
import sys
import tempfile
import time
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
import unity_prefs as U

FOV = (4, struct.pack("<d", 95.0))   # a float as Unity stores it: REG_DWORD, 8 bytes


class Store:
    """Stands in for the registry; `deaf` = names whose writes are lost."""

    def __init__(self, values, deaf=()):
        self.values, self.deaf = dict(values), deaf

    def __call__(self, path):
        return self

    def __enter__(self):
        return self

    def __exit__(self, *_):
        pass

    def names(self):
        return list(self.values)

    def read(self, name):
        return self.values[name]

    def all(self):
        return dict(self.values)

    def write(self, name, kind, data):
        if name not in self.deaf:
            self.values[name] = (kind, data)

    def delete(self, name):
        del self.values[name]


class Window(unittest.TestCase):
    """T-2201: rounds on the copy left 1920x1080 saved instead of the author's size (2026-12-27)."""
    W, H = "Screenmanager Resolution Width_h1", "Screenmanager Resolution Height_h2"

    def setUp(self):
        self.dir = tempfile.TemporaryDirectory()
        self.addCleanup(self.dir.cleanup)
        self.said = []
        self.store = Store({self.W: self.dword(2560), self.H: self.dword(1664), "Fov": FOV})

    @staticmethod
    def dword(n):
        return 4, struct.pack("<I", n)

    def round(self, install="game-2", closed=True, plays=()):
        return U.SavedWindow(closed, self.said.append, install, lambda name: name in plays, self.store, self.dir.name)

    def small(self):
        self.store.values.update({self.W: self.dword(1920), self.H: self.dword(1080), "Fov": (4, b"\1" * 8)})

    def size(self):
        return struct.unpack("<II", self.store.values[self.W][1] + self.store.values[self.H][1])

    def files(self):
        return sorted(p.name for p in Path(self.dir.name).iterdir())

    def test_the_size_comes_back_and_nothing_else(self):
        w = self.round()
        self.small()
        self.assertEqual(w.back(True), [])
        self.assertEqual((self.size(), self.store.values["Fov"], self.files(), self.said), ((2560, 1664), (4, b"\1" * 8), [], []))

    def test_a_killed_round_is_put_right_by_the_next(self):
        self.round()
        self.small()
        w = self.round()
        self.assertEqual(self.size(), (2560, 1664))      # before the game starts
        self.assertIn("cut off", self.said[0])
        self.small()
        self.assertEqual(w.back(True), [])
        self.assertEqual((self.size(), self.files()), ((2560, 1664), []))

    def test_an_open_game_waits(self):
        w = self.round()
        self.assertEqual(self.round("game", closed=False).back(False), [])     # found open: nothing kept, nothing written
        self.small()
        self.assertIn("goes back when", w.back(False)[0])
        self.assertEqual((self.size(), len(self.files())), ((1920, 1080), 1))
        self.round(closed=False)
        self.assertIn("left the game's saved window size", self.said[-1])

    def test_a_game_left_open_as_found_may_still_save_another(self):
        w = self.round()
        self.assertEqual(w.back(False), [])
        self.small()        # as it closes
        self.round()
        self.assertEqual(self.size(), (2560, 1664))

    def test_beside_another_round(self):
        first = self.round("game")
        self.small()                       # its step's size, as the other install's round starts
        second = self.round("game-2", plays=("game",))
        self.assertEqual(first.back(True) + second.back(True), [])
        self.assertEqual((self.size(), self.files()), ((2560, 1664), []))

    def test_a_file_left_in_the_other_install_is_only_named(self):
        self.round("game")
        self.store.values[self.W] = self.dword(3000)      # chosen since
        self.assertIn("was 3000x1664 before this round, not the author's 2560x1664", self.round("game-2").back(True)[0])
        self.assertEqual(self.size(), (3000, 1664))
        self.assertIn("2560x1664", self.said[0])
        self.assertIn("LOOK  the game's saved window size was 3000x1664", self.said[-1])   # at the start, before anything is played

    def test_an_unreadable_file_is_named_and_kept_aside(self):
        name = U.SavedWindow.FILE % "game-2"
        (Path(self.dir.name) / name).write_text("{")
        self.assertEqual(self.round().back(True), [])
        self.assertIn("nothing that can be read", self.said[0])
        self.assertEqual(self.files(), [name.replace(".json", ".old")])

    def test_an_old_file_is_no_truth(self):
        self.round()
        self.small()
        old = time.time() - (U.OLD_HOURS + 1) * 3600
        os.utime(str(Path(self.dir.name) / self.files()[0]), (old, old))
        self.assertIn("was 1920x1080 before this round", self.round().back(True)[0])
        self.assertEqual(self.size(), (1920, 1080))
        self.assertIn("over 24 hours old): it holds 2560x1664", self.said[0])

    def test_what_cannot_be_done_is_said(self):
        w = self.round()
        self.small()
        self.store.deaf = (self.W,)
        self.assertIn("is not back", w.back(True)[0])
        self.assertEqual(len(self.files()), 1)
        self.store = Store({"Fov": FOV})
        self.assertIn("could not be kept", self.round("game").back(True)[0])

    def test_full_screen_is_not_the_authors_either(self):
        name = "Screenmanager Is Fullscreen mode_h3"
        self.store.values[name] = self.dword(0)
        self.assertEqual(self.round().back(True), [])
        self.store.values[name] = self.dword(1)
        self.assertIn("was 2560x1664 full screen before", self.round().back(True)[0])


class Prefs(unittest.TestCase):
    def setUp(self):
        self.dir = tempfile.TemporaryDirectory()
        self.addCleanup(self.dir.cleanup)
        self.file = Path(self.dir.name) / "kept.json"
        self.was = {"Fov": FOV, "Volume": (4, b"\x05\0\0\0"), "Keys": (3, b"\0\xffa"), "Empty": (3, b"")}

    def keep(self, store):
        return U.keep("Software\\X", self.file, store)

    def test_comes_back_whole(self):
        s = Store(self.was)
        back, line = self.keep(s)
        self.assertEqual(line, "")
        s.values.update(Fov=(4, b"\0" * 8), New=(4, b"\1\0\0\0"))
        del s.values["Keys"]
        back()
        self.assertEqual(s.values, self.was)
        self.assertFalse(self.file.exists())

    def test_cut_off(self):
        s = Store(self.was)
        self.keep(s)
        s.values["Fov"] = (4, b"\0" * 8)
        back, line = self.keep(s)
        self.assertIn("cut off", line)
        back()
        self.assertEqual(s.values, self.was)

    def test_file_stays_when_a_value_does_not_come_back(self):
        s = Store(self.was, deaf=("Fov",))
        back, _ = self.keep(s)
        s.values["Fov"] = (4, b"\0" * 8)
        with self.assertRaisesRegex(OSError, "Fov"):
            back()
        self.assertTrue(self.file.exists())

    def test_refuses(self):
        with self.assertRaises(OSError):
            self.keep(Store({}))
        self.assertFalse(self.file.exists())
        self.keep(Store(self.was))
        os.utime(self.file, (time.time() - 30 * 3600,) * 2)
        with self.assertRaisesRegex(OSError, "hours old"):
            self.keep(Store(self.was))
        self.file.write_text("[1]", encoding="utf-8")
        with self.assertRaisesRegex(OSError, "can't be read"):
            self.keep(Store(self.was))


if __name__ == "__main__":
    unittest.main()
