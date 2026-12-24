"""Tests for scripts/all-blueprints.py: the places and the comparison, without a game (T-1586).

    python scripts/tests/test_all_blueprints.py
"""
import contextlib
import importlib.util
import io
import json
import os
import tempfile
import unittest
from pathlib import Path

HERE = os.path.dirname(os.path.abspath(__file__))
_spec = importlib.util.spec_from_file_location("all_blueprints", os.path.join(HERE, "..", "all-blueprints.py"))
A = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(A)


def row(mesh="log", p=(0, 0, 0), mats="wood", q=(0, 0, 0, 1), s=(1, 1, 1), layer=21, sort="mesh", shadow=0, root="Wall"):
    return "|".join(str(x) for x in (sort, mesh, 10, mats) + tuple(p) + tuple(q) + tuple(s) + (layer, shadow, root))


def things(*rows):
    return A.things("\n".join(rows))


def whats(run, replay):
    return sorted(d[0] for d in A.differences(things(*run), things(*replay)))


class Places(unittest.TestCase):
    def field(self, y=lambda x, z: 60.0):
        return [(float(x), float(z), y(x, z)) for x in range(-120, 121, 6) for z in range(-120, 121, 6)]

    def test_apart(self):
        kinds = [("Tower", "T", 400, 43.0), ("Church", "C", 300, 33.0)] + [("k%d" % i, "p", 3, 4.0) for i in range(12)]
        got = A.plots(self.field(), kinds, (0, 0), 6)
        self.assertEqual(len(got), 14)
        room = {k[0]: A.LARGE if k[3] > A.SMALL_WIDTH else A.SMALL for k in kinds}
        for a in got:
            for b in got:
                if a < b:
                    far = max(abs(got[a][0] - got[b][0]), abs(got[a][1] - got[b][1]))
                    self.assertGreaterEqual(far, (room[a] + room[b]) / 2, (a, b))

    def test_not_in_the_sea_nor_on_a_cliff(self):
        got = A.plots(self.field(lambda x, z: 20.0 if x < 0 else 60.0), [("a", "", 1, 2.0)], (-60, 0), 6)
        self.assertGreaterEqual(got["a"][0], 12)
        self.assertEqual(A.plots(self.field(lambda x, z: 60.0 + 2 * x), [("a", "", 1, 2.0)], (0, 0), 6), {})

    def test_kinds_once(self):
        self.assertEqual(A.kinds_of("Wall|W|6|7.5\nWall|W|6|7.5\nRoof||0|0\nbad"), [("Wall", "W", 6, 7.5), ("Roof", "", 0, 0.0)])


class Differences(unittest.TestCase):
    def test_the_same_in_another_order(self):
        a, b = row(p=(1, 0, 0)), row(p=(1.02, 0, 0), mats="bark")
        self.assertEqual(whats([a, b], [b, a]), [])

    def test_each_kind_of_fault(self):
        self.assertEqual(whats([row()], []), ["missing"])
        self.assertEqual(whats([], [row()]), ["too much"])
        self.assertEqual(whats([row()], [row(p=(0.5, 0, 0))]), ["moved"])
        self.assertEqual(whats([row()], [row(p=(5, 0, 0))]), ["missing", "too much"])
        self.assertEqual(whats([row()], [row(q=(0, 0.7071, 0, 0.7071))]), ["turned"])
        self.assertEqual(whats([row()], [row(q=(0, 0, 0, -1))]), [])      # the same turn
        self.assertEqual(whats([row()], [row(s=(1, 1, 2))]), ["size"])
        self.assertEqual(whats([row()], [row(mats="black")]), ["material"])
        self.assertEqual(whats([row()], [row(layer=0)]), ["layer"])
        self.assertEqual(whats([row()], [row(shadow=1)]), ["shadow"])

    def test_a_mirrored_log_is_the_same_whichever_way_it_is_written(self):
        # Mirrored along x is mirrored along y and half a turn round z.
        self.assertEqual(whats([row(s=(-1, 1, 2))], [row(s=(1, -1, 2), q=(0, 0, 1, 0))]), [])
        self.assertEqual(whats([row(s=(-1, 1, 2))], [row(s=(1, 1, 2))]), ["turned"])
        self.assertEqual(whats([row(s=(-1, 1, 2))], [row(s=(-1, 1, 3))]), ["size"])
        self.assertEqual(whats([row()], [row(q=(0, 0, 1, 0))]), ["turned"])

    def test_what_was_wrong_before_is_not_news(self):
        tree, tree2 = row("tree", (3, 0, 3)), row("tree far", (3, 0, 3))
        base = A.differences(things(tree), things(tree2))
        now = A.differences(things(tree, row()), things(tree2))
        self.assertEqual([(d[0], d[1].mesh) for d in A.news(base, now)], [("missing", "log")])

    def test_a_building_shown_too_early_is_named(self):
        tree, wall = things(row("tree", (3, 0, 3), root="Trees")), things(row())
        base = A.differences(tree, tree + wall)
        self.assertEqual([d[1].mesh for d in A.too_early(base, tree, [tree + wall])], ["log"])
        self.assertEqual(A.too_early(base, tree, [tree]), [])      # not of the building: a rabbit

    def test_something_stands(self):
        tree = things(row("tree", root="Trees"))
        self.assertFalse(A.stands(tree, tree + things(row(root="Ghost_Wall(Clone)"))))
        self.assertTrue(A.stands(tree, tree + things(row(root="WallBuilt(Clone)"))))

    def test_one_of_many_at_one_place_is_named(self):
        ds = A.differences(things(row(), row(), row("rope")), things(row()))
        self.assertEqual(A.line_of(ds), "2 missing (log, rope)")


