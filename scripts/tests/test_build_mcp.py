"""Tests for scripts/build-mcp.py: when the forest MCP server counts as stale.

    python scripts/tests/test_build_mcp.py
"""
import importlib.util
import os
import shutil
import tempfile
import unittest

HERE = os.path.dirname(os.path.abspath(__file__))
_spec = importlib.util.spec_from_file_location("build_mcp", os.path.join(HERE, "..", "build-mcp.py"))
B = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(B)


class Stale(unittest.TestCase):
    def test_missing_build_is_stale(self):
        self.assertTrue(B.stale(None, 100.0))

    def test_older_build_is_stale(self):
        self.assertTrue(B.stale(99.0, 100.0))

    def test_newer_build_is_current(self):
        self.assertFalse(B.stale(101.0, 100.0))


class Tree(unittest.TestCase):
    def setUp(self):
        self.d = tempfile.mkdtemp()
        self.src = os.path.join(self.d, "BridgeMcp")
        self.out = os.path.join(self.src, "bin", "Release", "net8.0")
        os.makedirs(self.out)
        os.makedirs(os.path.join(self.src, "obj"))
        self.cs = os.path.join(self.src, "Tools.cs")
        open(self.cs, "w").close()
        os.utime(self.cs, (1000, 1000))
        self.dll = os.path.join(self.out, "forest-bridge-mcp.dll")

    def tearDown(self):
        shutil.rmtree(self.d, ignore_errors=True)

    def test_bin_and_obj_do_not_count_as_source(self):
        gen = os.path.join(self.src, "obj", "Gen.cs")
        open(gen, "w").close()
        os.utime(gen, (5000, 5000))
        self.assertEqual(B.source_time(self.src), 1000)

    def test_staleness_against_the_dll(self):
        self.assertTrue(B.staleness(self.src, self.dll)[0])           # not built
        open(self.dll, "w").close()
        os.utime(self.dll, (900, 900))
        self.assertTrue(B.staleness(self.src, self.dll)[0])           # older than Tools.cs
        os.utime(self.dll, (2000, 2000))
        self.assertEqual(B.staleness(self.src, self.dll), (False, "current"))

    def test_move_aside_then_delete_old(self):
        open(self.dll, "w").close()
        B.move_aside(self.out)
        self.assertFalse(os.path.exists(self.dll))
        self.assertEqual(len([f for f in os.listdir(self.out) if ".old-" in f]), 1)
        self.assertEqual(B.delete_old(self.out), 0)
        self.assertEqual(os.listdir(self.out), [])


if __name__ == "__main__":
    unittest.main()
