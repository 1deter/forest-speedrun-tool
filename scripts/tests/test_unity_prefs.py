"""scripts/unity_prefs.py: the game's settings come back byte for byte, also after a play that was cut off."""
import contextlib
import importlib.util
import io
import os
import struct
import sys
import tempfile
import time
import unittest
from pathlib import Path
from unittest import mock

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


    def test_the_apps_copy_is_not_the_authors_setting(self):
        """2026-12-28: a session of the Claude app read 1920x1080 in its own copy of the registry while the real one held 2560x1664."""
        real = {self.W: 2560, self.H: 1664}
        self.small()
        start = lambda: U.SavedWindow(True, self.said.append, "game", key=self.store, folder=self.dir.name, app=lambda: "Claude", real=lambda path, prefix: dict(real))
        w = start()
        self.assertIn("kept is 1920x1080, from the registry copy", self.said[-1])
        self.assertIn("the author's own setting is 2560x1664", self.said[-1])
        self.assertEqual(w.back(True), [])
        w = start()
        real[self.W] = 1920
        self.assertIn("is 1920x1664, it was 2560x1664 before this round", w.back(True)[0])
        self.assertIn("was 1920x1664 before this round, not 2560x1664", start().back(True)[0])
        self.assertIn("LOOK  the author's own saved window size was 1920x1664", self.said[-1])
        real.clear()
        self.assertEqual(start().back(True), [])
        self.assertIn("not read: Windows did not answer", self.said[-1])

    def test_what_windows_answers_from_outside(self):
        answer = mock.Mock(stdout="Screenmanager Resolution Width_h1=2560\r\nScreenmanager Is Fullscreen mode_h3=0\r\nScreenmanager x=\r\n")
        with mock.patch.object(U.subprocess, "run", return_value=answer) as run:
            self.assertEqual(U.outside("Software\\SKS\\TheForest", "Screenmanager "), {self.W: 2560, "Screenmanager Is Fullscreen mode_h3": 0})
        self.assertIn("'\\Software\\SKS\\TheForest'; $r = [wmiclass]'root\\default:StdRegProv'", run.call_args[0][0][-1])
        with mock.patch.object(U.subprocess, "run", side_effect=FileNotFoundError):
            self.assertEqual(U.outside("x", "y"), {})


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


W, H, F = "Screenmanager Resolution Width_h1", "Screenmanager Resolution Height_h2", "Screenmanager Is Fullscreen mode_h3"


def size(w, h, full=0):
    return {W: w, H: h, F: full}