class Report(unittest.TestCase):
    def test_from_the_files(self):
        with tempfile.TemporaryDirectory() as tmp:
            folder = Path(tmp)

            def put(name, who, stage, *rows):
                (folder / ("%s.%s.%s.txt" % (name, who, stage))).write_text("\n".join(rows), encoding="utf-8")

            for who in ("run", "now"):
                put("Chair", who, "before", *([row("tree")] + ([row("seat")] if who == "now" else [])))
                put("Chair", who, "built", row("tree"), row("seat"))
            for name in ("Wall", "WallEx"):
                for who in ("run", "now", "fresh"):
                    put(name, who, "before", row("tree"))
                    put(name, who, "built", row("tree"), row())
                    put(name, who, "used", row("tree"), row(p=(0.4, 0, 0)))
            put("WallEx", "fresh", "used", row("tree"), row())
            (folder / "results.json").write_text(json.dumps({"when": "x", "version": "v", "kinds": {
                "Wall": {}, "WallEx": {}, "Chair": {"use": "used: FAIL x y"}, "Roof": {"fail": "FAIL no blueprint | there"}, "Bed": {}}}), encoding="utf-8")
            text = A.report(folder)
            self.assertIn("5 kinds, 1 the same in every look, 2 differ, 1 not built", text)
            self.assertIn("| WallEx | save loaded again: used | 1 moved (log) |", text)
            self.assertIn("| Roof | FAIL no blueprint / there |", text)
            self.assertIn("| Bed | not looked at in a replay |", text)
            self.assertIn("The same: Wall.", text)
            self.assertIn("| Chair | all still standing: before | 1 too much (seat) |", text)
            self.assertIn("| Chair | used: FAIL x y |", text)

    def test_stones_the_game_clears_are_not_the_replays_fault(self):
        with tempfile.TemporaryDirectory() as tmp:
            folder = Path(tmp)
            (folder / "Rain.own.before.txt").write_text("\n".join([row("bone", root="Bone_PickUp(Clone)"), row("rock", root="Rock_Dynamic(Clone)"), row("door")]), encoding="utf-8")
            (folder / "Rain.own.after.txt").write_text("", encoding="utf-8")
            (folder / "sizes.txt").write_text("nk|100|4096|1024\nbad\ns|9|10240|5120\n", encoding="utf-8")
            (folder / "results.json").write_text(json.dumps({"when": "x", "version": "v", "kinds": {"Rain": {}}}), encoding="utf-8")
            text = A.report(folder)
            self.assertIn("| Rain | 1 missing (door) |", text)
            self.assertIn("as the game itself clears them: Rain 2.", text)
            self.assertLess(text.index("| s | 9 | 10 | 5.0 |"), text.index("| nk | 100 | 4 | 1.0 |"))


