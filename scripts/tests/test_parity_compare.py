"""Tests for scripts/parity-compare.py on synthetic samples (T-0533 round 2).

    python scripts/tests/test_parity_compare.py
"""
import contextlib
import importlib.util
import io
import json
import os
import random
import shutil
import tempfile
import unittest

HERE = os.path.dirname(os.path.abspath(__file__))
_spec = importlib.util.spec_from_file_location("parity_compare", os.path.join(HERE, "..", "parity-compare.py"))
C = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(C)


def quiet(*_a):
    pass


def sample(side, path, n, cannibals, health=100.0, extra=None, statics=None):
    """One synthetic sample file's lines: header, two heavies (+ statics, cost), three lights."""
    lines = [{"type": "header", "side": side, "path": path, "sample": n, "load_index": 1, "load_s": 8.0 + n,
              "preset": {"slot": "Slot3", "sha256": "a0d0"}, "hashes": {"plugins/x.dll": side}, "t": 3.0 * n}]
    for seq, reason in (("h1", "load+5"), ("h2", "load+35")):
        h = {"type": "heavy", "seq": seq, "reason": reason, "t": 1.0 * n, "frame": 100 * n,
             "player": {"pos": {"x": 895.2, "y": 100.3, "z": 348.6}, "fsm_state": "waitForInput"},
             "stats": {"Health": health}, "enemies": {"cannibals": cannibals},
             "ai_summary": {"type": {"male": cannibals}},
             "enemy_detail": {"cannibals": [{"dist25": random.Random(n).randint(0, 9)}]}}
        h.update(extra or {})
        lines.append(h)
        lines.append({"type": "statics", "seq": seq, "asm": "Assembly-CSharp",
                      "values": statics or {"Cheats": {"GodMode": False}}, "cctor_not_run": []})
        lines.append({"type": "heavy_cost", "seq": seq, "main_ms": 300 + n})
    for s in (0.0, 1.02, 2.0):
        lines.append({"type": "light", "since_load": s, "t": s, "stats": {"Health": health}})
    lines.append({"type": "event", "what": "scene_loaded", "detail": "ForestMain_v08 Single", "t": 1.0})
    return [json.dumps(l) for l in lines]


class Flatten(unittest.TestCase):
    def test_nested(self):
        out = C.flatten({"a": {"b": [1, {"c": 2}], "e": {}}}, "", {})
        self.assertEqual(out, {"a.b[0]": 1, "a.b[1].c": 2, "a.e": "{}"})

    def test_load_sample_keys(self):
        h, f = C.load_sample(sample("vanilla", "P1", 1, 17))
        self.assertEqual(h["path"], "P1")
        self.assertEqual(f["heavy@load+35.enemies.cannibals"], 17)
        self.assertEqual(f["statics@load+5.Assembly-CSharp.values.Cheats.GodMode"], False)
        self.assertEqual(f["cost@load+35.main_ms"], 301)
        self.assertIn("light@1.stats.Health", f)
        self.assertEqual(f["event[0]"], "scene_loaded ForestMain_v08 Single")

    def test_repeated_reason_kept_apart(self):
        lines = sample("vanilla", "P1", 1, 17)
        lines.append(json.dumps({"type": "heavy", "seq": "h3", "reason": "load+35", "mem": 5}))
        _h, f = C.load_sample(lines)
        self.assertEqual(f["heavy@load+35#2.mem"], 5)

    def test_systems(self):
        self.assertEqual(C.system_of("heavy@load+5.player.pos.x"), "1")
        self.assertEqual(C.system_of("light@3.stats.Health"), "2")
        self.assertEqual(C.system_of("heavy@load+35.ai_summary.type.male"), "8")
        self.assertEqual(C.system_of("heavy@load+35.cells.animalAI.1,2"), "9")
        self.assertEqual(C.system_of("heavy@load+35.cells.GreebleZone.1,2"), "10")
        self.assertEqual(C.system_of("heavy@load+35.greebles.kind.Bush03"), "10")
        self.assertEqual(C.system_of("statics@load+5.Assembly-CSharp.values.Cheats.GodMode"), "11")
        self.assertEqual(C.system_of("header.hashes.plugins/x.dll"), "meta")
        self.assertEqual(C.system_of("header.preset.sha256"), "5")
        self.assertTrue(C.unordered("heavy@load+35.enemy_detail.cannibals[0].dist25"))
        self.assertFalse(C.unordered("heavy@load+35.enemy_detail.controller.x"))


