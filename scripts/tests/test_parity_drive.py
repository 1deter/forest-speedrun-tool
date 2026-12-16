"""Tests for scripts/parity-drive.py's pure parts (T-0533 round 2): the step plans,
the sampler's state.txt, menu scaling, the run-mode log check; round 5: P12's plans, rows,
aim, the sample's own record, the tool side's cfg / category and their put-back.

    python scripts/tests/test_parity_drive.py
"""
import importlib.util
import json
import os
import re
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


class P12Plans(unittest.TestCase):
    def test_labels(self):
        self.assertEqual(D.p12_label("P12a"), "P12a")
        self.assertEqual(D.p12_label("P12b", pre=True), "P12b_pre")
        self.assertEqual(D.p12_label("P12c", "first"), "P12c1")
        self.assertEqual(D.p12_label("P12c", "second", "Hard", pre=True), "P12c2_Hard_pre")
        self.assertEqual(D.p12_label("P12a", None, "HardSurvival"), "P12a_HardSurvival")
        for path, shape in (("P12c", None), ("P1", None)):
            with self.assertRaises(D.DriveError):
                D.p12_label(path, shape)
        with self.assertRaises(D.DriveError):
            D.p12_label("P12a", None, "Peaceful")
        # the sampler's Safe keeps letters, digits and _ only, 40 at most
        for d in D.DIFFICULTIES:
            lab = D.p12_label("P12c", "second", d, pre=True)
            self.assertRegex(lab, r"^[A-Za-z0-9_]{1,40}$")

    def test_p12a(self):
        self.assertEqual(D.plan("P12a", "vanilla"), [("label", "P12a"), ("wait_title",), ("new_game",),
                                                     ("wait_load", "P12a"), ("hold_control", "main")])
        self.assertEqual(D.plan("P12a", "tool"), [("label", "P12a"), ("wait_title",), ("start_f7", "tap"),
                                                  ("wait_load", "P12a"), ("hold_control", "main")])
        self.assertEqual(D.plan("P12a", "vanilla", difficulty="Hard")[0], ("label", "P12a_Hard"))

    def test_p12b_resets_mid_run(self):
        v = D.plan("P12b", "vanilla")
        i = v.index(("label", "P12b"))
        self.assertEqual(v[:i], [("label", "P12b_pre"), ("wait_title",), ("new_game",), ("wait_load", "P12b_pre"),
                                 ("hold_control", "pre")])
        self.assertEqual(v[i + 1:], [("pause_exit",), ("wait_title",), ("new_game",), ("wait_load", "P12b"),
                                     ("hold_control", "main")])
        t = D.plan("P12b", "tool")
        i = t.index(("label", "P12b"))
        self.assertEqual(t[2], ("start_f7", "tap"))            # at the title: a tap
        self.assertEqual(t[i + 1:], [("start_f7", "hold"), ("wait_load", "P12b"), ("hold_control", "main")])
        self.assertNotIn(("pause_exit",), t)
        self.assertNotIn(("new_game",), t)

    def test_p12c_first_death_counts(self):
        v = D.plan("P12c", "vanilla", shape="first")
        i = v.index(("label", "P12c1"))
        self.assertEqual(v[i + 1:], [("action", "die"), ("settle", "death"), ("pause_exit",), ("wait_title",),
                                     ("new_game",), ("wait_load", "P12c1"), ("hold_control", "main")])
        t = D.plan("P12c", "tool", shape="first")
        i = t.index(("label", "P12c1"))
        self.assertEqual(t[i + 1:], [("action", "die"), ("wait_load", "P12c1"), ("hold_control", "main")])
        self.assertEqual(t[0], ("label", "P12c1_pre"))

    def test_p12c_second_death_only(self):
        v = D.plan("P12c", "vanilla", shape="second")
        i = v.index(("label", "P12c2"))
        # the game over's own title, no Esc
        self.assertEqual(v[i + 1:], [("action", "die"), ("settle", "death"), ("action", "die"), ("wait_title",),
                                     ("new_game",), ("wait_load", "P12c2"), ("hold_control", "main")])
        t = D.plan("P12c", "tool", shape="second")
        i = t.index(("label", "P12c2"))
        self.assertEqual(t[i + 1:], [("action", "die"), ("settle", "death"), ("action", "die"),
                                     ("wait_load", "P12c2"), ("hold_control", "main")])
        self.assertEqual(D.SHAPE_CFG, {"first": "true", "second": "false"})

    def test_refusals(self):
        with self.assertRaises(D.DriveError):
            D.plan("P12c", "vanilla")                               # no shape
        with self.assertRaises(D.DriveError) as e:
            D.plan("P12a", "tool", difficulty="HardSurvival")       # the Runs tab offers no Hard Survival
        self.assertIn("Hard Survival", str(e.exception))
        D.plan("P12a", "vanilla", difficulty="HardSurvival")        # vanilla has it

    def test_log_checks(self):
        start = "[Info   :ForestOverlay] Run mode: new game start (F7) - Parity new game (T-0533, local) v1, Normal, Geese Lake (planecrashPos14), start state x.\n"
        a1 = "[Info   :ForestOverlay] Run mode: attempt 1 started (Parity ...) - practice locked; x.\n"
        a2 = a1.replace("attempt 1", "attempt 2")
        self.assertEqual(D.log_missing(start + a1, D.p12_log_checks("P12a")), [])
        self.assertEqual(len(D.log_missing(a1, D.p12_log_checks("P12a"))), 1)
        self.assertEqual(len(D.log_missing(start + a1.replace("attempt 1 ", "attempt 10 "), D.p12_log_checks("P12a"))), 1)
        reset = "Run mode: attempt 1 ended - reset - F7 on a new-game start; x.\n"
        self.assertEqual(D.log_missing(start + a1 + reset + start + a2, D.p12_log_checks("P12b")), [])
        self.assertEqual(len(D.log_missing(start + a1 + reset + a2, D.p12_log_checks("P12b"))), 1)   # one F7 start only
        death = ("Run mode: restart on death - Parity, Normal, planecrashPos14.\n"
                 "Run mode: new game start (death) - Parity v1, Normal, Geese Lake (planecrashPos14), start state x.\n")
        self.assertEqual(D.log_missing(start + a1 + death + a2, D.p12_log_checks("P12c", "first")), [])
        self.assertEqual(len(D.log_missing(start + a1 + a2, D.p12_log_checks("P12c", "second"))), 2)

    def test_start_lines(self):
        self.assertEqual(D.start_lines("x\nRun mode: new game start (F7) - Any%\n"), (1, None))
        self.assertEqual(D.start_lines("Run mode: new game start (F7) refused - no category picked.\n"),
                         (0, "no category picked."))


