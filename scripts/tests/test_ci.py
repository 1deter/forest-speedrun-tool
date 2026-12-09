"""CI runs every scripts/tests file (T-0147): build.yml discovers them instead of listing them."""
import os
import re
import unittest

HERE = os.path.dirname(os.path.abspath(__file__))
WORKFLOWS = os.path.join(HERE, "..", "..", ".github", "workflows")


def read(name):
    with open(os.path.join(WORKFLOWS, name), encoding="utf-8") as f:
        return f.read()


class ScriptTestsInCi(unittest.TestCase):
    def test_build_discovers_every_test_file(self):
        self.assertRegex(read("build.yml"), r"python3? -m unittest discover (-s )?scripts/tests")

    def test_build_lists_no_single_test_file(self):
        # a hand-kept list is how test_agent_cost / test_watch_deploy went unrun
        self.assertEqual(re.findall(r"scripts/tests/test_\w+\.py", read("build.yml")), [])

    def test_discovery_matches_the_files(self):
        names = [n for n in os.listdir(HERE) if re.match(r"test.*\.py$", n)]
        self.assertTrue(names, "unittest discover's default pattern finds nothing")


class WorkflowsParse(unittest.TestCase):
    # T-0475: a run block whose text fell to column 0 ended the block early;
    # GitHub rejects such a file whole (no release at all) and nothing local read it.
    def test_every_workflow_is_valid_yaml(self):
        try:
            import yaml
        except ImportError:
            self.skipTest("PyYAML not installed")
        for name in sorted(os.listdir(WORKFLOWS)):
            if name.endswith((".yml", ".yaml")):
                with self.subTest(workflow=name):
                    self.assertIsInstance(yaml.safe_load(read(name)), dict)

    def test_the_release_publishes_the_hash_list_as_a_pre_release(self):
        text = read("build.yml")
        self.assertIn("SHA256SUMS.txt", text)
        self.assertRegex(text, r"prerelease: true")
        self.assertRegex(text, r"make_latest: false")


if __name__ == "__main__":
    unittest.main()
