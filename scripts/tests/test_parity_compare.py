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


class LogLines(unittest.TestCase):
    """T-0615: the sampler's info lines (errors_total.log_lines / log_first, 0.3.1)."""
    LINE = "<color=#f0f>UnloadUnusedAssets</color> @ "
    VANILLA = LINE + "TheForest.Utils.ResourcesHelper.UnloadUnusedAssets() < GreebleZonesManager.DelayedCleanUp()"
    TOOL = (LINE + "TheForest.Utils.ResourcesHelper.DMD<TheForest.Utils.ResourcesHelper::UnloadUnusedAssets>() < "
            "GreebleZonesManager.DMD<GreebleZonesManager::DelayedCleanUp>(.GreebleZonesManager )")

    def test_a_patched_frame_reads_as_its_method(self):
        self.assertEqual(C.plain_caller(self.TOOL), self.VANILLA)
        self.assertEqual(C.plain_caller(self.VANILLA), self.VANILLA)
        nested = "x @ TheForest.World.SceneUnloadInCave.DMD<TheForest.World.SceneUnloadInCave::DelayedCleanUp>(TheForest.World.SceneUnloadInCave )"
        self.assertEqual(C.plain_caller(nested), "x @ TheForest.World.SceneUnloadInCave.DelayedCleanUp()")

    def test_both_sides_share_the_key_and_a_missing_line_counts_zero(self):
        def heavy(lines, first):
            rec = {"type": "heavy", "seq": "h9", "reason": "cave_in+5",
                   "errors_total": {"warnings": 0, "logs": len(first), "errors": {}, "log_lines": lines, "log_first": first}}
            return sample("vanilla", "P8", 1, 17) + [json.dumps(rec)]
        other = self.VANILLA.replace("GreebleZonesManager.DelayedCleanUp", "TheForest.World.SceneUnloadInCave.DelayedCleanUp")
        _, v = C.load_sample(heavy({self.VANILLA: 1, other: 1}, [self.VANILLA, other]))
        _, t = C.load_sample(heavy({self.TOOL: 1}, [self.TOOL]))
        key = "heavy@cave_in+5.errors_total.log_lines." + self.VANILLA
        self.assertEqual((v[key], t[key]), (1, 1))
        missing = "heavy@cave_in+5.errors_total.log_lines." + other
        self.assertEqual(C.count_map(missing), (True, False))
        self.assertEqual((C.value(v, missing), C.value(t, missing)), (1, 0))
        self.assertEqual(t["heavy@cave_in+5.errors_total.log_first[0]"], self.VANILLA)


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
        self.assertEqual(sorted(res), ["P12a@site4", "P12a@site7"])
        only = C.report(v, None, path_filter="P12a", log=quiet)
        self.assertEqual(sorted(only), ["P12a@site4", "P12a@site7"])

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