class P12Menu(unittest.TestCase):
    # forest-tester's hover measurements in a 1920x1080 frame (tasks/notes/pr-checks-run49.md 4).
    AT_1080 = {"single_player": (300, 486), "new_game": (240, 488), "Normal": (160, 492), "exit_to_menu": (300, 634)}

    def test_the_rows_are_the_testers_at_1080(self):
        pts = D.menu_points()
        for name, xy in self.AT_1080.items():
            self.assertEqual(D.scale(pts[name], (1920, 1080)), xy, name)

    def test_an_unmeasured_row_is_refused_until_given(self):
        pts = D.menu_points()
        for name in ("Hard", "HardSurvival"):
            with self.assertRaises(D.DriveError) as e:
                D.menu_point(pts, name)
            self.assertIn("--xy %s=" % name, str(e.exception))
        pts = D.menu_points(["Hard=160,615", "new_game=241,543"])
        self.assertEqual(D.menu_point(pts, "Hard"), (160, 615))
        self.assertEqual(pts["new_game"], (241, 543))
        self.assertEqual(D.MENU["new_game"], (240, 542))   # the table itself is not written
        for bad in ("Hard", "Hard=1", "Nope=1,2"):
            with self.assertRaises(D.DriveError):
                D.menu_points([bad])


class P12Aim(unittest.TestCase):
    def test_the_click_is_the_lead_before_a_second_that_draws_the_site(self):
        now = 1797026400.2
        second, at = D.aim_click_time([4], now, 5.0)
        self.assertEqual(D.site_for_second(second), 4)
        self.assertEqual(second, D.next_second_for_site(4, 1797026406))   # the first a click 5.3 s on can reach
        self.assertAlmostEqual(at, second - 5.0)
        self.assertGreaterEqual(at, now + 0.3)

    def test_a_second_too_close_is_skipped(self):
        # 1797026487 draws 4: a click 5 s before it is past at ..6482.5
        second, at = D.aim_click_time([4], 1797026482.5, 5.0)
        self.assertGreater(second, 1797026487)
        self.assertEqual(D.site_for_second(second), 4)
        self.assertEqual(D.aim_click_time([4], 1797026481.0, 5.0)[0], 1797026487)

    def test_any_of_several_sites(self):
        now = 1797026400.0
        second, _at = D.aim_click_time(range(12), now, 3.25)
        self.assertEqual(second, 1797026404)          # every site wanted: the first second reachable
        one = D.aim_click_time([4], now, 3.25)[0]
        two = D.aim_click_time([4, 7], now, 3.25)[0]
        self.assertLessEqual(two, one)
        self.assertIn(D.site_for_second(two), (4, 7))
        with self.assertRaises(D.DriveError):
            D.aim_click_time([12], now, 5.0)

    def test_the_lead_is_the_start_value_then_the_median_measured(self):
        a = D.Aim(5.0, 3.25)
        self.assertEqual((a.lead("fresh"), a.lead("later")), (5.0, 3.25))
        a.add("fresh", 5.4)
        self.assertEqual(a.lead("fresh"), 5.4)
        a.add("fresh", 5.0)
        self.assertAlmostEqual(a.lead("fresh"), 5.2)
        a.add("fresh", 9.0)
        self.assertEqual(a.lead("fresh"), 5.4)
        self.assertEqual(a.lead("later"), 3.25)        # its own list
        a.add("later", 120.0)                          # not a click-to-plane time
        a.add("later", -3.0)
        self.assertEqual(a.lead("later"), 3.25)
        for x in (1, 2, 3, 4, 5, 6, 7):
            a.add("later", float(x))
        self.assertEqual(a.lead("later"), 5.0)         # the last five: 3 4 5 6 7

    def test_parse_sites(self):
        self.assertEqual(D.parse_sites("4"), [4])
        self.assertEqual(D.parse_sites("4,0"), [4, 0])
        self.assertEqual(D.parse_sites(None), [])
        for bad in ("12", "x", "4;0"):
            with self.assertRaises(D.DriveError):
                D.parse_sites(bad)


def p12_file(path, n, site, unix=1797026487, control=True, spaced=False):
    """A sample file's lines as the sampler writes them (no spaces), heavies in between."""
    recs = [{"type": "header", "schema": 1, "side": "vanilla", "path": path, "sample": n},
            {"type": "event", "what": "scene_loaded", "detail": "ForestMain_v08 Single"},
            {"type": "event", "what": "planecrash", "detail": "site=? utc=2026-12-16T06:41:27.4000000Z unix=%d" % unix},
            {"type": "heavy", "seq": "h1", "reason": "load+5", "note": {"type": "event", "what": "control", "detail": "site=11"}}]
    if control:
        recs.append({"type": "event", "what": "control", "detail": "site=%s since_plane=14.000 tsl=16.450 time_of_day=303.38" % site})
    sep = (", ", ": ") if spaced else (",", ":")
    return [json.dumps(r, separators=sep) for r in recs]


