"""Tests for scripts/parity-drive.py's pure parts (T-0533 round 2): the step plans,
the sampler's state.txt, menu scaling, the run-mode log check.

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
            def __init__(self, _root, log=print, via="exe"):
                self.sdir = HERE

            def running(self):
                return False

            def cfg_text(self):
                return ""

            def write_anchor(self, text):
                calls.append("anchor %r" % (text,))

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


class Via(unittest.TestCase):
    """--via steam (T-0615): Steam starts the game; a fixture by the menu is refused (the cloud copy loads)."""

    def test_steam_with_a_menu_fixture_is_refused(self):
        self.assertIn("Steam Cloud", D.via_problem("steam", True, "cave-mouth.fosave"))

    def test_exe_and_steam_without_a_menu_fixture_pass(self):
        self.assertIsNone(D.via_problem("exe", True, "cave-mouth.fosave"))
        self.assertIsNone(D.via_problem("steam", True, None))
        self.assertIsNone(D.via_problem("steam", False, "cave-mouth.fosave"))   # a run spot's own file

    def test_game_keeps_the_way_it_starts(self):
        self.assertEqual(D.Game("x").via, "exe")
        self.assertEqual(D.Game("x", via="steam").via, "steam")


class Anchor(unittest.TestCase):
    """T-0614: --anchor is the sampler's anchor.txt, written for the drive and removed after."""

    def test_text(self):
        self.assertIsNone(D.anchor_text(None))
        self.assertEqual(D.anchor_text(1.33), "1.3300\n")
        self.assertEqual(D.anchor_text(0), "0.0000\n")
        for bad in (-1, 60, 300):
            with self.assertRaises(D.DriveError):
                D.anchor_text(bad)

    def test_written_and_removed(self):
        import tempfile, shutil
        d = tempfile.mkdtemp()
        try:
            g = D.Game(d, log=lambda *_a: None)
            g.write_anchor(D.anchor_text(1.245))
            with open(os.path.join(g.sdir, "anchor.txt"), encoding="utf-8") as f:
                self.assertEqual(f.read(), "1.2450\n")
            g.write_anchor(None)
            self.assertFalse(os.path.exists(os.path.join(g.sdir, "anchor.txt")))
            g.write_anchor(None)   # none there: nothing to do
        finally:
            shutil.rmtree(d)

    def test_a_bad_anchor_refuses_before_anything_is_written(self):
        import contextlib, io
        with contextlib.redirect_stdout(io.StringIO()) as out:
            code = D.main(["P1", "--side", "vanilla", "--anchor", "90", "--game-root", HERE])
        self.assertEqual(code, 2)
        self.assertIn("--anchor is seconds of game time", out.getvalue())
        self.assertFalse(os.path.exists(os.path.join(HERE, "BepInEx")))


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


