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

    def test_a_wrapped_bullet_is_one_bullet(self):
        log = "## v0.25.3 - d\n\n- New: Ghost line that is long\n  and wraps here.\n- Fixed: Crash.\n"
        notes, _ = promote.grouped_notes(log, "0.25.3", "0.25.2")
        self.assertIn("- Ghost line that is long and wraps here.\n", notes)
        self.assertEqual(notes.count("\n- "), 2)

    def test_release_body_keeps_cis_hash_section(self):
        sums = "a" * 64 + "  ForestOverlay.dll\r\n" + "b" * 64 + "  ForestOverlay.Practice.dll\r\n"
        body = promote.release_body("### New\n\n- x\n", sums)
        self.assertEqual(body, "### New\n\n- x\n\n### SHA-256\n\n```\n" + "a" * 64 + "  ForestOverlay.dll\n"
                         + "b" * 64 + "  ForestOverlay.Practice.dll\n```\n")


class Main(unittest.TestCase):
    """--check checks hashes even when the changelog cannot be grouped; a real promote refuses."""
    def run_main(self, argv):
        import contextlib
        import io
        import tempfile
        dll = {"ForestOverlay.dll": b"MZrun", "ForestOverlay.Practice.dll": b"MZpack"}
        sums = "".join("%s  %s\n" % (hashlib.sha256(v).hexdigest(), k) for k, v in dll.items())
        calls = []

        def fetch(url):
            calls.append(url)
            name = url.rsplit("/", 1)[1]
            return sums.encode() if name == promote.SUMS else dll[name]
        d = tempfile.mkdtemp()
        log = os.path.join(d, "CHANGELOG.md")
        with open(log, "w") as f:
            f.write("## v0.25.3 - d\n\n- New: x\n")
        saved = (promote.fetch, promote.CHANGELOG, promote.subprocess.run)
        promote.fetch, promote.CHANGELOG = fetch, log
        promote.subprocess.run = lambda *a, **k: calls.append("gh") or self.fail("gh must not run")
        out = io.StringIO()
        try:
            with contextlib.redirect_stdout(out):
                rc = promote.main(argv)
        finally:
            promote.fetch, promote.CHANGELOG, promote.subprocess.run = saved
        return rc, out.getvalue(), calls

    def test_check_works_without_a_grouped_section(self):
        rc, out, _ = self.run_main(["0.25.3", "--check"])
        self.assertEqual(rc, 0)
        self.assertIn("checks out", out)
        self.assertIn("--since", out)

    def test_promote_refuses_without_since_before_any_write(self):
        rc, out, calls = self.run_main(["0.25.3"])
        self.assertEqual(rc, 1)
        self.assertIn("--since", out)
        self.assertEqual(calls, [])


if __name__ == "__main__":
    unittest.main()