class P12Samples(unittest.TestCase):
    def test_sample_info(self):
        for spaced in (False, True):
            i = D.sample_info(p12_file("P12a", 3, 4, spaced=spaced))
            self.assertEqual((i["path"], i["n"], i["site"], i["unix"], i["control"]), ("P12a", 3, 4, 1797026487, True))
            self.assertAlmostEqual(i["plane_utc"], 1797403287.4)
        self.assertEqual(D.p12_problems(i, "vanilla"), [])
        self.assertEqual(D.formula_note(i), "")                           # 1797026487 draws site 4 (live)
        self.assertIn("site 4", D.formula_note(dict(i, site=5)))

    def test_parse_utc(self):
        self.assertEqual(D.parse_utc("1970-01-01T00:00:10.5000000Z"), 10.5)
        self.assertEqual(D.parse_utc("2026-12-16T06:41:27Z"), 1797403287)
        self.assertIsNone(D.parse_utc("x"))
        self.assertIsNone(D.parse_utc(None))

    def test_a_sample_without_control_or_site_is_not_one(self):
        i = D.sample_info(p12_file("P12a", 1, 4, control=False))
        self.assertEqual(D.p12_problems(i, "vanilla"), ["no control event", "no crash site read"])
        i = D.sample_info(p12_file("P12a", 1, "?"))
        self.assertEqual(D.p12_problems(i, "vanilla"), ["no crash site read"])
        i = D.sample_info(p12_file("P1", 1, 4)[:2])                       # a save load: no plane
        self.assertEqual(D.p12_problems(i, "vanilla"), ["no planecrash event", "no control event", "no crash site read"])
        self.assertEqual(D.sample_info(["not json"])["path"], None)

    def test_a_tool_sample_must_sit_at_its_pick(self):
        i = D.sample_info(p12_file("P12a", 1, 4))
        self.assertEqual(D.p12_problems(i, "tool", 4), [])
        self.assertEqual(D.p12_problems(i, "tool", 7), ["site 4 is not the pick 7"])

    def test_counts_and_the_next_number(self):
        infos = [D.sample_info(p12_file("P12a", n, s)) for n, s in ((1, 4), (2, 7), (3, 4))]
        infos.append(D.sample_info(p12_file("P12a", 4, 4, control=False)))     # not a sample
        infos.append(D.sample_info(p12_file("P12b", 9, 0)))
        self.assertEqual(D.site_counts(infos, "P12a"), {4: 2, 7: 1})
        self.assertEqual(D.next_sample_n(infos, "P12a"), 5)
        self.assertEqual(D.next_sample_n(infos, "P12c1"), 1)

    def test_the_tool_mirrors_vanillas_sites_sample_for_sample(self):
        v = [D.sample_info(p12_file("P12a", n, s)) for n, s in ((1, 4), (2, 7), (3, 4), (4, 4), (5, 0))]
        v.append(D.sample_info(p12_file("P12a", 6, 9, control=False)))          # rejected on the vanilla side
        v.append(D.sample_info(p12_file("P12b", 7, 11)))                        # another path
        self.assertEqual(D.mirror_picks(v, [], "P12a"), [(1, 4), (2, 7), (3, 4), (4, 4), (5, 0)])
        self.assertEqual(D.mirror_picks(v, [], "P12a", cover=2), [(1, 4), (2, 7), (3, 4), (5, 0)])
        done = [D.sample_info(p12_file("P12a", 1, 4))]
        self.assertEqual(D.mirror_picks(v, done, "P12a"), [(2, 7), (3, 4), (4, 4), (5, 0)])
        self.assertEqual(D.mirror_picks(v, done, "P12a", cover=2), [(2, 7), (3, 4), (5, 0)])   # the tool's own count
        self.assertEqual(D.mirror_picks(v, [], "P12b"), [(7, 11)])
        # a number driven twice: the later file's site
        self.assertEqual(D.mirror_picks(v + [D.sample_info(p12_file("P12a", 2, 3))], [], "P12a")[1], (2, 3))

    def test_the_markers_are_the_plugins(self):
        src = os.path.join(HERE, "..", "..", "src", "Data", "PlaneSites.cs")
        with open(src, encoding="utf-8") as f:
            markers = re.findall(r'new Site\("(planecrashPos\d+)"', f.read())
        self.assertEqual(tuple(markers), D.SITE_MARKERS)
        self.assertEqual(D.SITE_MARKERS[4], "planecrashPos14")                 # Geese Lake
        self.assertEqual(D.SITE_MARKERS[0], "planecrashPos1")                  # Main Village South


CFG = ("## Settings file was created by plugin ForestOverlay v0.24.471\r\n\r\n[Deaths]\r\n\r\n## What a death does.\r\n"
       "# Setting type: String\r\nOnDeath = GameDeath\r\n\r\n[RunMode]\r\n\r\nCategory = any-newgame-test\r\n\r\n"
       "NewGamePicks = any-newgame-test=Normal planecrashPos2\r\n\r\n[Site]\r\n\r\nSendRuns = true\r\n\r\nUrl = https://x\r\n")


