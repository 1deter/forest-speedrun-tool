"""Tests for the pure parts of scripts/watch-deploy.py.

    python scripts/tests/test_watch_deploy.py
"""
import importlib.util
import os
import unittest

HERE = os.path.dirname(os.path.abspath(__file__))
_spec = importlib.util.spec_from_file_location("watch_deploy", os.path.join(HERE, "..", "watch-deploy.py"))
W = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(W)


class Started(unittest.TestCase):
    def test_docker_time(self):
        self.assertEqual(W.parse_started("2026-10-07T04:31:02.123456789Z\n"), 1791347462)

    def test_junk(self):
        self.assertIsNone(W.parse_started("junk"))


class Paths(unittest.TestCase):
    def test_match_workflows(self):
        # The watcher's paths mirror the workflows' push paths.
        for name, c in W.TARGETS.items():
            wf = open(os.path.join(HERE, "..", "..", ".github", "workflows", name + ".yml"), encoding="utf-8").read()
            push = wf.split("pull_request:")[0]
            listed = [l.strip().strip("-' ").rstrip("/*") for l in push.splitlines() if l.strip().startswith("- '")]
            self.assertEqual(sorted(listed), sorted(c["paths"]), name)

    def test_site_not_all_of_data(self):
        # Only the Data files the site uses deploy it (T-0477), so the watcher must not wait on the rest.
        self.assertNotIn("src/Data", W.TARGETS["site"]["paths"])
        self.assertIn("src/Data/ForestOverlay.Data.csproj", W.TARGETS["site"]["paths"])

    def test_listed_data_files_are_closed(self):
        # The site compiles all of src/Data, but deploys on the listed files only: a listed file that
        # uses a type from an unlisted one would silently lose deploys.
        import glob
        import re
        root = os.path.join(HERE, "..", "..")
        listed = {os.path.basename(p) for p in W.TARGETS["site"]["paths"]
                  if p.startswith("src/Data/") and p.endswith(".cs")}
        declared = {}
        for f in glob.glob(os.path.join(root, "src", "Data", "*.cs")):
            # top-level types only (4-space indent in the namespace); nested names like Row collide
            for n in re.findall(r"^    (?:public |internal )?(?:static |sealed |abstract |partial )*"
                                r"(?:class|struct|enum|interface)\s+(\w+)",
                                open(f, encoding="utf-8-sig").read(), re.M):
                declared.setdefault(n, set()).add(os.path.basename(f))
        bad = []
        for f in sorted(listed):
            text = open(os.path.join(root, "src", "Data", f), encoding="utf-8-sig").read()
            text = re.sub(r"//.*", "", text)
            text = re.sub(r'"(?:[^"\\\n]|\\.)*"', '""', text)
            for n, files in declared.items():
                # a type use: `new N`, `N.Member` or `(N)`, not `x.N`, and not a member of the same name
                # (`new N(` is a use, not a member called N: it hid most of a run's line readers)
                used = re.search(r"(?<![\w.])(?:new\s+%s\b|%s\.\w)" % (n, n), text)
                member = re.search(r"\b(?!new\b)\w[\w<>,\[\]]*\s+%s\s*(?:=|;|\{|\()" % n, text) and not re.search(
                    r"\b(?:class|struct|enum|interface)\s+%s\b" % n, text)
                # a nested type of the same name in this file is its own (RunCategory.Feature vs Data.Feature)
                own = re.search(r"\b(?:class|struct|enum|interface)\s+%s\b" % n, text)
                if used and not member and not own and not files & listed:
                    bad.append("%s uses %s (in %s)" % (f, n, ", ".join(sorted(files))))
        self.assertEqual(bad, [], "add these files to site.yml's paths")


if __name__ == "__main__":
    unittest.main()
