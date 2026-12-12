import hashlib
import importlib.util
import os
import unittest

HERE = os.path.dirname(os.path.abspath(__file__))
spec = importlib.util.spec_from_file_location("promote", os.path.join(HERE, "..", "promote.py"))
promote = importlib.util.module_from_spec(spec)
spec.loader.exec_module(promote)


def line(data, name, star=False):
    return "%s %s%s" % (hashlib.sha256(data).hexdigest(), "*" if star else " ", name)


class PromoteTests(unittest.TestCase):
    RUN, PACK = b"MZrun", b"MZpack"

    def sums(self):
        return promote.parse_sums("\n".join([line(self.RUN, "ForestOverlay.dll"),
                                             line(self.PACK, "ForestOverlay.Practice.dll", star=True), "junk"]))

    def test_parse_reads_both_modes_and_skips_junk(self):
        s = self.sums()
        self.assertEqual(set(s), {"ForestOverlay.dll", "ForestOverlay.Practice.dll"})

    def test_matching_files_have_no_problems(self):
        self.assertEqual([], promote.problems(self.sums(), {"ForestOverlay.dll": self.RUN,
                                                            "ForestOverlay.Practice.dll": self.PACK}))

    def test_a_changed_or_missing_file_is_refused(self):
        bad = promote.problems(self.sums(), {"ForestOverlay.dll": b"MZother"})
        self.assertEqual(2, len(bad))
        self.assertIn("does not match", bad[0])
        self.assertIn("not downloadable", bad[1])

    def test_a_file_the_list_does_not_name_is_refused(self):
        bad = promote.problems({}, {"ForestOverlay.dll": self.RUN, "ForestOverlay.Practice.dll": self.PACK})
        self.assertEqual(2, len(bad))
        self.assertIn("no line", bad[0])


class Milestone(unittest.TestCase):
    LOG = ("# Changelog\n\n## v0.25.3 - 2026-12-20\n\n- Fixed: Crash on load.\n- New: Ghost line.\n\n"
           "## v0.25.2 - 2026-12-19\n\n- Changed: Wider HUD.\n- New: Ghost line.\n\n"
           "## v0.25.1 - 2026-12-18\n\n- Old untagged bullet.\n\n"
           "## v0.24.9 - 2026-12-01\n\n### New\n\n- Earlier milestone.\n")

    def test_groups_every_section_since_the_last_grouped_one(self):
        notes, folded = promote.grouped_notes(self.LOG, "0.25.3")
        self.assertEqual(folded, ["0.25.1", "0.25.2", "0.25.3"])
        self.assertEqual(notes, "### New\n\n- Ghost line.\n\n### Changed\n\n- Old untagged bullet.\n"
                                "- Wider HUD.\n\n### Fixed\n\n- Crash on load.\n")

    def test_since_bounds_it_and_missing_anchor_is_an_error(self):
        _, folded = promote.grouped_notes(self.LOG, "0.25.3", "0.25.1")
        self.assertEqual(folded, ["0.25.2", "0.25.3"])
        with self.assertRaises(ValueError):
            promote.grouped_notes("## v0.25.3 - d\n\n- New: x\n", "0.25.3")
        with self.assertRaises(ValueError):
            promote.grouped_notes(self.LOG, "0.25.9")

    def test_milestone_replaces_its_section_and_keeps_the_rest(self):
        notes, _ = promote.grouped_notes(self.LOG, "0.25.3")
        out = promote.with_milestone(self.LOG.replace("\n", "\r\n"), "0.25.3", notes, "2026-12-21")
        self.assertIn("## v0.25.3 - 2026-12-21\r\n\r\n### New", out)
        self.assertNotIn("- Fixed: Crash on load.", out)
        self.assertIn("## v0.25.2 - 2026-12-19", out)
        self.assertEqual(out.count("## v0.25.3"), 1)


if __name__ == "__main__":
    unittest.main()