class AA(unittest.TestCase):
    def test_classification(self):
        vs = [C.load_sample(sample("vanilla", "P1", n, 15 + n % 3))[1] for n in range(1, 4)]
        cls = C.classify(vs)
        self.assertEqual(cls["heavy@load+35.stats.Health"][0], "deterministic")
        self.assertEqual(cls["heavy@load+35.enemies.cannibals"][0], "varying")
        self.assertEqual(cls["header.load_s"][0], "varying")
        rows = C.aa_table(cls)
        self.assertGreater(rows["2"]["deterministic"], 0)
        self.assertEqual(rows["8"]["varying"], 4)   # enemies.cannibals + ai_summary.type.male, two heavies
        self.assertEqual(rows["8"]["unordered"], 2)

    def test_one_sample_is_never_deterministic(self):
        cls = C.classify([C.load_sample(sample("vanilla", "P1", 1, 15))[1]])
        self.assertTrue(all(c == "varying" for c, _v in cls.values()))


class ToolVsVanilla(unittest.TestCase):
    def setUp(self):
        rng = random.Random(7)
        self.vanilla = [C.load_sample(sample("vanilla", "P1", n, int(round(rng.gauss(17, 1)))))[1] for n in range(30)]
        self.cls = C.classify(self.vanilla)

    def test_exact_diff_found(self):
        tool = [C.load_sample(sample("tool", "P1", 1, 17, health=99.0))[1]]
        rows, findings = C.compare(self.cls, tool)
        keys = [k for k, _v, _t in findings["exact_diff"]]
        self.assertIn("heavy@load+35.stats.Health", keys)
        self.assertGreater(rows["2"]["exact diff"], 0)

    def test_shifted_distribution_flagged(self):
        rng = random.Random(8)
        tool = [C.load_sample(sample("tool", "P1", n, int(round(rng.gauss(25, 1)))))[1] for n in range(30)]
        rows, findings = C.compare(self.cls, tool)
        flagged = [k for k, _j in findings["different"]]
        self.assertIn("heavy@load+35.enemies.cannibals", flagged)
        self.assertEqual(findings["exact_diff"], [])

    def test_equal_distribution_passes(self):
        rng = random.Random(9)
        tool = [C.load_sample(sample("tool", "P1", n, int(round(rng.gauss(17, 1)))))[1] for n in range(30)]
        rows, findings = C.compare(self.cls, tool)
        self.assertEqual(findings["different"], [])
        self.assertEqual(findings["exact_diff"], [])
        j = C.judge_random([s["heavy@load+35.enemies.cannibals"] for s in self.vanilla],
                           [s["heavy@load+35.enemies.cannibals"] for s in tool])
        self.assertEqual(j["verdict"], "equivalent")
        self.assertGreater(rows["8"]["equivalent"], 0)

    def test_single_tool_sample_screened_by_range(self):
        j = C.judge_random([15, 17, 19], [18])
        self.assertEqual(j["verdict"], "in range")
        self.assertEqual(C.judge_random([15, 17, 19], [30])["verdict"], "out of range")

    def test_unseen_category_and_meta_ignored(self):
        tool = [C.load_sample(sample("tool", "P1", 1, 17, extra={"active_scene": "Other"}))[1]]
        van = [C.load_sample(sample("vanilla", "P1", n, 17, extra={"active_scene": "Main%d" % n}))[1] for n in range(3)]
        _rows, findings = C.compare(C.classify(van), tool)
        self.assertIn("heavy@load+35.active_scene", [k for k, _v in findings["unseen"]])
        # the hashes differ by side by design: meta, never judged
        self.assertFalse(any(k.startswith("header.hashes") for k, _v, _t in findings["exact_diff"]))