class P12Config(unittest.TestCase):
    def test_cfg_set_replaces_a_line_and_keeps_the_rest(self):
        t = D.cfg_set(CFG, "Site", "SendRuns", "false")
        self.assertEqual(t, CFG.replace("SendRuns = true", "SendRuns = false"))
        self.assertEqual(D.cfg_value(t, "Site", "SendRuns"), "false")
        self.assertEqual(D.cfg_set(t, "Site", "SendRuns", "false"), t)

    def test_cfg_set_adds_a_key_or_a_section(self):
        t = D.cfg_set(CFG, "Site", "SendRunAttempts", "false")
        self.assertEqual(D.cfg_value(t, "Site", "SendRunAttempts"), "false")
        self.assertEqual(D.cfg_value(t, "Site", "Url"), "https://x")
        t = D.cfg_set(CFG, "Deaths", "QuickLoadOnCapture", "false")
        self.assertEqual(D.cfg_value(t, "Deaths", "QuickLoadOnCapture"), "false")
        self.assertIsNone(D.cfg_value(t, "RunMode", "QuickLoadOnCapture"))
        self.assertLess(t.index("QuickLoadOnCapture"), t.index("[RunMode]"))
        t = D.cfg_set(CFG, "Network", "CheckAtStartup", "false")
        self.assertEqual(D.cfg_value(t, "Network", "CheckAtStartup"), "false")
        self.assertTrue(t.startswith(CFG))
        self.assertNotIn("\n", t.replace("\r\n", ""))                          # its line ends kept
        self.assertEqual(D.cfg_value(D.cfg_set("", "A", "b", "1"), "A", "b"), "1")
        self.assertEqual(D.cfg_set("[A]\nb = 0", "A", "c", "1"), "[A]\nb = 0\n\nc = 1\n")

    def test_picks_set_is_the_plugins(self):
        self.assertEqual(D.picks_set("", "parity-newgame", "Normal", "planecrashPos14"), "parity-newgame=Normal planecrashPos14")
        self.assertEqual(D.picks_set("a=Hard planecrashPos2;parity-newgame=Normal planecrashPos1;b=Normal ", "parity-newgame", "Hard", "planecrashPos9"),
                         "a=Hard planecrashPos2;b=Normal ;parity-newgame=Hard planecrashPos9")

    def test_tool_cfg(self):
        t = D.tool_cfg(CFG, "P12a", None, "Normal", 4)
        self.assertEqual(D.cfg_value(t, "RunMode", "Category"), "parity-newgame")
        self.assertEqual(D.cfg_value(t, "RunMode", "NewGamePicks"),
                         "any-newgame-test=Normal planecrashPos2;parity-newgame=Normal planecrashPos14")
        for section, key in (("Site", "SendRuns"), ("Site", "SendRunAttempts"), ("Network", "CheckAtStartup"),
                             ("Network", "RefreshAutomatically")):
            self.assertEqual(D.cfg_value(t, section, key), "false", key)
        self.assertEqual(D.cfg_value(t, "Deaths", "OnDeath"), "GameDeath")      # P12a leaves the deaths alone
        again = D.tool_cfg(t, "P12a", None, "Normal", 0)                        # the next sample's pick
        self.assertEqual(D.cfg_value(again, "RunMode", "NewGamePicks"),
                         "any-newgame-test=Normal planecrashPos2;parity-newgame=Normal planecrashPos1")
        for shape, capture in (("first", "true"), ("second", "false")):
            c = D.tool_cfg(CFG, "P12c", shape, "Hard", 4)
            self.assertEqual(D.cfg_value(c, "Deaths", "OnDeath"), "ReloadSave")
            self.assertEqual(D.cfg_value(c, "Deaths", "QuickLoadOnCapture"), capture)
            self.assertIn("parity-newgame=Hard planecrashPos14", D.cfg_value(c, "RunMode", "NewGamePicks"))

    def test_the_category_is_a_local_new_game_draft(self):
        self.assertIn("id = parity-newgame\n", D.CATEGORY_BLOCK)
        for line in ("start = newgame", "clock = control", "status = draft", "difficulty = any"):
            self.assertIn(line + "\n", D.CATEGORY_BLOCK)
        site = "[category]\r\nid = any-normal\r\nname = Any%\r\n"
        t = D.add_category(site)
        self.assertTrue(t.startswith(site + "\r\n[category]\r\nid = parity-newgame\r\n"))
        self.assertEqual(D.add_category(t), t)                                  # once
        self.assertEqual(D.add_category(""), D.CATEGORY_BLOCK)
        self.assertEqual(D.add_category("[category]\nid = x"), "[category]\nid = x\n\n" + D.CATEGORY_BLOCK)

    def test_f7_is_held_past_the_guard(self):
        self.assertEqual(D.f7_hold(CFG), 1.0)
        self.assertEqual(D.f7_hold(CFG + "\r\n[Hotkeys]\r\n\r\nholdSeconds = 2\r\n"), 2.5)
        self.assertEqual(D.f7_hold("[Hotkeys]\nholdSeconds = 99\n"), 5.5)       # the plugin clamps at 5
        self.assertEqual(D.f7_hold("[Hotkeys]\nholdSeconds = x\n"), 1.0)


class FakeInput:
    def __init__(self):
        self.sent = []

    def main(self, argv):
        self.sent.append(argv)
        return 0