class NewGame(unittest.TestCase):
    """P12, the new-game start (round 5): plans, the aim, the cfg lines, the log checks."""

    def test_game_kind(self):
        # the tool's second game after a death has no start step: it is a later game all the same
        self.assertEqual([D.game_kind(n) for n in (0, 1, 2)], ["fresh", "later", "later"])

    def test_the_cfg_is_put_back_byte_for_byte(self):
        import tempfile
        root = tempfile.mkdtemp()
        os.makedirs(os.path.join(root, "BepInEx", "config"))
        path = os.path.join(root, "BepInEx", "config", "com.deter.forestoverlay.cfg")
        raw = b"\xef\xbb\xbf[RunMode]\r\nCategory = mine\r\n\r\n[Deaths]\r\nOnDeath = GameDeath\r\n"
        with open(path, "wb") as f:
            f.write(raw)
        g = D.Game(root)
        before = g.cfg_raw()
        g.write_cfg({("RunMode", "Category"): "t0533-p12", ("Deaths", "OnDeath"): "ReloadSave"})
        self.assertNotEqual(g.cfg_raw(), raw)
        self.assertIn("Category = t0533-p12", g.cfg_text())
        self.assertTrue(g.restore_cfg(before))
        self.assertEqual(g.cfg_raw(), raw)
        self.assertFalse(D.Game(os.path.join(root, "none")).restore_cfg(None))

    def test_p12a_vanilla_is_the_menu_with_the_aim_and_taps(self):
        p = D.plan("P12a", "vanilla")
        self.assertEqual(p, [("label", "P12a"), ("wait_title",), ("new_game", "fresh"), ("wait_load", "P12a"),
                             ("wait_control",), ("hold", "control")])

    def test_p12a_tool_is_f7_at_the_title(self):
        p = D.plan("P12a", "tool")
        self.assertEqual(p[2], ("key", "f7"))
        self.assertNotIn(("new_game", "fresh"), p)
        self.assertEqual(p[-2:], [("wait_control",), ("hold", "control")])

    def test_p12a_another_difficulty_is_its_own_label(self):
        self.assertEqual(D.p12_label("P12a", "Normal"), "P12a")
        self.assertEqual(D.p12_label("P12a", "HardSurvival"), "P12aHardSurvival")
        p = D.plan("P12a", "vanilla", label=D.p12_label("P12a", "Hard"))
        self.assertEqual(p[0], ("label", "P12aHard"))
        self.assertIn(("wait_load", "P12aHard"), p)

    def test_p12b_vanilla_resets_through_the_title(self):
        p = D.plan("P12b", "vanilla")
        self.assertEqual([s[1] for s in p if s[0] == "label"], ["P12ba", "P12b"])
        i = p.index(("label", "P12b"))
        self.assertEqual(p[i - 2:i], [("wait_control",), ("hold", "control")])   # the first game is held after control
        self.assertEqual(p[i + 1:i + 4], [("pause_exit",), ("wait_title",), ("new_game", "later")])
        self.assertEqual(p[-3:], [("wait_load", "P12b"), ("wait_control",), ("hold", "control")])

    def test_p12b_tool_holds_f7_in_the_attempt(self):
        p = D.plan("P12b", "tool")
        i = p.index(("label", "P12b"))
        self.assertEqual(p[i + 1], ("key_hold", "f7"))
        self.assertNotIn(("pause_exit",), p)

    def test_p12c1_dies_once(self):
        v, t = D.plan("P12c1", "vanilla"), D.plan("P12c1", "tool")
        for p in (v, t):
            self.assertEqual(p.count(("action", "die")), 1)
            self.assertEqual(p[-3], ("wait_load", "P12c1"))
        i = v.index(("action", "die"))
        self.assertEqual(v[i + 1:i + 5], [("settle", "death"), ("pause_exit",), ("wait_title",), ("new_game", "later")])
        self.assertEqual(t[t.index(("action", "die")) + 1], ("wait_load", "P12c1"))   # the tool restarts by itself

    def test_p12c2_dies_twice(self):
        v, t = D.plan("P12c2", "vanilla"), D.plan("P12c2", "tool")
        for p in (v, t):
            i = p.index(("action", "die"))
            self.assertEqual(p[i:i + 3], [("action", "die"), ("settle", "death"), ("action", "die")])
        self.assertNotIn(("pause_exit",), v)   # the game over goes to the title by itself
        i = v.index(("settle", "death"))
        self.assertEqual(v[i + 2:i + 4], [("wait_title",), ("new_game", "later")])
        self.assertEqual(t.count(("wait_title",)), 1)   # only the launch's: the tool restarts by itself

    def test_the_rows_are_five_apart_and_under_new_game(self):
        ys = [D.DIFFICULTY[d][1] for d in ("Normal", "Hard", "HardSurvival", "Peaceful", "Creative")]
        self.assertEqual(ys, sorted(ys))
        self.assertTrue(all(40 <= b - a <= 50 for a, b in zip(ys, ys[1:])))
        # the 1920x1080 frame they were measured in: NORMAL at y 492
        self.assertEqual(D.scale(D.DIFFICULTY["Normal"], (1920, 1080)), (150, 492))
        self.assertEqual(D.scale(D.MENU["new_game"], (1920, 1080)), (240, 487))

    def test_the_markers_are_the_plugins(self):
        path = os.path.join(HERE, "..", "..", "src", "Data", "PlaneSites.cs")
        with open(path, encoding="utf-8-sig") as f:
            markers = re.findall(r'new Site\("(planecrashPos\d+)"', f.read())
        self.assertEqual(tuple(markers), D.SITE_MARKERS)
        self.assertEqual(D.SITE_MARKERS[4], "planecrashPos14")   # Geese Lake, the Any% preset's wreck

    def test_parse_sites(self):
        self.assertEqual(D.parse_sites("4"), (4,))
        self.assertEqual(D.parse_sites("4, 0,4"), (0, 4))
        for bad in ("12", "a", "", "1,,2", "-1"):
            with self.assertRaises(D.DriveError):
                D.parse_sites(bad)

    def test_pick_aim_takes_a_wanted_second(self):
        s = D.pick_aim((4,), 1797026400)
        self.assertEqual(D.site_for_second(s), 4)
        self.assertGreaterEqual(s, 1797026400)
        self.assertLess(s, 1797026520)
        self.assertIsNone(D.pick_aim((), 1797026400))
        # live 2026-12-17: no second of 1797468530..569 draws site 4 - the window is longer than 40 s
        gap = [x for x in range(1797460000, 1797470000) if all(D.site_for_second(x + i) != 4 for i in range(40))]
        self.assertTrue(gap)
        self.assertEqual(D.site_for_second(D.pick_aim((4,), gap[0])), 4)

    def test_pick_aim_prefers_wanted_neighbours(self):
        wanted = (0, 1, 2, 3)
        s = D.pick_aim(wanted, 1797026400)
        score = (D.site_for_second(s - 1) in wanted) + (D.site_for_second(s + 1) in wanted)
        for x in range(1797026400, 1797026520):
            if D.site_for_second(x) in wanted:
                other = (D.site_for_second(x - 1) in wanted) + (D.site_for_second(x + 1) in wanted)
                self.assertLessEqual(other, score)
                if other == score:
                    self.assertLessEqual(s, x)   # the earliest of the best
                    break

    def test_lead_is_the_drives_own_median(self):
        lines = [json.dumps({"side": "vanilla", "kind": "fresh", "lead": x}) for x in (9.0, 4.8, 5.0, 4.9, 5.2, 4.7)]
        lines += ["not json", json.dumps({"side": "tool", "kind": "fresh", "lead": 1.0}),
                  json.dumps({"side": "vanilla", "kind": "later", "lead": 4.4})]
        self.assertAlmostEqual(D.lead_from_log(lines, "fresh"), 4.9)   # the last five: 4.8 5.0 4.9 5.2 4.7
        self.assertAlmostEqual(D.lead_from_log(lines, "later"), 4.4)
        self.assertEqual(D.lead_from_log([], "fresh"), D.LEAD["fresh"])

    SAMPLE = [
        '{"type":"header","path":"P12a"}',
        '{"type":"event","what":"scene_loaded","detail":"ForestMain_v08 Single","t":69.7}',
        '{"type":"event","what":"planecrash","detail":"site=5 utc=2026-12-16T21:02:46.5483647Z unix=1797454967","t":72.38}',
        '{"type":"event","what":"control","detail":"site=5 since_plane=15.361 tsl=16.492 time_of_day=303.3828","t":86.97}',
    ]

    def test_p12_events_of_a_live_sample(self):
        # the vanilla New Game of 2026-12-16 21:02 (this drive's first probe): the formula's site
        e = D.p12_events(self.SAMPLE)
        self.assertEqual((e["site"], e["unix"]), (5, 1797454967))
        self.assertEqual(D.site_for_second(e["unix"]), 5)
        self.assertAlmostEqual(e["tsl"], 16.492)
        self.assertAlmostEqual(e["time_of_day"], 303.3828)
        self.assertAlmostEqual(D.utc_seconds(e["plane_utc"]), 1797454966.5483647, places=3)
        self.assertEqual(D.p12_events(self.SAMPLE[:2]), {})
        self.assertIsNone(D.utc_seconds("yesterday"))

    def test_the_site_at_control_wins(self):
        lines = [self.SAMPLE[2].replace("site=5", "site=?"), self.SAMPLE[3]]
        self.assertEqual(D.p12_events(lines)["site"], 5)

    CFG = "[Deaths]\r\n\r\n## What a death does.\r\n# Default value: GameDeath\r\nOnDeath = GameDeath\r\n\r\n[RunMode]\r\n\r\nCodeX = -1\r\n"

    def test_set_cfg_values_replaces_adds_and_keeps_the_rest(self):
        out = D.set_cfg_values(self.CFG, {("Deaths", "OnDeath"): "ReloadSave", ("RunMode", "Category"): "any-normal",
                                          ("Site", "SendRuns"): "false"})
        self.assertEqual(D.cfg_value(out, "Deaths", "OnDeath"), "ReloadSave")
        self.assertEqual(D.cfg_value(out, "RunMode", "Category"), "any-normal")
        self.assertEqual(D.cfg_value(out, "RunMode", "CodeX"), "-1")
        self.assertEqual(D.cfg_value(out, "Site", "SendRuns"), "false")
        self.assertIn("## What a death does.\r\n# Default value: GameDeath\r\nOnDeath = ReloadSave\r\n", out)
        self.assertNotIn("\n", out.replace("\r\n", ""))   # line endings kept
        self.assertEqual(D.set_cfg_values(out, {("Deaths", "OnDeath"): "ReloadSave"}), out)   # written twice: the same

    def test_p12_cfg(self):
        v = D.p12_cfg("P12a", "any-normal", "Normal", 4)
        self.assertEqual(v, {("RunMode", "Category"): "any-normal",
                             ("RunMode", "NewGamePicks"): "any-normal=Normal planecrashPos14",
                             ("Deaths", "OnDeath"): "GameDeath"})   # the default, whatever a P12c drive left
        c1 = D.p12_cfg("P12c1", "x", "Hard", 0)
        self.assertEqual(c1[("RunMode", "NewGamePicks")], "x=Hard planecrashPos1")
        self.assertEqual((c1[("Deaths", "OnDeath")], c1[("Deaths", "QuickLoadOnCapture")]), ("ReloadSave", "true"))
        self.assertEqual(D.p12_cfg("P12c2", "x", "Normal", 0)[("Deaths", "QuickLoadOnCapture")], "false")
        for args in (("P12a", None, "Normal", 4), ("P12a", "x", "Normal", None), ("P12a", "x", "Normal", 12),
                     ("P12a", "x", "HardSurvival", 4)):   # the run file starts Hard for that pick
            with self.assertRaises(D.DriveError):
                D.p12_cfg(*args)

    LOG = ("[Info   :ForestOverlay] Run mode: new game start (F7) - Normal, Geese Lake.\n"
           "[Info   :ForestOverlay] Run mode: attempt 1 started (Normal, new game)\n")

    def test_log_checks(self):
        self.assertTrue(all(D.p12_log_checks(self.LOG, "P12a").values()))
        self.assertFalse(D.p12_log_checks("", "P12a")["new game start (F7)"])
        b = D.p12_log_checks(self.LOG, "P12b")
        self.assertFalse(b["attempt 1 ended - reset"])
        self.assertFalse(b["attempt 2 started"])
        death = self.LOG + ("Run mode: restart on death\nRun mode: new game start (death) - Normal\n"
                            "Run mode: attempt 2 started (Normal, new game)\n")
        self.assertTrue(all(D.p12_log_checks(death, "P12c1").values()))
        self.assertFalse(D.p12_log_checks(self.LOG, "P12c2")["restart on death"])

    def test_tool_p12_refuses_without_a_pick_or_with_uploads_on(self):
        class FakeSide:
            SAMPLER_NAME = "ParitySampler.dll"

            @staticmethod
            def side(_root):
                return "tool"

        wrote = []

        class FakeGame:
            cfg = "[Site]\nSendRuns = true\nSendRunAttempts = false\n"

            def __init__(self, _root, log=print, via="exe"):
                self.sdir = HERE

            def running(self):
                return False

            def cfg_text(self):
                return self.cfg

            def write_cfg(self, values):
                wrote.append(values)

            def close(self):
                pass

        old = (D._load, D.Game, D.os.path.isfile)
        D._load, D.Game = (lambda name, file: FakeSide), FakeGame
        D.os.path.isfile = lambda p: True
        try:
            import contextlib, io
            with contextlib.redirect_stdout(io.StringIO()) as out:
                no_pick = D.main(["P12a", "--side", "tool", "--category", "x", "--game-root", HERE])
                two = D.main(["P12a", "--side", "tool", "--category", "x", "--site", "1,2", "--game-root", HERE])
                no_cat = D.main(["P12a", "--side", "tool", "--site", "4", "--game-root", HERE])
                uploads = D.main(["P12a", "--side", "tool", "--category", "x", "--site", "4", "--game-root", HERE])
        finally:
            D._load, D.Game, D.os.path.isfile = old
        self.assertEqual((no_pick, two, no_cat, uploads), (2, 2, 2, 2))
        self.assertIn("SendRuns off first", out.getvalue())
        self.assertEqual(wrote, [])   # nothing written before the refusal


if __name__ == "__main__":
    unittest.main()