class Round3(unittest.TestCase):
    """The round 2 checker's faults: absent counts, and sample sizes that cannot reach alpha."""

    def test_absent_count_is_zero(self):
        # vanilla sometimes has a "creepy" cannibal; the tool sample has none: a count of 0, not '<absent>'
        van = [C.load_sample(sample("vanilla", "P1", n, 17, extra={"ai_summary": {"type": {"male": 17, "creepy": n % 2}}}))[1]
               for n in range(3)]
        van[0] = {k: v for k, v in van[0].items() if not k.endswith("ai_summary.type.creepy")}   # 0 creepy: no key
        tool = [C.load_sample(sample("tool", "P1", 1, 17, extra={"ai_summary": {"type": {"male": 17}}}))[1]]
        cls = C.classify(van)
        self.assertEqual(cls["heavy@load+35.ai_summary.type.creepy"][1], [0, 1, 0])
        rows, findings = C.compare(cls, tool)
        self.assertNotIn("heavy@load+35.ai_summary.type.creepy", [k for k, _v in findings["unseen"]])
        self.assertEqual(C.value(tool[0], "heavy@load+35.ai_summary.type.creepy"), 0)
        self.assertEqual(C.value(tool[0], "heavy@load+35.player.missing"), C.ABSENT)

    def test_count_maps(self):
        for key in ("heavy@load+5.ai_summary.fsm_state.global_brainFSM=setSleeping", "heavy@load+5.greebles.kind.Bush03",
                    "heavy@load+5.census.by_type.AFSTouchGrass.AfsDisplacementRenderer",
                    "heavy@load+5.cells.TheForest.Items.World.PickUp.-1,2", "heavy@load+5.cells.mutantAI.0,2"):
            self.assertEqual(C.count_map(key), (True, False), key)
        self.assertEqual(C.count_map("heavy@load+5.cells.lb_Bird"), (False, True))   # the map itself ("{}")
        self.assertEqual(C.count_map("heavy@load+5.cells.TheForest.Items.World.PickUp"), (False, True))
        self.assertEqual(C.count_map("heavy@load+5.cells.size_m"), (False, False))
        self.assertEqual(C.count_map("heavy@load+5.greebles.drawn"), (False, False))
        self.assertEqual(C.judged_keys({"heavy@x.cells.lb_Bird", "heavy@x.cells.lb_Bird.1,2", "heavy@x.mem"}),
                         {"heavy@x.cells.lb_Bird.1,2", "heavy@x.mem"})

    def test_n_too_small(self):
        self.assertAlmostEqual(C.min_permutation_p(3, 3), 0.1)
        self.assertAlmostEqual(C.min_permutation_p(3, 1), 0.25)
        self.assertLess(C.min_permutation_p(6, 6), 0.01)
        j = C.judge_random([15, 16, 17], [25, 26, 27])
        self.assertEqual(j["verdict"], "n too small")
        self.assertAlmostEqual(j["min_p"], 0.1)
        # equivalence can still be shown at small n (the CI inside the margin)
        self.assertEqual(C.judge_random([100.0, 100.1, 100.2], [100.0, 100.1, 100.2])["verdict"], "equivalent")
        # at a size that can reach alpha the same shift is "different"
        self.assertEqual(C.judge_random([15, 16, 17] * 4, [25, 26, 27] * 4)["verdict"], "different")


class Environment(unittest.TestCase):
    KEY = "statics@load+5.Assembly-CSharp-firstpass.values.Steamworks.SteamAPI._initialized"

    def test_mixed_steam_flagged(self):
        a = dict(C.load_sample(sample("vanilla", "P1", 1, 17))[1])
        b = dict(a)
        a[self.KEY], b[self.KEY] = True, False   # firstpass's statics record, Steam up / not
        self.assertEqual(C.mixed_environment([a, a]), [])
        self.assertEqual(C.mixed_environment([a, b]), ["steam"])
        out = []
        res = C.report([("P1", {}, a, "a"), ("P1", {}, b, "b")], None, log=out.append)
        self.assertEqual(res["P1"]["mixed_environment"], ["steam"])
        self.assertTrue(any("differ in their environment (steam)" in l for l in out))

    def test_mixed_steam_flagged_in_a_p12_group(self):
        a = dict(C.load_sample(p12_sample("vanilla", 1, 4, 16.45, 303.38))[1])
        b = dict(a)
        a["p12.load." + self.KEY], b["p12.load." + self.KEY] = True, False
        self.assertEqual(C.mixed_environment([a, b]), ["steam"])
        res = C.report([("P12a", {}, a, "a"), ("P12a", {}, b, "b")], None, log=quiet)
        self.assertEqual(res["P12a@site4"]["mixed_environment"], ["steam"])