class P12Files(unittest.TestCase):
    def setUp(self):
        import tempfile
        self.root = tempfile.mkdtemp(prefix="parity-drive-")
        self.g = D.Game.__new__(D.Game)
        self.g.root = self.root
        self.g.log = lambda *_a: None
        self.g.cfg = os.path.join(self.root, "BepInEx", "config")
        self.g.sdir = os.path.join(self.g.cfg, "ParitySampler")
        os.makedirs(os.path.join(self.g.cfg, "ForestOverlay", "run-reports"))
        with open(os.path.join(self.g.cfg, D.CFG_FILE), "wb") as f:
            f.write(b"\xef\xbb\xbf" + CFG.encode("utf-8"))

    def tearDown(self):
        import shutil
        shutil.rmtree(self.root, ignore_errors=True)

    def _bytes(self, path):
        with open(path, "rb") as f:
            return f.read()

    def test_the_cfg_and_categories_are_put_back_byte_for_byte(self):
        cfg, cats = self.g.tool_files()
        with open(cats, "wb") as f:
            f.write(b"[category]\r\nid = any-normal\r\n")
        before = self._bytes(cfg), self._bytes(cats)
        self.g.backup_tool_files()
        self.g.write_tool_setup("P12c", "second", "Normal", 4)
        text, bom = self.g.read_text(cfg)
        self.assertTrue(bom)                                                    # the BOM kept
        self.assertEqual(D.cfg_value(text, "RunMode", "Category"), "parity-newgame")
        self.assertEqual(D.cfg_value(text, "Deaths", "QuickLoadOnCapture"), "false")
        self.assertIn(b"id = parity-newgame\r\n", self._bytes(cats))
        self.assertIn(b"id = any-normal\r\n", self._bytes(cats))
        with self.assertRaises(D.DriveError):                                   # a second drive over the first's backup
            self.g.backup_tool_files()
        done = self.g.restore_tool_files()
        self.assertEqual(len(done), 2)
        self.assertEqual((self._bytes(cfg), self._bytes(cats)), before)
        self.assertEqual(sorted(os.listdir(os.path.dirname(cats))), ["categories.txt", "run-reports"])
        self.assertEqual(self.g.restore_tool_files(), [])                       # nothing left to put back

    def test_a_categories_file_the_drive_made_is_removed(self):
        cfg, cats = self.g.tool_files()
        self.g.backup_tool_files()
        self.g.write_tool_setup("P12a", None, "Normal", 0)
        self.assertEqual(self._bytes(cats).decode("utf-8"), D.CATEGORY_BLOCK)
        self.g.restore_tool_files()
        self.assertFalse(os.path.exists(cats))
        self.assertFalse(os.path.exists(cats + D.ABSENT))
        self.assertFalse(os.path.exists(cfg + D.BACKUP))

    def test_no_cfg_is_refused(self):
        os.remove(self.g.tool_files()[0])
        with self.assertRaises(D.DriveError):
            self.g.backup_tool_files()

    def test_run_reports_written_in_the_drive_move_out(self):
        d = os.path.join(self.g.cfg, "ForestOverlay", "run-reports")
        open(os.path.join(d, "attempt-old.txt"), "w").close()
        before = self.g.run_reports()
        open(os.path.join(d, "attempt-new.txt"), "w").close()
        out = os.path.join(self.root, "out")
        self.assertEqual(self.g.move_run_reports(before, out), ["attempt-new.txt"])
        self.assertEqual(os.listdir(os.path.join(out, "run-reports")), ["attempt-new.txt"])
        self.assertEqual(os.listdir(d), ["attempt-old.txt"])

    def test_a_samples_files_are_found_by_its_number(self):
        d = os.path.join(self.g.sdir, "vanilla")
        os.makedirs(d)
        for name in ("20261216-064100-P12b_pre-s2-L1.jsonl", "20261216-064200-P12b-s2-L2.jsonl",
                     "20261216-064300-P12b-s12-L1.jsonl", "20261216-064400-P12b-s2-L1.txt",
                     "20261210-010000-P2-s2-L1.jsonl", "20261216-064500-P12b_Hard-s2-L1.jsonl"):
            open(os.path.join(d, name), "w").close()
        self.assertEqual(self.g.sample_files("vanilla", 2, ("P12b", "P12b_pre")),      # not an older drive's s2
                         ["20261216-064100-P12b_pre-s2-L1.jsonl", "20261216-064200-P12b-s2-L2.jsonl"])
        self.assertEqual(self.g.sample_files("tool", 2, ("P12b",)), [])

    def test_finish_moves_a_good_sample_out_and_a_bad_one_to_rejected(self):
        import argparse
        import contextlib
        import io
        d = os.path.join(self.g.sdir, "tool")
        os.makedirs(d)
        out = os.path.join(self.root, "out")
        args = argparse.Namespace(side="tool", path="P12a", shape=None, difficulty="Normal", out=out)
        log = ("Run mode: new game start (F7) - Parity v1, Normal, Geese Lake (planecrashPos14), start state x.\n"
               "Run mode: attempt 1 started (Parity) - practice locked; x.\n")
        ctx = {"aim": D.Aim()}
        for n, pick, text, want in ((1, 4, log, "tool"), (2, 7, log, os.path.join("rejected", "tool")),
                                    (3, 4, "", os.path.join("rejected", "tool"))):
            name = "20261216-06410%d-P12a-s%d-L1.jsonl" % (n, n)
            with open(os.path.join(d, name), "w", encoding="utf-8") as f:
                f.write("\n".join(p12_file("P12a", n, 4)) + "\n")
            r = {"n": n, "clicks": {"P12a": (1797403282.4, "fresh", None)}, "log": text, "closed": "closed"}
            with contextlib.redirect_stdout(io.StringIO()):
                info, probs = D.finish_p12(self.g, r, args, ctx, "P12a", pick)
            self.assertEqual(info["site"], 4)
            self.assertEqual(bool(probs), want != "tool", probs)
            self.assertTrue(os.path.isfile(os.path.join(out, want, name)), name)
        self.assertEqual(os.listdir(d), [])
        self.assertAlmostEqual(ctx["aim"].lead("fresh"), 5.0, places=3)          # the plane 5 s after the click


class FakeClock:
    def __init__(self, now):
        self.now = now

    def time(self):
        return self.now

    def sleep(self, s):
        self.now += s


