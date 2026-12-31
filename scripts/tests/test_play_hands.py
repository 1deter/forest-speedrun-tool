"""scripts/play-hands.py on stand-ins: nothing loads before a look, a piece's answer comes back, a step is put back.

    python scripts/tests/test_play_hands.py
"""
import contextlib
import importlib.util
import io
import sys
import tempfile
import threading
import types
import unittest
from pathlib import Path
from unittest import mock

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent))
import e2e  # noqa: E402


def load(name):
    spec = importlib.util.spec_from_file_location(name.replace("-", "_"), str(HERE.parent / (name + ".py")))
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod


H, P = load("play-hands"), load("play-round")
L = e2e.slot_look


class Game:
    LIST = "  #-77 TitleSceneMain/TitleScreen/Menu/Panel - SP Save slots/Slots/DynamicAspectRatioContainer/Button - Slot 5/UILabel - Slot Num  [inactive]"

    def __init__(self):
        self.lines = []

    def run(self, *lines, **k):
        self.lines += lines
        return [types.SimpleNamespace(cmd=l, error="no" if l == "refused" else None, lines=[self.LIST if "LoadSaveSlotInfo" in l else "TitleScreen #-12"]) for l in lines]


class Hands(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.box = H.Box(self.tmp.name)
        self.box.empty()
        self.game = Game()

    def guarded(self, answer, pids):
        """e2e.load_slot's guard over the stand-in; what follows it is counted as a load."""
        loads, shots, box = [], [], self.box

        def shot(_, g, to):
            shots.append(to.stem)
            if answer:
                threading.Timer(0.1, box.write, (answer, "")).start()
        was, L.LOOK_FOR = L.LOOK_FOR, 1
        self.addCleanup(setattr, L, "LOOK_FOR", was)
        look = L.Looker(e2e, box, pids, shot)
        return lambda: (look(self.game), loads.append(1)), loads, shots

    def test_whose_files_and_site(self):
        """Both files on an empty site, or with --run-file round 1's: the run file alone, at the title, its categories kept."""
        for given, number, files, site in ((["--alone"], "35", "both", False), (["--run-file", "--slot", "5"], "1", "run", True)):
            p, went = load("play-round"), []
            p.main = lambda a, p=p, went=went: went.append((a, p.find_round(int(a[0])))) or 0
            was, H.play_round = H.play_round, lambda p=p: p
            try:
                self.assertEqual(H.main(list(given)), 0)
            finally:
                H.play_round = was
            args, mod = went[0]
            self.assertEqual(args, [number] + [a for a in given if a != "--run-file"])
            self.assertEqual((mod.FILES, bool(mod.SITE), getattr(mod, "START", "") == "title"), (files, site, site))
            self.assertEqual((len(mod.STEPS), mod.STEPS[0][4]), (1, "--alone" in given))

    def test_nothing_loads_unseen(self):
        for answer in ("no", None):
            fn, loads, _ = self.guarded(answer, lambda: [1])
            self.box.write("ok", "")        # an old answer is no answer
            with self.assertRaises(e2e.Abort), contextlib.redirect_stdout(io.StringIO()):
                fn()
            self.assertEqual(loads, [])

    def test_one_look_a_start(self):
        run = [1]
        fn, loads, shots = self.guarded("ok", lambda: list(run))
        fn()
        fn()
        self.assertEqual(shots, ["slots-1"])
        run[0] = 2
        fn()
        self.assertEqual((shots, len(loads)), (["slots-1", "slots-2"], 3))
        self.assertEqual([l.split(" ")[-1] for l in self.game.lines if l.startswith("call #-77 ")], ["true", "false"] * 2)

    def test_no_slot_list_no_load(self):
        fn, loads, shots = self.guarded("ok", lambda: [1])
        self.game.LIST = "0 object(s)"
        with self.assertRaises(e2e.Abort):
            fn()
        self.assertEqual((loads, shots), ([], []))

    def test_every_load_asks(self):
        """e2e.load_slot asks before the slot is picked; a step that loads by another way asks itself."""
        t = types.SimpleNamespace(game=self.game)
        with mock.patch.object(e2e, "in_game", lambda g: False), mock.patch.object(e2e, "look_first", side_effect=e2e.Abort("no")):
            with self.assertRaises(e2e.Abort), contextlib.redirect_stdout(io.StringIO()):
                t.log = mock.Mock()
                e2e.load_slot(t)
        self.assertFalse([l for l in self.game.lines if "OnSlotSelection" in l])
        for f in sorted((HERE.parent.parent / "tests" / "rounds").glob("*.py")):
            text = f.read_text(encoding="utf-8")
            if "LoadSlotWithoutMenu" in text or "load_save(" in text:
                self.assertRegex(text, r"look_first\(r|in_save\(r\)", f.name)

    def test_pieces(self):
        r = P.Round(self.game, None, Path(self.tmp.name), lambda *a: None, 35)
        r.step = "h"

        def a_step(r):
            r.undo("put it back")
            r.undo("refused")
            r.stop("why")
        r.shared = lambda name: types.SimpleNamespace(STEPS=[("4e", "", [], a_step, False)])
        with contextlib.redirect_stdout(io.StringIO()):
            t = threading.Thread(target=H.hands(P, self.box), args=(r,))
            t.start()
            first = H.give(self.box, "x = 2\nb('player')\nshow('two', x)")
            second = H.give(self.box, "show(x)\nstep('10_enemies', '4e')\nnone")
            self.box.write("end", "")
            t.join(10)
        self.assertFalse(t.is_alive())
        self.assertIn("player -> TitleScreen #-12\ntwo 2", first)
        self.assertIn("2\n", second)
        self.assertIn("stopped: why", second)
        self.assertIn("NameError", second)
        self.assertIn("put it back", self.game.lines)
        self.assertIn("refused: no", second)
        self.assertEqual([l["step"] for l in r.lines], ["10-4e", "10-4e", "h2"])

    def test_at_the_title_the_list_is_looked_at_first(self):
        for title, asks in ((True, 1), (False, 0)):
            r = P.Round(self.game, None, Path(self.tmp.name), lambda *a: None, 1)
            played = []
            self.box.empty()
            self.box.write("end", "")
            r._line = lambda *a, **k: played.append(a)
            with mock.patch.object(e2e, "look_first") as look, contextlib.redirect_stdout(io.StringIO()):
                H.hands(P, self.box, title)(r)
            self.assertEqual((look.call_count, len(played)), (asks, 1))
            with mock.patch.object(e2e, "look_first", side_effect=e2e.Abort("no")), contextlib.redirect_stdout(io.StringIO()):
                if title:       # an account's saves: no piece is played
                    with self.assertRaises(e2e.Abort):
                        H.hands(P, self.box, title)(r)

    def test_a_piece_that_restarts_the_game(self):
        fn, loads, _ = self.guarded(None, lambda: [1])
        L.LOOK_FOR = 20
        r = P.Round(self.game, None, Path(self.tmp.name), lambda *a: None, 35)
        r.step, r.again = "h", fn
        with contextlib.redirect_stdout(io.StringIO()):
            hands = threading.Thread(target=H.hands(P, self.box), args=(r,))
            hands.start()
            asked = H.give(self.box, "r.again()\nshow('on')")
            self.assertEqual(loads, [])
            self.box.answer("ok")
            answer = H.give(self.box)
            self.box.write("end", "")
            hands.join(10)
        self.assertIn("LOOK at", asked)
        self.assertIn("play-hands.py more", asked)
        self.assertEqual((answer.strip(), len(loads)), ("on", 1))


if __name__ == "__main__":
    unittest.main()