def p12_sample(side, n, site, tsl, tod, cannibals=14):
    """A P12 sample: as sample(), plus the sampler's planecrash / control events and the control heavies."""
    lines = sample(side, "P12a", n, cannibals)
    second = 1797026000 + n + (500 if side == "tool" else 0)   # each sample its own second, as live
    plane_to_control = 14.0 if side == "vanilla" else 2.4    # the fast-forward's by design
    lines.append(json.dumps({"type": "event", "what": "planecrash", "detail": "site=? utc=x unix=%d" % second}))
    lines.append(json.dumps({"type": "event", "what": "control",
                             "detail": "site=%d since_plane=%.3f tsl=%.3f time_of_day=%.3f" % (site, plane_to_control, tsl, tod)}))
    lines.append(json.dumps({"type": "heavy", "seq": "h9", "reason": "control+5", "stats": {"Health": 28.0}}))
    return lines


class P12(unittest.TestCase):
    def test_events_become_fields_and_the_site_is_the_key(self):
        _h, f = C.load_sample(p12_sample("vanilla", 1, 4, 16.45, 303.38))
        self.assertEqual(f["p12.site"], 4)
        self.assertEqual(f["p12.plane_unix"], 1797026001)
        self.assertAlmostEqual(f["p12.control.tsl"], 16.45)
        self.assertAlmostEqual(f["p12.control.time_of_day"], 303.38)
        self.assertEqual(f["heavy@control+5.stats.Health"], 28.0)
        self.assertNotIn("heavy@load+5.stats.Health", f)                 # load-anchored: kept, not judged
        self.assertIn("p12.load.heavy@load+5.stats.Health", f)
        self.assertEqual(C.system_of("p12.load.heavy@load+5.stats.Health"), "meta")
        self.assertEqual(C.system_of("p12.control.since_plane"), "meta")
        self.assertFalse(any("planecrash" in str(v) or "control" in str(v)
                             for k, v in f.items() if k.startswith("event[")))
        self.assertEqual(C.group_key("P12a", f), "P12a@site4")
        self.assertEqual(C.group_key("P1", {}), "P1")
        self.assertEqual(C.system_of("p12.site"), "meta")
        self.assertEqual(C.system_of("p12.control.tsl"), "6")

    def test_a_sample_with_no_site_read_is_kept_apart(self):
        lines = sample("vanilla", "P12a", 1, 14)
        lines.append(json.dumps({"type": "event", "what": "planecrash", "detail": "site=? utc=x unix=1797026001"}))
        _h, f = C.load_sample(lines)
        self.assertEqual(C.group_key("P12a", f), "P12a@site?")
        self.assertIn("p12.load.heavy@load+5.stats.Health", f)

    def test_two_sites_are_judged_apart(self):
        v = [("P12a", None, C.load_sample(p12_sample("vanilla", n, site, 16.45, 303.38))[1], "v%d%d" % (site, n))
             for site in (4, 7) for n in (1, 2)]
        out = []
        res = C.report(v, None, log=out.append)
        self.assertEqual(sorted(res), ["P12a@pooled", "P12a@site4", "P12a@site7"])   # + the sites pooled (rule 3)
        only = C.report(v, None, path_filter="P12a", log=quiet)
        self.assertEqual(sorted(only), ["P12a@pooled", "P12a@site4", "P12a@site7"])

    def _tv(self, ttsl, ttod):
        v = [C.load_sample(p12_sample("vanilla", n, 4, 16.45 + 0.01 * n, 303.37 + 0.01 * n))[1] for n in (1, 2, 3)]
        t = [C.load_sample(p12_sample("tool", n, 4, ttsl, ttod))[1] for n in (1, 2)]
        _rows, findings = C.compare(C.classify(v), t)
        # Own seconds and a fast-forwarded plane -> control on the tool side judge nothing.
        self.assertEqual(findings["unseen"], [])
        self.assertEqual(findings["exact_diff"], [])
        return [k for k, _j in findings["out of range"]]

    def test_a_clock_inside_the_spread_plus_a_frame_passes(self):
        self.assertEqual(self._tv(16.70, 303.42), [])

    def test_a_clock_ahead_by_seconds_is_out_of_range(self):
        # T-0623's shape before its fix: the tool's tsl 24-25.8 at control against vanilla's 16.45.
        self.assertEqual(self._tv(24.5, 304.35), ["p12.control.time_of_day", "p12.control.tsl"])