class FakeGame:
    """The game as drive_sample sees it (state.txt, the log, input), with no process and no input sent."""

    def __init__(self, side, clock, restart_on=1):
        self.side, self.clock, self.restart_on = side, clock, restart_on
        self.menu = D.menu_points(["Hard=160,615"])
        self.did, self.logs = [], ""
        self.label, self.n, self.loaded, self.loads, self.deaths, self.attempt, self.file = None, 0, False, 0, 0, 0, ""

    def log(self, *_a):
        pass

    def launch(self):
        self.did.append("launch")

    def write_path(self, label, n):
        self.label, self.n = label, n

    def _start(self):
        self.loaded, self.loads, self.attempt = True, self.loads + 1, self.attempt + 1
        self.file = "20261216-%s-s%d-L%d.jsonl" % (self.label, self.n, self.loads)
        self.did.append("game " + self.label)
        if self.side == "tool":
            self.logs += "Run mode: attempt %d started (x) - practice locked; x.\n" % self.attempt

    def write_action(self, name):
        self.did.append(name)
        self.deaths += 1
        if self.side == "tool" and self.deaths == self.restart_on:
            self.logs += "Run mode: restart on death - x.\nRun mode: new game start (death) - x.\n"
            self._start()
        elif self.side == "vanilla" and self.deaths == 2:
            self.loaded = False                       # the game over's own title

    def state(self):
        if not self.loaded:
            return {"scene": "TitleScene", "loaded": False}
        return {"scene": "ForestMain_v08", "loaded": True, "file": self.file, "control": True, "heavies": 4}

    def wait_for(self, what, test, timeout):
        if not test(self.state()):
            raise AssertionError("never: %s (state %s, did %s)" % (what, self.state(), self.did))
        return self.state()

    def _name(self, xy):
        return [k for k, v in self.menu.items() if v == xy][0]

    def click(self, xy):
        self.did.append("click " + self._name(xy))
        if self._name(xy) == "exit_to_menu":
            self.loaded = False

    def hover(self, xy):
        self.did.append("hover " + self._name(xy))

    def click_now(self, xy):
        self.clock.sleep(D.CLICK_S)
        self.did.append("click " + self._name(xy))
        self._start()
        return self.clock.time()

    def tap_until(self, name, test, extra=1.5, timeout=240, every=0.05):
        assert test(self.state())
        self.did.append("tap " + name)
        return 30

    def key(self, name, hold=0.1):
        self.did.append("%s %.1f" % (name, hold))
        if name == "f7" and self.side == "tool":
            if self.loaded:
                self.logs += "Run mode: attempt %d ended - reset - F7 on a new-game start; x.\n" % self.attempt
            self.logs += "Run mode: new game start (F7) - x.\n"
            self._start()

    def log_text(self):
        return self.logs

    def cfg_text(self):
        return ""

    def close(self):
        return "closed"


class P12Drive(unittest.TestCase):
    """drive_sample's P12 steps against FakeGame: what is pressed, in which order, what comes back."""

    def _drive(self, path, side, shape=None, difficulty="Normal", ctx=None, restart_on=1, now=1797026400.0):
        import argparse
        from unittest import mock
        clock = FakeClock(now)
        g = FakeGame(side, clock, restart_on)
        args = argparse.Namespace(tool_start="spot", shape=shape, difficulty=difficulty, title_settle=0.0, select=None,
                                  control_hold=0, pre_hold=0, death_settle=0.0, cave_settle=0.0, inside=0.0, slot=3)
        with mock.patch.object(D, "time", clock):
            r = D.drive_sample(g, path, side, 1, args, ctx)
        return g, r

    def test_vanilla_p12a(self):
        g, r = self._drive("P12a", "vanilla")
        self.assertEqual(g.did, ["launch", "click single_player", "click new_game", "hover Normal", "click Normal",
                                 "game P12a", "tap space"])
        self.assertEqual(r["files"], {"P12a": "20261216-P12a-s1-L1.jsonl"})
        self.assertEqual(r["clicks"]["P12a"][1:], ("fresh", None))
        self.assertIsNone(r["run_mode"])

    def test_vanilla_aims_its_click(self):
        g, r = self._drive("P12a", "vanilla", difficulty="Hard", ctx={"aim": D.Aim(5.0, 3.25), "aim_sites": [4]})
        clicked, kind, second = r["clicks"]["P12a_Hard"]
        self.assertEqual(D.site_for_second(second), 4)
        self.assertAlmostEqual(clicked, second - 5.0, places=2)     # the click ends the lead before the second
        self.assertIn("click Hard", g.did)

    def test_vanilla_p12b_goes_back_by_the_menu(self):
        g, r = self._drive("P12b", "vanilla", ctx={"aim": D.Aim(5.0, 3.25), "aim_sites": [4]})
        new = ["click single_player", "click new_game", "hover Normal", "click Normal"]
        self.assertEqual(g.did, ["launch"] + new + ["game P12b_pre", "tap space", "esc 0.1", "click exit_to_menu"]
                         + new + ["game P12b", "tap space"])
        self.assertEqual(sorted(r["files"]), ["P12b", "P12b_pre"])
        first, second = r["clicks"]["P12b_pre"], r["clicks"]["P12b"]
        self.assertEqual((first[1], second[1]), ("fresh", "later"))
        self.assertAlmostEqual(second[0], second[2] - 3.25, places=2)   # the later game's own lead
        self.assertEqual(D.site_for_second(first[2]), 4)                # both games aimed

    def test_vanilla_p12c(self):
        g, _r = self._drive("P12c", "vanilla", shape="first")
        i = g.did.index("die")
        self.assertEqual(g.did[i:i + 4], ["die", "esc 0.1", "click exit_to_menu", "click single_player"])
        g, r = self._drive("P12c", "vanilla", shape="second")
        i = g.did.index("die")
        self.assertEqual(g.did[i:i + 3], ["die", "die", "click single_player"])    # no Esc: the game over's title
        self.assertEqual(sorted(r["files"]), ["P12c2", "P12c2_pre"])

    def test_tool_p12a_is_f7_at_the_title(self):
        g, r = self._drive("P12a", "tool")
        self.assertEqual(g.did, ["launch", "f7 0.1", "game P12a"])
        self.assertEqual(D.log_missing(r["log"], D.p12_log_checks("P12a")), [])
        self.assertEqual(r["clicks"], {})

    def test_tool_p12b_holds_f7_in_the_attempt(self):
        g, r = self._drive("P12b", "tool")
        self.assertEqual(g.did, ["launch", "f7 0.1", "game P12b_pre", "f7 1.0", "game P12b"])
        self.assertEqual(D.log_missing(r["log"], D.p12_log_checks("P12b")), [])

    def test_tool_p12c_restarts_by_itself(self):
        g, r = self._drive("P12c", "tool", shape="first")
        self.assertEqual(g.did, ["launch", "f7 0.1", "game P12c1_pre", "die", "game P12c1"])
        self.assertEqual(D.log_missing(r["log"], D.p12_log_checks("P12c", "first")), [])
        g, r = self._drive("P12c", "tool", shape="second", restart_on=2)
        self.assertEqual(g.did, ["launch", "f7 0.1", "game P12c2_pre", "die", "die", "game P12c2"])
        self.assertEqual(D.log_missing(r["log"], D.p12_log_checks("P12c", "second")), [])

    def test_a_refused_f7_stops_the_sample_with_its_reason(self):
        import argparse
        from unittest import mock
        clock = FakeClock(0.0)
        g = FakeGame("tool", clock)
        g.key = lambda name, hold=0.1: setattr(g, "logs", "Run mode: new game start (F7) refused - no category picked.\n")
        args = argparse.Namespace(tool_start="spot", shape=None, difficulty="Normal", title_settle=0.0, select=None,
                                  control_hold=0, pre_hold=0, death_settle=0.0, cave_settle=0.0, inside=0.0, slot=3)
        with mock.patch.object(D, "time", clock), self.assertRaises(D.DriveError) as e:
            D.drive_sample(g, "P12a", "tool", 1, args)
        self.assertIn("no category picked", str(e.exception))


