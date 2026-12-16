"""Tests for scripts/parity-drive.py's pure parts (T-0533 round 2): the step plans,
the sampler's state.txt, menu scaling, the run-mode log check.

    python scripts/tests/test_parity_drive.py
"""
import importlib.util
import os
import unittest

HERE = os.path.dirname(os.path.abspath(__file__))
_spec = importlib.util.spec_from_file_location("parity_drive", os.path.join(HERE, "..", "parity-drive.py"))
D = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(D)


class Plans(unittest.TestCase):
    def test_p1_vanilla_goes_through_the_menu(self):
        p = D.plan("P1", "vanilla")
        self.assertEqual(p[0], ("label", "P1"))
        self.assertIn(("menu_load",), p)
        self.assertNotIn(("key", "f7"), p)
        self.assertEqual(p[-1], ("hold", "main"))

    def test_p1_tool_presses_the_restart_key(self):
        p = D.plan("P1", "tool")
        self.assertIn(("key", "f7"), p)
        self.assertNotIn(("menu_load",), p)

    def test_p2_vanilla_exits_to_the_menu_and_continues(self):
        p = D.plan("P2", "vanilla")
        labels = [s[1] for s in p if s[0] == "label"]
        self.assertEqual(labels, ["P2a", "P2"])
        i = p.index(("label", "P2"))
        self.assertEqual(p[i + 1:i + 4], [("pause_exit",), ("wait_title",), ("menu_load",)])
        self.assertEqual(p[-2], ("wait_load", "P2"))

    def test_p2_tool_restarts_in_game(self):
        p = D.plan("P2", "tool")
        i = p.index(("label", "P2"))
        self.assertEqual(p[i + 1], ("key", "f7"))
        self.assertNotIn(("pause_exit",), p)

    def test_later_paths_refused(self):
        for path in ("P7", "P9", "P11"):
            with self.assertRaises(D.DriveError):
                D.plan(path, "vanilla")
        with self.assertRaises(D.DriveError):
            D.plan("P1", "observer")

    def test_p3_both_sides_go_through_the_title(self):
        for side, start in (("vanilla", ("menu_load",)), ("tool", ("key", "f7"))):
            p = D.plan("P3", side)
            i = p.index(("label", "P3"))
            self.assertEqual(p[i + 1:i + 4], [("pause_exit",), ("wait_title",), start])
            self.assertEqual(p[-2:], [("wait_load", "P3"), ("hold", "main")])
            self.assertEqual(p[0], ("label", "P3a"))

    def test_p4_dies_by_the_named_action(self):
        v = D.plan("P4", "vanilla")
        t = D.plan("P4", "tool")
        for p in (v, t):
            i = p.index(("label", "P4"))
            self.assertEqual(p[i + 1], ("action", "die"))   # the label is written before the death
            self.assertEqual(p[-2], ("wait_load", "P4"))
        # vanilla: the capture, then back by the menu; the tool's Reload save on death loads by itself
        self.assertEqual(v[v.index(("action", "die")) + 1:v.index(("action", "die")) + 5],
                         [("settle", "death"), ("pause_exit",), ("wait_title",), ("menu_load",)])
        self.assertEqual(t[t.index(("action", "die")) + 1], ("wait_load", "P4"))
        self.assertNotIn(("pause_exit",), t)

    def test_tool_death_paths_start_from_the_slot(self):
        # a run from a run spot holds no slot to reload (T-0552): the tool's P4 / P5 Continue the slot
        for path in ("P4", "P5"):
            t = D.plan(path, "tool")
            self.assertIn(("menu_load",), t)
            self.assertNotIn(("key", "f7"), t)
            self.assertEqual(D.DEATH_CFG[path][0], "ReloadSave")
        self.assertEqual(D.DEATH_CFG["P4"][1], "true")
        self.assertEqual(D.DEATH_CFG["P5"][1], "false")

    def test_p5_vanilla_dies_twice_to_the_title(self):
        v = D.plan("P5", "vanilla")
        i = v.index(("label", "P5"))
        self.assertEqual(v[i + 1:i + 6], [("action", "die"), ("settle", "death"), ("action", "die"),
                                          ("wait_title",), ("menu_load",)])
        self.assertEqual(v[-2:], [("wait_load", "P5"), ("hold", "main")])
        t = D.plan("P5", "tool")
        self.assertEqual(t[t.index(("label", "P5")) + 1:], [("action", "die"), ("wait_load", "P5"), ("hold", "main")])

    def test_p8_walks_in_and_out(self):
        for side, start in (("vanilla", ("menu_load",)), ("tool", ("key", "f7"))):
            p = D.plan("P8", side)
            self.assertEqual(p[:3], [("label", "P8"), ("wait_title",), start])
            self.assertEqual(p[3:], [("wait_load", "P8"), ("settle", "cave"), ("walk", "in"), ("settle", "inside"),
                                     ("walk", "out"), ("hold", "main")])
        self.assertEqual(D.WALK["in"][0], "w")
        self.assertEqual(D.WALK["out"][0], "s")

    def test_tool_start_menu_is_vanilla_input(self):
        # round 4: the run file alone has no run spot and no bridge - the tool side starts by the menu,
        # and every path's steps are vanilla's but the death paths (the run file's own reload)
        for path in ("P1", "P2", "P3", "P6", "P8"):
            self.assertEqual(D.plan(path, "tool", "menu"), D.plan(path, "vanilla"))
            self.assertNotIn(("key", "f7"), D.plan(path, "tool", "menu"))
        for path in ("P4", "P5"):
            self.assertEqual(D.plan(path, "tool", "menu"), D.plan(path, "tool"))
        with self.assertRaises(D.DriveError):
            D.plan("P1", "tool", "bridge")

    def test_tool_start_menu_refuses_a_spot(self):
        import contextlib
        import io
        out = io.StringIO()
        with contextlib.redirect_stdout(out):
            rc = D.main(["P1", "--side", "tool", "--tool-start", "menu", "--preset", "x.fosave",
                         "--game-root", os.path.join(HERE, "no-such-game")])
        self.assertEqual(rc, 2)
        self.assertIn("no --preset / --select", out.getvalue())

    def test_fixture_resume(self):
        self.assertEqual(D.fixture_resume("a = 1\nresume = QUJD\ndata = x\n"), "QUJD")
        with self.assertRaises(D.DriveError):
            D.fixture_resume("a = 1\ndata = x\n")

    def test_the_fixtures_are_the_notes_hashes(self):
        import hashlib
        want = {"cave-mouth": "df31ae34905a0e1f", "about-to-die": "5db613b16ceb70ae", "vault-door": "902d8201a45903dd"}
        d = os.path.join(HERE, "..", "..", "tools", "ParitySampler", "fixtures")
        for name, h in want.items():
            with open(os.path.join(d, name + ".fosave"), encoding="utf-8") as f:
                r = D.fixture_resume(f.read())
            self.assertEqual(hashlib.sha256(r.encode("ascii")).hexdigest()[:16], h, name)

    def test_p6_holds_idle(self):
        p = D.plan("P6", "vanilla")
        self.assertEqual(p[0], ("label", "P6"))
        self.assertEqual(p[-1], ("hold", "idle"))
        self.assertEqual(D.plan("P6", "tool")[-1], ("hold", "idle"))