def p12_lights(side, n, site, phase, wreck_x, cannibals=14, thirst_rate=0.00036, path="P12a", stamina=10.0):
    """A P12 sample with real times: control at t = 100 + n, a light at control and one every second after
    it `phase` s off the whole second (the sampler before 0.2.1: the load's phase; 0.0 = from control)."""
    lines = [json.loads(l) for l in sample(side, path, n, cannibals)]
    lines = [l for l in lines if l["type"] != "light"]
    tc = 100.0 + n
    lines.append({"type": "light", "t": tc - 3.0, "since_load": 1.0, "stats": {"Thirst": 0.2}})        # the cutscene
    lines.append({"type": "event", "what": "planecrash", "detail": "site=? utc=x unix=%d" % (1797026000 + n), "t": tc - 14.0})
    lines.append({"type": "event", "what": "control", "t": tc,
                  "detail": "site=%d since_plane=14.000 tsl=16.450 time_of_day=303.380" % site})
    for k in range(4):
        t = tc if k == 0 else tc + k + phase
        lines.append({"type": "light", "t": t, "since_load": t - tc + 14.5,
                      "stats": {"Thirst": round(0.35 + thirst_rate * (t - tc), 6), "Stamina": stamina},
                      "plane": {"x": wreck_x}, "enemies": {"cannibals": cannibals}})
    lines.append({"type": "heavy", "seq": "h9", "reason": "control+5", "stats": {"Health": 28.0}, "plane": {"x": wreck_x}})
    return [json.dumps(l) for l in lines]


class ControlLights(unittest.TestCase):
    def test_lights_are_keyed_by_seconds_after_control(self):
        _h, f = C.load_sample(p12_lights("vanilla", 1, 4, 0.0, 893.66))
        self.assertEqual(f["light@control+0.stats.Thirst"], 0.35)
        self.assertEqual(f["light@control+2.stats.Thirst"], 0.35072)
        self.assertNotIn("light@control+4.stats.Thirst", f)
        self.assertNotIn("light@control+-3.stats.Thirst", f)              # before control: the cutscene, not judged
        self.assertEqual(f["p12.light_phase"], 0.0)
        self.assertEqual(C.system_of("light@control+2.stats.Thirst"), "2")
        self.assertEqual(C.system_of("p12.light_phase"), "meta")
        # the load-keyed lights are all kept, none judged
        self.assertTrue(any(k.startswith("p12.load.light@") for k in f))
        self.assertFalse(any(k.startswith("light@") and not k.startswith("light@control+") for k in f))

    def test_an_older_samplers_phase_is_rounded_and_named(self):
        _h, f = C.load_sample(p12_lights("vanilla", 1, 4, 0.3, 893.66))
        self.assertEqual(f["light@control+0.stats.Thirst"], 0.35)         # the light at control, not the one 0.3 s... on
        self.assertAlmostEqual(f["light@control+1.stats.Thirst"], 0.35 + 0.00036 * 1.3, places=6)
        self.assertEqual(f["p12.light_phase"], 0.3)
        _h, f = C.load_sample(p12_lights("vanilla", 1, 4, -0.4, 893.66))
        self.assertEqual(f["p12.light_phase"], -0.4)                      # the light at +0.6 s is +1
        self.assertIn("timed from the load", C.phase_line([f]))
        self.assertIn("timed from control", C.phase_line([C.load_sample(p12_lights("tool", 1, 4, 0.004, 893.66))[1]]))

    def test_a_sample_without_times_has_no_control_lights(self):
        _h, f = C.load_sample(p12_sample("vanilla", 1, 4, 16.45, 303.38))
        self.assertFalse(any(k.startswith("light@control+") for k in f))
        self.assertNotIn("p12.light_phase", f)
        self.assertEqual(C.phase_line([f]), "no light after control")

    def test_a_save_load_keeps_its_load_keyed_lights(self):
        _h, f = C.load_sample(sample("vanilla", "P1", 1, 14))
        self.assertIn("light@1.stats.Health", f)
        self.assertFalse(any("control" in k for k in f))


WRECK = {4: 893.66, 7: 816.57, 0: -577.19, 9: 447.31}


def site_samples(side, sites, per_site=2, cannibals=None, **kw):
    """{group: [fields]} of P12 samples at several sites; cannibals(site, n) gives the varying count."""
    out = {}
    n = 0
    for site in sites:
        for i in range(per_site):
            n += 1
            c = cannibals(site, i) if cannibals else 14
            f = C.load_sample(p12_lights(side, n, site, 0.0, WRECK[site], cannibals=c, **kw))[1]
            out.setdefault("P12a@site%d" % site, []).append(f)
    return out