class FakeSendInput:
    def __init__(self, clock, focused_from=0.0):
        self.clock, self.focused_from, self.keys, self.fronted = clock, focused_from, [], 0

    def game_focused(self):
        return self.clock.time() >= self.focused_from

    def bring_to_front(self):
        self.fronted += 1
        return True

    def key(self, scan, up):
        self.keys.append((scan, up, round(self.clock.time(), 3)))
        return 1


class P12Taps(unittest.TestCase):
    def _game(self, clock, si, loaded_at):
        g = D.Game.__new__(D.Game)
        g.si, g.proc = si, None
        g.state = lambda: {"loaded": clock.time() >= loaded_at, "file": "x-P12a-s1-L1.jsonl"}
        return g

    def test_space_every_50_ms_until_the_sample_is_open_and_1_5_s_more(self):
        from unittest import mock
        clock = FakeClock(1000.0)
        si = FakeSendInput(clock)
        g = self._game(clock, si, 1005.0)
        with mock.patch.object(D, "time", clock):
            taps = g.tap_until("space", lambda st: D.sample_file_for(st, "P12a", 1))
        downs = [k for k in si.keys if not k[1]]
        self.assertEqual(taps, len(downs))
        self.assertEqual(len(si.keys), 2 * taps)                                 # every press let go
        self.assertTrue(all(k[0] == 0x39 for k in si.keys))                      # Space's scan code
        gaps = [round(b[2] - a[2], 3) for a, b in zip(downs, downs[1:])]
        self.assertEqual(set(gaps), {0.05})
        self.assertAlmostEqual(downs[0][2], 1000.0)                              # from the click on
        self.assertGreaterEqual(downs[-1][2], 1005.0 + 1.5 - 0.3)                # 1.5 s past the open sample
        self.assertLessEqual(downs[-1][2], 1005.0 + 1.5 + 0.3)

    def test_nothing_is_typed_while_another_window_has_focus(self):
        from unittest import mock
        clock = FakeClock(1000.0)
        si = FakeSendInput(clock, focused_from=1002.0)
        g = self._game(clock, si, 1001.0)
        with mock.patch.object(D, "time", clock):
            g.tap_until("space", lambda st: D.sample_file_for(st, "P12a", 1))
        self.assertGreater(si.fronted, 0)
        self.assertGreaterEqual(min(k[2] for k in si.keys), 1002.0)

    def test_a_load_that_never_opens_times_out(self):
        from unittest import mock
        clock = FakeClock(1000.0)
        g = self._game(clock, FakeSendInput(clock), 9e9)
        with mock.patch.object(D, "time", clock), self.assertRaises(D.DriveError):
            g.tap_until("space", lambda st: D.sample_file_for(st, "P12a", 1), timeout=30)