class Spot(unittest.TestCase):
    PRESET = "ForestOverlay savestate 1\nname = x\nposition = 895.31 100.30 348.87\nresume = QUJD\ndata = eHl6\n"

    def test_block_from_a_preset(self):
        b = D.spot_block("t0533-parity", self.PRESET)
        self.assertIn("[segment]\nid       = t0533-parity\n", b)
        self.assertIn("spawn    = 895.31 100.30 348.87 0.00 0.00\n", b)
        self.assertIn("run      = Any%\n", b)

    def test_capture_refused(self):
        with self.assertRaises(D.DriveError):
            D.spot_block("x", self.PRESET.replace("resume = QUJD\n", ""))
        with self.assertRaises(D.DriveError):
            D.spot_block("x", self.PRESET.replace("position = 895.31 100.30 348.87\n", ""))

    def test_the_real_preset(self):
        path = os.path.join(HERE, "..", "..", "tests", "e2e", "states", "normal.fosave")
        with open(path, encoding="utf-8") as f:
            self.assertIn("spawn    = 895.31 100.30 348.87", D.spot_block("x", f.read()))

    def test_refused_install_removes_nothing(self):
        # checker 2026-12-03: a spot left from an earlier drive is refused - and must not be deleted by the clean-up
        calls = []

        class FakeSide:
            SAMPLER_NAME = "ParitySampler.dll"

            @staticmethod
            def side(_root):
                return "tool"

        class FakeGame:
            def __init__(self, _root, log=print):
                self.sdir = HERE

            def running(self):
                return False

            def cfg_text(self):
                return ""

            def install_spot(self, _preset):
                raise D.DriveError("t0533-parity.txt exists already")

            def close(self):
                calls.append("close")

            def remove_spot(self):
                calls.append("remove_spot")

        old = (D._load, D.Game, D.os.path.isfile)
        D._load, D.Game = (lambda name, file: FakeSide), FakeGame
        D.os.path.isfile = lambda p: True
        try:
            import contextlib, io
            with contextlib.redirect_stdout(io.StringIO()):
                code = D.main(["P1", "--side", "tool", "--preset", "x.fosave", "--game-root", HERE])
        finally:
            D._load, D.Game, D.os.path.isfile = old
        self.assertEqual(code, 1)
        self.assertNotIn("remove_spot", calls)

    def test_cfg_value(self):
        cfg = "[General]\nOnDeath = no\n\n[Deaths]\n## text\n# Default value: GameDeath\nOnDeath = ReloadSave\n"
        self.assertEqual(D.cfg_value(cfg, "Deaths", "OnDeath"), "ReloadSave")
        self.assertEqual(D.cfg_value(cfg, "General", "OnDeath"), "no")
        self.assertIsNone(D.cfg_value(cfg, "Deaths", "Missing"))


