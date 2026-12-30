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

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent))
import e2e  # noqa: E402


def load(name):
    spec = importlib.util.spec_from_file_location(name.replace("-", "_"), str(HERE.parent / (name + ".py")))
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod


H, P = load("play-hands"), load("play-round")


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
        loads, shots = [], []

        class R:
            def __init__(self, *a):
                pass

            def shot(self, name):
                shots.append(name)
                if answer:
                    threading.Timer(0.1, self_box.write, (answer, "")).start()
        self_box = self.box
        was, H.LOOK_FOR = H.LOOK_FOR, 1
        self.addCleanup(setattr, H, "LOOK_FOR", was)
        here = lambda g: False
        old, e2e.in_game = e2e.in_game, here
        self.addCleanup(setattr, e2e, "in_game", old)
        fake = types.SimpleNamespace(Round=R)
        return H.guard(fake, self.box, lambda t, *a: loads.append(a), pids), types.SimpleNamespace(game=self.game, log=None), loads, shots

    def test_nothing_loads_unseen(self):
        for answer in ("no", None):
            fn, t, loads, _ = self.guarded(answer, lambda: [1])
            self.box.write("ok", "")        # an old answer is no answer
            with self.assertRaises(e2e.Abort), contextlib.redirect_stdout(io.StringIO()):
                fn(t, 5)
            self.assertEqual(loads, [])

    def test_one_look_a_start(self):
        run = [1]
        fn, t, loads, shots = self.guarded("ok", lambda: list(run))
        fn(t, 5)
        fn(t, 5)
        self.assertEqual(shots, ["slots-1"])
        run[0] = 2
        fn(t, 5)
        self.assertEqual((shots, len(loads)), (["slots-1", "slots-2"], 3))
        self.assertEqual([l.split(" ")[-1] for l in self.game.lines if l.startswith("call #-77 ")], ["true", "false"] * 2)

    def test_no_slot_list_no_load(self):
        fn, t, loads, shots = self.guarded("ok", lambda: [1])
        self.game.LIST = "0 object(s)"
        with self.assertRaises(e2e.Abort):
            fn(t, 5)
        self.assertEqual((loads, shots), ([], []))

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

    def test_a_piece_that_restarts_the_game(self):
        fn, t, loads, _ = self.guarded(None, lambda: [1])
        H.LOOK_FOR = 20
        r = P.Round(self.game, None, Path(self.tmp.name), lambda *a: None, 35)
        r.step, r.again = "h", lambda: fn(t, 5)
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