class Pooling(unittest.TestCase):
    def test_classes_over_the_sites(self):
        v = site_samples("vanilla", (4, 7), cannibals=lambda site, i: 12 + i)
        pool = C.pool_classify(v)
        self.assertEqual(pool["heavy@control+5.stats.Health"], ("independent", 28.0))     # one value everywhere
        self.assertEqual(pool["heavy@control+5.plane.x"], ("dependent", None))            # the wreck: one per site
        self.assertEqual(pool["light@control+1.enemies.cannibals"], ("random", None))     # varies inside a site
        self.assertEqual(pool["light@control+2.stats.Thirst"][0], "independent")
        rows = C.pool_table(pool)
        self.assertGreaterEqual(rows["2"]["independent"], 1)
        self.assertGreaterEqual(rows["10"]["dependent"], 1)
        self.assertGreaterEqual(rows["8"]["random"], 1)

    def test_nothing_is_pooled_before_a_site_has_two_samples(self):
        self.assertEqual(C.pool_classify(site_samples("vanilla", (4, 7), per_site=1)), {})
        one = site_samples("vanilla", (4, 7), per_site=1)
        one["P12a@site4"] += site_samples("vanilla", (4,), per_site=1)["P12a@site4"]
        self.assertEqual(C.pool_classify(one)["heavy@control+5.stats.Health"][0], "independent")

    def test_a_site_independent_field_is_exact_at_every_tool_site(self):
        v = site_samples("vanilla", (4, 7))
        t = site_samples("tool", (4, 7, 9), stamina=10.0)
        t["P12a@site9"] = site_samples("tool", (9,), stamina=9.5)["P12a@site9"]   # a site vanilla never drew
        rows, findings = C.compare_pooled(C.pool_classify(v), v, t)
        keys = [f[0] for f in findings["exact_diff"]]
        self.assertEqual(keys, ["light@control+%d.stats.Stamina" % k for k in range(4)])
        k, want, got, group, n = findings["exact_diff"][0]
        self.assertEqual((want, got, group, n), (10.0, 9.5, "P12a@site9", 2))
        self.assertGreaterEqual(rows["2"]["exact match"], 4)                      # Thirst at +0..+3
        self.assertGreaterEqual(rows["10"]["by site"], 1)                         # the wreck's x: the site tables'

    def test_the_clocks_are_checked_over_all_sites(self):
        v = site_samples("vanilla", (4, 7))
        t = site_samples("tool", (4, 7))
        for f in t["P12a@site7"]:
            f["p12.control.tsl"] = 24.5                                           # T-0623's shape at one site
        rows, findings = C.compare_pooled(C.pool_classify(v), v, t)
        self.assertEqual([k for k, _j in findings["out of range"]], ["p12.control.tsl"])
        self.assertEqual(rows["6"]["in range"], 1)                                # time_of_day

    def test_enemies_and_greebles_stay_within_a_site(self):
        v = site_samples("vanilla", (4, 7), cannibals=lambda site, i: 12 + i)
        t = site_samples("tool", (4, 7), cannibals=lambda site, i: 30 + i)        # far off - and still not pooled
        rows, findings = C.compare_pooled(C.pool_classify(v), v, t)
        self.assertEqual(findings["different"], [])
        self.assertGreaterEqual(rows["8"]["within site"], 4)
        self.assertEqual(rows["8"].get("different", 0), 0)