class Bridge:
    """Answers as the game's bridge does; what is built is one log, and its replay is black."""
    def __init__(self):
        self.t, self.watching, self.built, self.sent = 0.0, False, False, []

    def mod(self, name):
        return "M[%s]" % name

    def pos(self):
        return (0.0, 60.0, 0.0)

    def get(self, _target, path):
        for end, v in (("_camOn", str(self.watching)), (".Status", "running"), ("Duration", "%.2f" % (self.t + 1)), ("_shown", "True")):
            if path.endswith(end):
                return v
        return "Best"

    def run(self, *lines, **_kw):
        return [self.answer(l) for l in lines]

    def answer(self, line):
        b, f = A.e2e.Block(line), line.split()
        self.sent.append(line)
        self.t += 0.1
        text = "ok"
        if "ToggleReplayCamera" in line:
            self.watching = not self.watching
        if line == "status":
            b.lines = ["player (1.0, 60.0, 2.0)"]
            return b
        if f[0] == "get":
            b.lines = ["Elapsed = %.2f  (Single)" % self.t]
            return b
        what = f[2] if f[0] == "call" else ""
        if what == "Kinds":
            Path(f[-1]).write_text("Wall||0|0\nBed|B|3|4\n")
        if what == "Heights":
            Path(f[-1]).write_text("\n".join("%d|%d|60" % (x, z) for x in range(-60, 61, 6) for z in range(-60, 61, 6)))
        if what == "Spikes":
            text = "1 frame(s) of 20 ms or more: 24 ms (frame 7)"
        if what == "Build":
            self.built = True
            text = "nothing left to finish"
        if what == "Make":
            self.built = False
        if what in ("Use", "Cost"):
            Path(f[-1]).write_text("used: x")
        if what == "Drawn":
            there = not f[-1].endswith("before.txt") and not f[-1].endswith("blueprint.txt")
            Path(f[-1]).write_text("\n".join([row("tree", root="Trees")] + ([row(mats="black" if self.watching else "wood", root="WallBuilt")] if there else [])))
        b.lines = ['X returned "%s"' % text]
        return b


class Log:
    def mark(self):
        return 0

    def wait(self, _pattern, _mark, _timeout, _what=None):
        return A.re.match("(.*)", "12.3")


class Drive(unittest.TestCase):
    def test_a_run_and_its_replays(self):
        with tempfile.TemporaryDirectory() as tmp:
            g, was = Bridge(), {n: getattr(A.e2e, n) for n in ("in_game", "to_title", "load_slot", "segments", "CONFIG")}
            A.e2e.in_game = lambda _g: True
            A.e2e.to_title = A.e2e.load_slot = lambda *_a: None
            A.e2e.segments = lambda _t, text: self.assertIn("id       = " + A.SPOT, text)
            A.e2e.CONFIG = Path(tmp)
            try:
                a = type("Args", (), {"frames": False, "slot": 1, "only": None, "at": None, "reach": 60})
                t = type("T", (), {"game": g, "log": Log()})
                with contextlib.redirect_stdout(io.StringIO()):
                    A.Test(t, Path(tmp), a).everything()
            finally:
                for n, v in was.items():
                    setattr(A.e2e, n, v)
            text = A.report(Path(tmp))
            self.assertIn("2 kinds, 0 the same in every look, 2 differ, 0 not built", text)
            self.assertIn("save loaded again: used", text)
            self.assertIn("after a jump back: used", text)
            self.assertIn("1 material (log)", text)
            self.assertFalse(g.watching)
            self.assertLess(g.sent.index("select " + A.SPOT), g.sent.index("go " + A.SPOT))

    def test_the_frame_times_by_a_base(self):
        with tempfile.TemporaryDirectory() as tmp:
            g, was = Bridge(), {n: getattr(A.e2e, n) for n in ("in_game", "to_title", "load_slot", "segments")}
            A.e2e.in_game = lambda _g: True
            A.e2e.to_title = A.e2e.load_slot = A.e2e.segments = lambda *_a: None
            try:
                a = type("Args", (), {"frames": True, "slot": 1, "only": None, "at": None, "reach": 60})
                with contextlib.redirect_stdout(io.StringIO()) as said:
                    A.Test(type("T", (), {"game": g, "log": Log()}), Path(tmp), a).everything()
            finally:
                for n, v in was.items():
                    setattr(A.e2e, n, v)
            data = json.loads((Path(tmp) / "results.json").read_text(encoding="utf-8"))
            self.assertEqual([len(data["frames"][k]) for k in ("on", "off")], [4, 4])
            self.assertIn("with the recorder", said.getvalue())
            self.assertFalse(any("ToggleReplayCamera" in s for s in g.sent))
            # The recorder is on again, however it ended.
            self.assertTrue([s for s in g.sent if "_recordBuildings" in s][-1].endswith("true"))


if __name__ == "__main__":
    unittest.main()