class OwnWindow(unittest.TestCase):
    """The author's own size around starts by hand and e2e.py (I-1285). `real` stands in for their registry."""

    def setUp(self):
        self.folder = tempfile.TemporaryDirectory()
        self.addCleanup(self.folder.cleanup)
        self.real, self.open, self.takes, self.writes = size(2560, 1664), False, True, []
        self.own = U.OwnWindow(self.folder.name, lambda path, prefix: dict(self.real), self.write, lambda: self.open)

    def write(self, path, values):
        self.writes.append(dict(values))
        if self.takes:
            self.real.update(values)
        return True

    def test_the_size_a_test_start_left_is_put_back_and_the_file_goes(self):
        self.assertTrue(self.own.keep()[0])
        self.real.update(size(1920, 1080))
        right, line = self.own.back()
        self.assertTrue(right, line)
        self.assertEqual(self.real, size(2560, 1664))
        self.assertIn("it was 1920x1080", line)
        self.assertEqual(self.writes, [{W: 2560, H: 1664}])   # only what changed
        self.assertFalse(self.own.file.exists())

    def test_nothing_is_written_when_the_size_stayed(self):
        self.own.keep()
        self.assertTrue(self.own.back()[0])
        self.assertEqual(self.writes, [])

    def test_a_second_keep_does_not_take_the_lost_size_for_the_right_one(self):
        self.own.keep()
        self.real.update(size(1920, 1080))
        self.assertIn("2560x1664, not put back yet", self.own.keep()[1])
        self.own.back()
        self.assertEqual(self.real, size(2560, 1664))

    def test_an_open_game_stops_both(self):
        for runs in (True, None):     # None: Windows did not say
            self.open = runs
            self.assertFalse(self.own.keep()[0])
            self.assertFalse(self.own.file.exists())
        self.open = False
        self.own.keep()
        self.real.update(size(1920, 1080))
        for runs in (True, None):
            self.open = runs
            self.assertFalse(self.own.back()[0])
        self.assertEqual(self.writes, [])
        self.assertTrue(self.own.file.exists())

    def test_a_write_that_does_not_take_is_said_and_the_file_stays(self):
        self.own.keep()
        self.real.update(size(1920, 1080))
        self.takes = False
        right, line = self.own.back()
        self.assertFalse(right)
        self.assertIn("NOT back", line)
        self.assertTrue(self.own.file.exists())

    def test_an_old_file_is_not_put_back_and_the_next_keep_says_what_it_held(self):
        self.own.keep()
        past = time.time() - 25 * 3600
        os.utime(self.own.file, (past, past))
        self.real.update(size(1920, 1080))
        self.assertFalse(self.own.back()[0])
        self.assertEqual(self.writes, [])
        right, line = self.own.keep()
        self.assertTrue(right)
        self.assertIn("said 2560x1664: not used", line)
        self.assertIn("LOOK", line)

    def test_a_file_with_anything_else_in_it_reaches_no_command(self):
        for text in ('{"Screenmanager x\'; calc; \'": 1}', '{"Other": 1}', '{"%s": "1"}' % W, '{"%s": -1}' % W, '{"%s": true}' % W, "[]", "{", "{}"):
            self.own.file.write_text(text, encoding="utf-8")
            self.assertFalse(self.own.back()[0], text)
        self.assertEqual(self.writes, [])

    def test_a_size_that_cannot_be_read_is_not_kept(self):
        self.real.clear()
        right, line = self.own.keep()
        self.assertFalse(right)
        self.assertIn("NOT kept", line)

    def test_a_file_that_cannot_be_deleted_is_said_not_raised(self):
        self.own.keep()
        with mock.patch.object(Path, "unlink", side_effect=PermissionError("in use")):
            right, line = self.own.back()
        self.assertFalse(right)
        self.assertIn("could not be deleted", line)

    def test_window_size_says_the_line_and_answers_for_it(self):
        spec = importlib.util.spec_from_file_location("window_size", Path(U.__file__).with_name("window-size.py"))
        tool = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(tool)

        def run(what):
            out = io.StringIO()
            with contextlib.redirect_stdout(out):
                return tool.main([what], self.own), out.getvalue()
        self.assertEqual(run("back")[0], 1)
        self.assertEqual(run("keep")[0], 0)
        self.real.update(size(1920, 1080))
        self.assertEqual(run("show"), (0, "window size: now 1920x1080; kept: 2560x1664\n"))
        self.assertEqual(run("back")[0], 0)
        self.assertEqual(self.real, size(2560, 1664))

    def test_nothing_but_the_games_window_size_is_ever_written(self):
        with mock.patch.object(U.subprocess, "run") as run:
            for path, values in (("Software\\Valve\\Steam", size(1, 1)), (U.SavedWindow.PATH, {"Quality_h1": 1}),
                                 (U.SavedWindow.PATH, {**size(1, 1), "Screenmanager Stereo_h4": 1}), (U.SavedWindow.PATH, {})):
                self.assertRaises(ValueError, U.write_outside, path, values)
        run.assert_not_called()
        self.real["Screenmanager Stereo_h4"] = 0      # another value beside them is neither kept nor put back
        self.own.keep()
        self.real.update({**size(1920, 1080), "Screenmanager Stereo_h4": 7})
        self.own.back()
        self.assertEqual(self.real, {**size(2560, 1664), "Screenmanager Stereo_h4": 7})

    def test_the_command_names_each_value_and_asks_the_service(self):
        with mock.patch.object(U.subprocess, "run", return_value=mock.Mock(returncode=0)) as run:
            self.assertTrue(U.write_outside(U.SavedWindow.PATH, size(2560, 1664)))
        said = run.call_args[0][0][-1]
        self.assertIn("root\\default:StdRegProv", said)
        self.assertIn("'\\Software\\SKS\\TheForest'", said)
        self.assertIn("SetDWORDValue($u, $k, '%s', [uint32]2560)" % W, said)


if __name__ == "__main__":
    unittest.main()