class Blocked(unittest.TestCase):
    def test_the_smallest_p(self):
        self.assertAlmostEqual(C.min_blocked_p([([1, 2], [3, 4])]), C.min_permutation_p(2, 2))   # one block = unblocked
        self.assertAlmostEqual(C.min_blocked_p([([1, 2], [3, 4])] * 6), 2.0 / 6 ** 6)
        self.assertAlmostEqual(C.min_blocked_p([([1, 2], [3]), ([1], [3, 4])]), 1.0 / 9)         # not balanced: no mirror
        self.assertEqual(C.min_blocked_p([([1], [2])]), 1.0)

    def test_the_weighted_difference(self):
        diff, mv = C.blocked_diff([([10.0, 12.0], [13.0, 15.0]), ([100.0], [101.0, 102.0, 103.0])])
        # weights 1 and 0.75: (1 * 3 + 0.75 * 2) / 1.75
        self.assertAlmostEqual(diff, 4.5 / 1.75)
        self.assertAlmostEqual(mv, (11.0 + 75.0) / 1.75)

    def test_a_shift_too_small_a_site_shows_over_six(self):
        # 2 against 2 at a site can never reach p < 0.01 (the smallest is 1/3) ...
        rng = random.Random(7)
        blocks = []
        for site in range(6):
            base = 100.0 * (site + 1)                                             # the site's own level
            blocks.append(([base + rng.random(), base + rng.random()], [base + 30 + rng.random(), base + 30 + rng.random()]))
        self.assertEqual(C.judge_random(*blocks[0])["verdict"], "n too small")
        # ... the same shift at every site, the site as a block, does
        j = C.judge_blocked(blocks)
        self.assertEqual(j["verdict"], "different")
        self.assertEqual((j["blocks"], j["n_v"], j["n_t"]), (6, 12, 12))
        self.assertLess(j["p"], 0.01)
        self.assertAlmostEqual(j["t_mean"] - j["v_mean"], 30.0, delta=0.6)

    def test_site_levels_alone_are_no_difference(self):
        # vanilla mostly at the low site, the tool mostly at the high one, no side effect at either:
        # pooled without blocks the sides differ, with the site as a block they do not.
        rng = random.Random(3)
        low_v = [10 + rng.random() for _ in range(9)]
        low_t = [10 + rng.random() for _ in range(1)]
        high_v = [50 + rng.random() for _ in range(1)]
        high_t = [50 + rng.random() for _ in range(9)]
        self.assertEqual(C.judge_random(low_v + high_v, low_t + high_t)["verdict"], "different")
        j = C.judge_blocked([(low_v, low_t), (high_v, high_t)])
        self.assertNotEqual(j["verdict"], "different")
        self.assertGreater(j["p"], 0.05)

    def test_equal_everywhere_is_equivalent_and_an_empty_side_is_no_block(self):
        j = C.judge_blocked([([5.0, 5.0], [5.0, 5.0]), ([5.0], [5.0])])
        self.assertEqual((j["verdict"], j["p"], j["ci90"]), ("equivalent", 1.0, (0.0, 0.0)))
        self.assertEqual(C.judge_blocked([([1.0, 2.0], [])])["verdict"], "no block")
        j = C.judge_blocked([([1.0, 2.0], []), ([1.0, 2.0, 3.0], [1.5, 2.5, 2.0])])
        self.assertEqual(j["blocks"], 1)

    def test_too_few_blocks_say_so(self):
        j = C.judge_blocked([([10.0, 11.0], [14.0, 15.0]), ([20.0, 21.0], [24.0, 26.0])])
        self.assertEqual(j["verdict"], "n too small")                             # 2 / 36 at best
        self.assertAlmostEqual(j["min_p"], 2.0 / 36)

    def test_a_random_field_is_judged_over_the_sites(self):
        # a clock-driven light field 0.3 % apart on the two sides at each of 6 sites - one value a side a site
        # would be "n too small" site by site
        sites = (4, 7, 0, 9)
        rng = random.Random(11)

        def with_noise(side, shift):
            groups = site_samples(side, sites)
            for g in groups.values():
                for f in g:
                    f["light@control+3.clock.time_of_day"] = 303.80 + shift + rng.random() * 0.002
            return groups
        v, t = with_noise("vanilla", 0.0), with_noise("tool", 1.0)
        rows, findings = C.compare_pooled(C.pool_classify(v), v, t)
        self.assertEqual([k for k, _j in findings["different"]], ["light@control+3.clock.time_of_day"])
        t = with_noise("tool", 0.0)
        rows, findings = C.compare_pooled(C.pool_classify(v), v, t)
        self.assertEqual(findings["different"], [])
        self.assertEqual(rows["6"]["equivalent"], 1)


