"""Tests for scripts/parity-side.py on a fake install (T-0533).

    python scripts/tests/test_parity_side.py
"""
import importlib.util
import os
import shutil
import tempfile
import unittest

HERE = os.path.dirname(os.path.abspath(__file__))
_spec = importlib.util.spec_from_file_location("parity_side", os.path.join(HERE, "..", "parity-side.py"))
P = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(P)


def closed():
    return False


def running():
    return True


def quiet(*_a):
    pass


class ParitySide(unittest.TestCase):
    def setUp(self):
        self.game = tempfile.mkdtemp()
        b = os.path.join(self.game, "BepInEx")
        for folder in ("plugins", "patchers", "core"):
            os.makedirs(os.path.join(b, folder))
        self.write("plugins/ForestOverlay.dll", b"tool dll")
        self.write("plugins/ForestOverlay.dll.bak", b"old tool dll")
        self.write("plugins/Other.dll", b"another mod")
        self.write("patchers/ForestOverlay.Updater.dll", b"patcher")
        self.write("patchers/ForestOverlay.Updater.dll.old", b"old patcher")
        self.write("core/BepInEx.dll", b"core")

    def tearDown(self):
        shutil.rmtree(self.game)

    def write(self, rel, data):
        with open(os.path.join(self.game, "BepInEx", rel), "wb") as f:
            f.write(data)

    def test_round_trip_keeps_every_byte(self):
        before = P.state(self.game)
        self.assertEqual(P.side(self.game), "tool")
        P.to_vanilla(self.game, running=closed, log=quiet)
        self.assertEqual(P.side(self.game), "vanilla")
        self.assertEqual(sorted(P.state(self.game)), ["plugins/Other.dll"])
        P.to_tool(self.game, running=closed, log=quiet)
        self.assertEqual(P.state(self.game), before)
        self.assertEqual(P.side(self.game), "tool")
        self.assertFalse(os.path.exists(P.aside_dir(self.game)))

    def test_refuses_while_the_game_runs(self):
        with self.assertRaises(P.SideError):
            P.to_vanilla(self.game, running=running, log=quiet)
        self.assertEqual(P.side(self.game), "tool")

    def test_refuses_twice(self):
        P.to_vanilla(self.game, running=closed, log=quiet)
        with self.assertRaises(P.SideError):
            P.to_vanilla(self.game, running=closed, log=quiet)

    def test_tool_refuses_a_changed_file(self):
        P.to_vanilla(self.game, running=closed, log=quiet)
        with open(os.path.join(P.aside_dir(self.game), "plugins", "ForestOverlay.dll"), "wb") as f:
            f.write(b"tampered")
        with self.assertRaises(P.SideError) as e:
            P.to_tool(self.game, running=closed, log=quiet)
        self.assertIn("changed while aside", str(e.exception))

    def test_tool_refuses_to_overwrite(self):
        P.to_vanilla(self.game, running=closed, log=quiet)
        self.write("plugins/ForestOverlay.dll", b"a new one")
        with self.assertRaises(P.SideError):
            P.to_tool(self.game, running=closed, log=quiet)

    def test_sampler_install_and_remove(self):
        build = os.path.join(self.game, "ParitySampler.dll")
        with open(build, "wb") as f:
            f.write(b"sampler")
        P.sampler(self.game, "install", build=build, running=closed, log=quiet)
        self.assertIn("plugins/ParitySampler.dll", P.state(self.game))
        P.sampler(self.game, "remove", build=build, running=closed, log=quiet)
        self.assertNotIn("plugins/ParitySampler.dll", P.state(self.game))

    def test_state_hash_is_order_free_and_content_bound(self):
        a = {"plugins/a.dll": "1", "patchers/b.dll": "2"}
        self.assertEqual(P.state_hash(a), P.state_hash(dict(reversed(list(a.items())))))
        self.assertNotEqual(P.state_hash(a), P.state_hash({"plugins/a.dll": "1", "patchers/b.dll": "3"}))


if __name__ == "__main__":
    unittest.main()
