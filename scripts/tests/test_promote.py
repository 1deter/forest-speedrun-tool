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


if __name__ == "__main__":
    unittest.main()