class P12Pooled(unittest.TestCase):
    """--pool-sites (round 5): site-independent fields pooled, the site as a block, lights from control."""

    @staticmethod
    def _sample(side, n, site, cannibals, health=28.0, x=None):
        lines = sample(side, "P12a", n, cannibals)
        lines.append(json.dumps({"type": "event", "what": "planecrash", "detail": "site=%d utc=x unix=%d" % (site, 1797026000 + n)}))
        lines.append(json.dumps({"type": "event", "what": "control", "since_load": 14.6,
                                 "detail": "site=%d since_plane=14 tsl=16.45 time_of_day=303.38" % site}))
        lines.append(json.dumps({"type": "heavy", "seq": "h9", "reason": "control+5", "stats": {"Health": health},
                                 "player": {"pos": {"x": 100.0 * site if x is None else x}}, "enemies": {"cannibals": cannibals}}))
        for since in (14.6, 15.1, 15.6, 16.6):
            lines.append(json.dumps({"type": "light", "since_load": since, "stats": {"Thirst": 0.35 + since}}))
        return C.load_sample(lines)[1]

    def _sides(self, t_cannibals=(13, 15), t_health=28.0, t_x=None):
        v = {s: [self._sample("vanilla", n, s, c) for n, c in ((1, 13), (2, 15))] for s in (4, 7)}
        t = {s: [self._sample("tool", n, s, c, t_health, t_x) for n, c in zip((1, 2), t_cannibals)] for s in (4, 7)}
        return v, t

    def test_lights_are_keyed_from_control(self):
        f = self._sample("vanilla", 1, 4, 14)
        self.assertAlmostEqual(f["light@c+0.stats.Thirst"], 0.35 + 14.6)
        self.assertAlmostEqual(f["light@c+1.stats.Thirst"], 0.35 + 15.6)   # 15.1 is c+0 again (the first light of a second wins)
        self.assertAlmostEqual(f["light@c+2.stats.Thirst"], 0.35 + 16.6)
        self.assertIn("p12.load.light@2.stats.Health", f)                  # before control: kept, not judged
        self.assertFalse(any(k.startswith("light@") and not k.startswith("light@c+") for k in f))
        self.assertEqual(C.system_of("light@c+1.stats.Thirst"), "2")

    def test_equal_sides_pass(self):
        v, t = self._sides()
        rows, findings, sites = C.compare_pooled(v, t)
        self.assertEqual(sites, [4, 7])
        self.assertEqual(findings["exact_diff"], [])
        self.assertEqual(findings["different"], [])
        self.assertGreaterEqual(rows["2"]["site-independent"], 1)   # Health 28 at every site
        self.assertGreaterEqual(rows["1"]["site-dependent"], 1)     # the place is the site's

    def test_a_site_independent_field_off_in_one_tool_sample_is_an_exact_diff(self):
        v, t = self._sides()
        t[7][1]["heavy@control+5.stats.Health"] = 27.0
        _rows, findings, _sites = C.compare_pooled(v, t)
        self.assertEqual([(k, a, b) for k, a, b, _w in findings["exact_diff"]], [("heavy@control+5.stats.Health", 28.0, 27.0)])

    def test_a_site_dependent_field_is_compared_at_its_site(self):
        v, t = self._sides(t_x=400.0)   # site 4's place at both sites: wrong at site 7 only
        _rows, findings, _sites = C.compare_pooled(v, t)
        self.assertEqual([(k, a, b) for k, a, b, _w in findings["exact_diff"]], [("heavy@control+5.player.pos.x", 700.0, 400.0)])

    def test_a_site_without_two_vanilla_samples_is_left_out(self):
        v, t = self._sides()
        v[9] = [self._sample("vanilla", 1, 9, 14)]
        t[9] = [self._sample("tool", 1, 9, 99)]
        self.assertEqual(C.compare_pooled(v, t)[2], [4, 7])

    def test_cannibals_pickups_and_greebles_are_judged_within_a_site(self):
        # rule 4; live round 5: mutantAI lower on the tool side at two sites and higher at the rest read
        # "equivalent" in the blocked mean. The same numbers under a pooled key stay pooled.
        for k in ("heavy@control+5.census.by_type.mutantAI", "heavy@control+35.ai_summary.active.true",
                  "heavy@control+5.enemies.cannibals", "light@c+3.enemies.cannibals", "heavy@control+5.cells.mutantAI.1,-3",
                  "heavy@control+5.census.by_type.TheForest.Items.World.PickUp", "heavy@control+5.cells.TheForest.Items.World.PickUp.3,1",
                  "heavy@control+5.greebles.slots", "heavy@control+5.greebles.kind.Debris_MetalInnerChunk_High",
                  "heavy@control+5.census.by_type.mutantHitReceiver"):
            self.assertTrue(C.within_site(k), k)
        for k in ("heavy@control+5.census.gameobjects", "heavy@control+5.census.by_type.TreeHealth", "heavy@control+5.stats.Thirst",
                  "heavy@control+5.cells.animalAI.3,1", "heavy@control+5.census.by_type.animalAI", "statics@control+5.x.mutantController.n"):
            self.assertFalse(C.within_site(k), k)
        rng = random.Random(7)
        cann, pooled = "heavy@control+5.census.by_type.mutantAI", "heavy@control+5.census.gameobjects"
        v, t = {}, {}
        for site, shift in ((0, -3.0), (4, 3.0)):          # opposite signs: the mean over sites is 0
            v[site] = [dict((k, 14 + rng.random()) for k in (cann, pooled)) for _ in range(10)]
            t[site] = [dict((k, 14 + shift + rng.random()) for k in (cann, pooled)) for _ in range(10)]
        rows, findings, _sites = C.compare_pooled(v, t)
        diff = dict(findings["different"])
        self.assertIn(cann, diff)
        self.assertNotIn(pooled, diff)
        self.assertEqual(diff[cann]["sites_different"], [0, 4])
        self.assertTrue(diff[cann]["within_site"])
        self.assertEqual(rows["13"]["different"], 1)

    def test_a_within_site_field_takes_its_worst_site(self):
        same = {s: [14.0, 15.0, 13.0, 14.0] for s in (1, 2)}
        self.assertEqual(C.judge_within_sites(same, same)["verdict"], "equivalent")
        j = C.judge_within_sites({1: [14.0, 15.0], 2: [14.0, 15.0]}, {1: [14.0, 15.0], 2: [20.0, 21.0]})
        self.assertEqual(j["verdict"], "n too small")       # 2 v 2 cannot reach p 0.01: owed, not passed
        j = C.judge_within_sites({1: [14.0, 15.0], 2: [14.0, 15.0]}, {1: [14.0], 2: [20.0]})
        self.assertEqual((j["verdict"], j["site"]), ("out of range", 2))

    def test_a_shift_at_every_site_is_different_with_enough_sites(self):
        rng = random.Random(1)
        pooled, cann = "heavy@control+5.census.gameobjects", "heavy@control+5.enemies.cannibals"
        v = {s: [dict((k, 14 + rng.random()) for k in (pooled, cann)) for _ in range(3)] for s in range(8)}
        t = {s: [dict((k, 19 + rng.random()) for k in (pooled, cann)) for _ in range(3)] for s in range(8)}
        j = C.judge_blocked({s: [f[pooled] for f in v[s]] for s in v}, {s: [f[pooled] for f in t[s]] for s in t})
        self.assertEqual(j["verdict"], "different")
        _rows, findings, _sites = C.compare_pooled(v, t)
        self.assertEqual([k for k, _j in findings["different"]], [pooled])
        # rule 4: the cannibals are judged within a site, and 3 a side cannot reach p 0.01 there - owed, not pooled
        self.assertEqual([k for k, _j in findings["n too small"]], [cann])

    def test_a_site_effect_alone_is_not_a_difference(self):
        # each site has its own level (10 x the site), the sides agree within a site
        rng = random.Random(2)
        v = {s: [10.0 * s + rng.random() for _ in range(3)] for s in range(8)}
        t = {s: [10.0 * s + rng.random() for _ in range(3)] for s in range(8)}
        self.assertNotEqual(C.judge_blocked(v, t)["verdict"], "different")

    def test_cli_prints_the_pooled_table(self):
        d = tempfile.mkdtemp()
        try:
            for side in ("vanilla", "tool"):
                os.makedirs(os.path.join(d, side))
                for site in (4, 7):
                    for n in (1, 2):
                        lines = p12_sample(side, n + 10 * site, site, 16.45, 303.38)
                        with open(os.path.join(d, side, "x-P12a-s%d-L1.jsonl" % (n + 10 * site)), "w", encoding="utf-8") as f:
                            f.write("\n".join(lines) + "\n")
            out = io.StringIO()
            with contextlib.redirect_stdout(out):
                code = C.main(["--vanilla", os.path.join(d, "vanilla"), "--tool", os.path.join(d, "tool"), "--pool-sites"])
            self.assertEqual(code, 0)
            self.assertIn("== P12a over 2 site(s) 4,7: tool (4 sample(s)) vs vanilla (4), the site as a block ==", out.getvalue())
        finally:
            shutil.rmtree(d)


