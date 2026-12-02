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
        with self.assertRaises(D.DriveError):
            D.plan("P3", "vanilla")
        with self.assertRaises(D.DriveError):
            D.plan("P1", "observer")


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


if __name__ == "__main__":
    unittest.main()