class PooledReport(unittest.TestCase):
    def _lists(self, groups, side):
        return [("P12a", {"side": side}, f, "%s-%s-%d" % (side, g, i)) for g in sorted(groups) for i, f in enumerate(groups[g])]

    def test_the_pooled_section_follows_the_sites(self):
        v = site_samples("vanilla", (4, 7))
        t = site_samples("tool", (4, 7, 9), stamina=9.5)
        out = []
        res = C.report(self._lists(v, "vanilla"), self._lists(t, "tool"), log=out.append)
        self.assertEqual(sorted(res), ["P12a@pooled", "P12a@site4", "P12a@site7"])
        pooled = res["P12a@pooled"]
        self.assertEqual(pooled["sites"], ["P12a@site4", "P12a@site7"])
        self.assertEqual(pooled["tv"]["tool_only_sites"], ["P12a@site9"])
        self.assertEqual(pooled["tv"]["counts"]["exact_diff"], 4)                 # Stamina at +0..+3
        text = "\n".join(out)
        self.assertIn("!! P12a@site9: 2 tool sample(s) and no vanilla sample - only the pooled", text)
        self.assertIn("lights after control, vanilla: phase 0.000..0.000 s over 4 sample(s): timed from control", text)
        self.assertLess(text.index("== P12a@site7"), text.index("== P12a@pooled"))

    def test_one_site_is_not_pooled_and_a_save_load_never(self):
        v = site_samples("vanilla", (4,))
        self.assertEqual(sorted(C.report(self._lists(v, "vanilla"), None, log=quiet)), ["P12a@site4"])
        p1 = [("P1", {}, C.load_sample(sample("vanilla", "P1", n, 14))[1], "f%d" % n) for n in (1, 2)]
        self.assertEqual(sorted(C.report(p1, None, log=quiet)), ["P1"])
        self.assertEqual(C.site_base("P12a@site11"), "P12a")
        self.assertIsNone(C.site_base("P12a@site?"))
        self.assertIsNone(C.site_base("P1"))

    def test_tool_path_compares_another_path_against_vanillas(self):
        d = tempfile.mkdtemp()
        try:
            n = 0
            for side, path, site in (("vanilla", "P12a", 4), ("vanilla", "P12a", 4), ("tool", "P12c1", 4), ("tool", "P12a", 4)):
                n += 1
                os.makedirs(os.path.join(d, side), exist_ok=True)
                with open(os.path.join(d, side, "x-%s-s%d-L1.jsonl" % (path, n)), "w", encoding="utf-8") as f:
                    f.write("\n".join(p12_lights(side, n, site, 0.0, WRECK[site], path=path,
                                                 stamina=9.0 if path == "P12c1" else 10.0)) + "\n")
            out = io.StringIO()
            with contextlib.redirect_stdout(out):
                code = C.main(["--vanilla", os.path.join(d, "vanilla"), "--tool", os.path.join(d, "tool"),
                               "--path", "P12a", "--tool-path", "P12c1", "--json", os.path.join(d, "r.json")])
            self.assertEqual(code, 0)
            self.assertIn("the tool's P12c1 samples (1) against vanilla's P12a", out.getvalue())
            self.assertIn("light@control+1.stats.Stamina  V=10.0  T=9.0", out.getvalue())
            with open(os.path.join(d, "r.json"), encoding="utf-8") as f:
                self.assertEqual(len(json.load(f)["P12a@site4"]["tv"]["tool_files"]), 1)
            with contextlib.redirect_stdout(io.StringIO()):
                self.assertEqual(C.main(["--vanilla", os.path.join(d, "vanilla"), "--tool-path", "P12c1"]), 2)
        finally:
            shutil.rmtree(d)


class Cli(unittest.TestCase):
    def test_folders(self):
        d = tempfile.mkdtemp()
        try:
            for side, n, can in (("vanilla", 1, 15), ("vanilla", 2, 18), ("tool", 1, 16)):
                os.makedirs(os.path.join(d, side), exist_ok=True)
                with open(os.path.join(d, side, "x-P1-s%d-L1.jsonl" % n), "w", encoding="utf-8") as f:
                    f.write("\n".join(sample(side, "P1", n, can)) + "\n")
            out = []
            res = C.report(C.load_dir(os.path.join(d, "vanilla")), C.load_dir(os.path.join(d, "tool")), log=out.append)
            self.assertIn("P1", res)
            self.assertIn("tv", res["P1"])
            self.assertTrue(any("vanilla A/A over 2 sample(s)" in l for l in out))
            with contextlib.redirect_stdout(io.StringIO()):
                code = C.main(["--vanilla", os.path.join(d, "vanilla"), "--tool", os.path.join(d, "tool"),
                               "--json", os.path.join(d, "r.json")])
            self.assertEqual(code, 0)
            self.assertTrue(os.path.isfile(os.path.join(d, "r.json")))
            # parity-drive's rejects sit beside the sides: a parent folder as --vanilla does not take them in
            os.makedirs(os.path.join(d, "rejected", "vanilla"))
            with open(os.path.join(d, "rejected", "vanilla", "x-P1-s9-L1.jsonl"), "w", encoding="utf-8") as f:
                f.write("\n".join(sample("vanilla", "P1", 9, 99)) + "\n")
            self.assertEqual(len(C.load_dir(d)), 3)
        finally:
            shutil.rmtree(d)


if __name__ == "__main__":
    unittest.main()