def spawn_events(side, n, at, anchor=None, steps=((3.9, 0), (5.2, 3), (5.3, 7), (5.6, 14))):
    """sample() plus the sampler's `spawn` events (T-0614): `steps` = (tsl, cannibals), the sample's
    second 0 at tsl `at` (FinishGameLoad, or the anchor when one is given)."""
    lines = [json.loads(l) for l in sample(side, "P2", n, steps[-1][1])]
    lines[0]["tsl"] = at
    if anchor is not None:
        lines[0]["anchor_tsl"] = anchor
    zero = anchor if anchor is not None else at
    for tsl, can in steps:
        lines.append({"type": "event", "what": "spawn", "detail": "cannibals=%d skinny_spawns=6" % can,
                      "tsl": tsl, "since_load": tsl - zero, "t": 90 + tsl})
    return [json.dumps(l) for l in lines]


class Anchor(unittest.TestCase):
    """T-0614: the world's own start is read on the level's clock, whatever the sample's second 0."""

    def test_spawn_events_are_fields_not_event_text(self):
        _h, f = C.load_sample(spawn_events("vanilla", 1, 1.33))
        self.assertEqual(f["event[0]"], "scene_loaded ForestMain_v08 Single")
        self.assertNotIn("event[1]", f)
        self.assertEqual(f["spawn.steps"], 4)
        self.assertAlmostEqual(f["spawn.first.tsl"], 5.2)
        self.assertAlmostEqual(f["spawn.first.since_load"], 3.87)
        self.assertAlmostEqual(f["spawn.full.tsl"], 5.6)
        self.assertEqual(f["spawn.cannibals"], 14)
        self.assertEqual(f["spawn.cannibals@tsl5.2"], 3)
        self.assertEqual(f["spawn.cannibals@tsl5.3"], 7)
        self.assertEqual(f["spawn.cannibals@tsl5.5"], 7)
        self.assertEqual(f["spawn.cannibals@tsl6.0"], 14)
        self.assertEqual(C.system_of("spawn.first.tsl"), "8")
        self.assertEqual(C.system_of("header.anchor_tsl"), "meta")
        self.assertEqual(C.system_of("header.tsl"), "meta")

    def test_a_count_before_the_first_read_is_not_made_up(self):
        _h, f = C.load_sample(spawn_events("vanilla", 1, 1.33, steps=((5.05, 0), (5.2, 3))))
        self.assertNotIn("spawn.cannibals@tsl5.0", f)
        self.assertEqual(f["spawn.cannibals@tsl5.1"], 0)

    def test_the_same_world_read_from_two_load_ends_differs_only_on_the_samples_clock(self):
        # the tool's load ends 85 ms of game time earlier: the same spawn course on the level's clock
        v = [C.load_sample(spawn_events("vanilla", n, 1.33))[1] for n in (1, 2, 3)]
        t = [C.load_sample(spawn_events("tool", n, 1.245))[1] for n in (1, 2, 3)]
        self.assertEqual({f["spawn.first.tsl"] for f in v + t}, {5.2})
        self.assertAlmostEqual(v[0]["spawn.first.since_load"], 3.87)
        self.assertAlmostEqual(t[0]["spawn.first.since_load"], 3.955)
        self.assertEqual(C.mixed_environment(v + t), [])   # both from FinishGameLoad: one anchor

    def test_samples_of_two_anchors_are_flagged(self):
        a = C.load_sample(spawn_events("vanilla", 1, 1.33, anchor=1.33))[1]
        b = C.load_sample(spawn_events("vanilla", 2, 1.33))[1]
        c = C.load_sample(spawn_events("tool", 1, 1.245, anchor=1.245))[1]
        self.assertEqual(C.mixed_environment([a, a]), [])
        self.assertEqual(C.mixed_environment([a, b]), ["anchor"])
        self.assertEqual(C.mixed_environment([a, c]), ["anchor"])

    def test_tsl_stamps_are_not_judged(self):
        lines = [json.loads(l) for l in sample("vanilla", "P1", 1, 17)]
        for l in lines:
            l["tsl"] = 6.25
        _h, f = C.load_sample([json.dumps(l) for l in lines])
        self.assertFalse([k for k in f if k.endswith(".tsl") and not k.startswith("header.")])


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
        finally:
            shutil.rmtree(d)


if __name__ == "__main__":
    unittest.main()
