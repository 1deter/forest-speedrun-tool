"""Tests for scripts/all-blueprints.py: the places and the comparison, without a game (T-1586).

    python scripts/tests/test_all_blueprints.py
"""
import importlib.util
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

    def test_what_was_wrong_before_is_not_news(self):
        tree, tree2 = row("tree", (3, 0, 3)), row("tree far", (3, 0, 3))
        base = A.differences(things(tree), things(tree2))
        now = A.differences(things(tree, row()), things(tree2))
        self.assertEqual([(d[0], d[1].mesh) for d in A.news(base, now)], [("missing", "log")])

    def test_one_of_many_at_one_place_is_named(self):
        ds = A.differences(things(row(), row(), row("rope")), things(row()))
        self.assertEqual(A.line_of(ds), "2 missing (log, rope)")


class Report(unittest.TestCase):
    def test_from_the_files(self):
        with tempfile.TemporaryDirectory() as tmp:
            folder = Path(tmp)

            def put(name, who, stage, *rows):
                (folder / ("%s.%s.%s.txt" % (name, who, stage))).write_text("\n".join(rows), encoding="utf-8")

            for name in ("Wall", "WallEx"):
                for who in ("run", "now", "fresh"):
                    put(name, who, "before", row("tree"))
                    put(name, who, "built", row("tree"), row())
                    put(name, who, "used", row("tree"), row(p=(0.4, 0, 0)))
            put("WallEx", "fresh", "used", row("tree"), row())
            (folder / "results.json").write_text(json.dumps({"when": "x", "version": "v", "kinds": {
                "Wall": {}, "WallEx": {}, "Roof": {"fail": "FAIL no blueprint | there"}, "Bed": {}}}), encoding="utf-8")
            text = A.report(folder)
            self.assertIn("4 kinds, 1 the same in every look, 1 differ, 1 not built", text)
            self.assertIn("| WallEx | save loaded again: used | 1 moved (log) |", text)
            self.assertIn("| Roof | FAIL no blueprint / there |", text)
            self.assertIn("| Bed | not looked at in a replay |", text)
            self.assertIn("The same: Wall.", text)


if __name__ == "__main__":
    unittest.main()