class P12Loop(unittest.TestCase):
    """drive_p12 with drive_sample replaced: which samples are driven, at which sites, where their files go."""
    LOG = ("Run mode: new game start (F7) - x.\nRun mode: attempt 1 started (x) - practice locked; x.\n")

    def setUp(self):
        import tempfile
        self.root = tempfile.mkdtemp(prefix="parity-loop-")
        self.out = os.path.join(self.root, "out")
        self.g = D.Game.__new__(D.Game)
        self.g.root, self.g.log = self.root, lambda *_a: None
        self.g.cfg = os.path.join(self.root, "BepInEx", "config")
        self.g.sdir = os.path.join(self.g.cfg, "ParitySampler")
        self.setups, self.aims = [], []
        self.g.write_tool_setup = lambda path, shape, difficulty, site: self.setups.append(site)
        self.g.close = lambda: "closed"

    def tearDown(self):
        import shutil
        shutil.rmtree(self.root, ignore_errors=True)

    def _args(self, side, **kw):
        import argparse
        a = dict(side=side, path="P12a", shape=None, difficulty="Normal", out=self.out, site=None, cover=None,
                 no_aim=False, picks_from=None, lead_fresh=5.0, lead_later=3.25, retries=1, n=None, start=None)
        a.update(kw)
        return argparse.Namespace(**a)

    def _run(self, args, script):
        """script: per drive_sample call a site (the game's), None = the tool's pick, or 'fail'."""
        import contextlib
        import io
        from unittest import mock
        it = iter(script)
        calls = []

        def fake(g, path, side, n, a, ctx=None):
            site = next(it)
            self.aims.append(ctx.get("aim_sites"))
            calls.append(n)
            if site == "fail":
                raise D.DriveError("timed out")
            if site is None:
                site = self.setups[-1]
            d = os.path.join(g.sdir, side)
            os.makedirs(d, exist_ok=True)
            with open(os.path.join(d, "202612160641%02d-P12a-s%d-L1.jsonl" % (len(calls), n)), "w", encoding="utf-8") as f:
                f.write("\n".join(p12_file("P12a", n, site)) + "\n")
            return {"n": n, "clicks": {}, "log": self.LOG if side == "tool" else "", "closed": "closed"}

        out = io.StringIO()
        with contextlib.redirect_stdout(out), mock.patch.object(D, "drive_sample", fake):
            rc = D.drive_p12(self.g, args)
        return rc, calls, out.getvalue()

    def _files(self, *parts):
        d = os.path.join(self.out, *parts)
        return sorted(os.listdir(d)) if os.path.isdir(d) else []

    def test_vanilla_covers_its_sites_and_the_tool_mirrors_them(self):
        rc, calls, text = self._run(self._args("vanilla", site="4,7", cover=1), [4, 4, 0, 7, 9, 9])
        self.assertEqual((rc, calls), (0, [1, 2, 3, 4]))                     # stops once 4 and 7 have one each
        self.assertEqual(self.aims, [[4, 7], [7], [7], [7]])                 # only the sites still short are aimed at
        self.assertEqual(len(self._files("vanilla")), 4)
        self.assertIn("every aimed site has 1", text)
        # the next vanilla drive goes on from the next free number
        rc, calls, _ = self._run(self._args("vanilla", site="0", cover=2), [0])
        self.assertEqual((rc, calls), (0, [5]))

        rc, calls, text = self._run(self._args("tool", cover=1), [None, None, None, None])
        self.assertEqual(rc, 0)
        self.assertEqual(calls, [1, 3, 4])                                   # vanilla's numbers; 2 is a second site 4
        self.assertEqual(self.setups, [4, 0, 7])                             # each at the site vanilla got
        self.assertEqual(len(self._files("tool")), 3)
        rc, calls, text = self._run(self._args("tool", cover=1), [])
        self.assertEqual((rc, calls), (0, []))
        self.assertIn("nothing to mirror", text)
        rc, calls, _ = self._run(self._args("tool"), [None, None])            # without --cover: every sample left
        self.assertEqual(calls, [2, 5])

    def test_a_failed_sample_is_driven_again_under_its_number(self):
        rc, calls, text = self._run(self._args("vanilla", n=2, no_aim=True), ["fail", 4, 7])
        self.assertEqual((rc, calls), (0, [1, 1, 2]))
        self.assertIn("failed: timed out", text)
        self.assertEqual(self.aims, [None, None, None])
        self.assertEqual(len(self._files("vanilla")), 2)

    def test_a_tool_sample_off_its_pick_is_rejected(self):
        self._run(self._args("vanilla", n=1, no_aim=True), [4])
        rc, calls, text = self._run(self._args("tool"), [9, 9])              # the game came up at 9 twice
        self.assertEqual((rc, calls), (1, [1, 1]))
        self.assertIn("site 9 is not the pick 4", text)
        self.assertEqual(self._files("tool"), [])
        self.assertEqual(len(self._files("rejected", "tool")), 2)

    def test_three_failures_in_a_row_stop_the_drive(self):
        with self.assertRaises(D.DriveError):
            self._run(self._args("vanilla", n=9, no_aim=True, retries=0), ["fail"] * 9)

    def test_a_fixed_tool_site(self):
        rc, calls, _ = self._run(self._args("tool", site="4", n=2), [None, None])
        self.assertEqual((rc, calls, self.setups), (0, [1, 2], [4, 4]))
        with self.assertRaises(D.DriveError):
            self._run(self._args("tool", site="4,0"), [])


class P12Main(unittest.TestCase):
    def _main(self, argv):
        import contextlib
        import io
        from unittest import mock
        out = io.StringIO()
        # never the machine's own game: no process is asked for, none is closed
        with contextlib.redirect_stdout(out), mock.patch.object(D.Game, "running", return_value=False), \
                mock.patch.object(D.Game, "close", side_effect=AssertionError("a test closed the game")):
            rc = D.main(argv + ["--game-root", os.path.join(HERE, "no-such-game")])
        return rc, out.getvalue()

    def test_the_side_is_checked_before_anything_is_written(self):
        rc, text = self._main(["P12a", "--side", "vanilla", "--out", "x"])
        self.assertEqual(rc, 2)
        self.assertIn("side", text)

    def test_restore_config_with_nothing_to_put_back(self):
        rc, text = self._main(["P12a", "--side", "tool", "--restore-config"])
        self.assertEqual(rc, 0)
        self.assertIn("nothing to put back", text)


if __name__ == "__main__":
    unittest.main()