class State(unittest.TestCase):
    TEXT = "scene=ForestMain_v08\nloaded=true\nsince_load=37.4\nheavies=2\nload_index=1\nfile=20261202-211543-P1-s3-L1.jsonl\nframe=14150\n"

    def test_parse(self):
        s = D.parse_state(self.TEXT)
        self.assertEqual(s["scene"], "ForestMain_v08")
        self.assertIs(s["loaded"], True)
        self.assertAlmostEqual(s["since_load"], 37.4)
        self.assertEqual(s["heavies"], 2)
        self.assertEqual(s["frame"], 14150)

    def test_title_state(self):
        s = D.parse_state("scene=TitleScene\nloaded=false\nsince_load=-1\nheavies=0\nfile=\n")
        self.assertIs(s["loaded"], False)
        self.assertEqual(s["since_load"], -1.0)
        self.assertEqual(s["file"], "")

    def test_sample_file_match(self):
        s = D.parse_state(self.TEXT)
        self.assertTrue(D.sample_file_for(s, "P1", 3))
        self.assertFalse(D.sample_file_for(s, "P1", 1))
        self.assertFalse(D.sample_file_for(s, "P2", 3))
        self.assertFalse(D.sample_file_for(D.parse_state("loaded=false\nfile=x-P1-s3-L1.jsonl"), "P1", 3))


class Input(unittest.TestCase):
    def test_scale(self):
        self.assertEqual(D.scale((930, 740), (1920, 1200)), (930, 740))
        self.assertEqual(D.scale((930, 740), (960, 600)), (465, 370))

    def test_slots(self):
        self.assertEqual(D.slot_point(3), (930, 740))
        with self.assertRaises(D.DriveError):
            D.slot_point(6)

    def test_run_mode_line(self):
        log = "a\n[Info   :ForestOverlay] Run mode: attempt 1 started (Any% from 'x')\n"
        self.assertTrue(D.run_mode_started(log, 0))
        self.assertFalse(D.run_mode_started(log, 2))
        self.assertFalse(D.run_mode_started("Run mode: 'x' (Any%) - starting a run.", 0))


class CrashSite(unittest.TestCase):
    # The seven vanilla-style games read live over the bridge (tasks/notes/T-0533.md, P12):
    # (the second the plane began, the site it drew).
    LIVE = [(1797025676, 7), (1797026185, 10), (1797026234, 9), (1797026418, 8),
            (1797026447, 6), (1797026487, 4), (1797026698, 7)]

    def test_the_formula_gives_every_live_pair(self):
        for second, site in self.LIVE:
            self.assertEqual(D.site_for_second(second), site, second)

    def test_next_second_finds_a_second_that_draws_the_site(self):
        s = D.next_second_for_site(4, 1797026400)
        self.assertEqual(D.site_for_second(s), 4)
        self.assertGreaterEqual(s, 1797026400)
        self.assertLessEqual(s, 1797026487)   # the live pair: site 4 at ..6487
        for x in range(1797026400, s):
            self.assertNotEqual(D.site_for_second(x), 4)   # the first one

    def test_every_site_comes_up_in_a_day(self):
        seen = set(D.site_for_second(1797000000 + i) for i in range(2000))
        self.assertEqual(seen, set(range(12)))

    def test_a_site_out_of_range_is_refused(self):
        with self.assertRaises(D.DriveError):
            D.next_second_for_site(12, 0)


if __name__ == "__main__":
    unittest.main()
