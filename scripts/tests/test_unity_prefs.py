"""scripts/unity_prefs.py: the game's settings come back byte for byte, also after a play that was cut off."""
import os
import struct
import sys
import tempfile
import time
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
import unity_prefs as U

FOV = (4, struct.pack("<d", 95.0))   # a float as Unity stores it: REG_DWORD, 8 bytes


class Store:
    """Stands in for the registry; `deaf` = names whose writes are lost."""

    def __init__(self, values, deaf=()):
        self.values, self.deaf = dict(values), deaf

    def __call__(self, path):
        return self

    def __enter__(self):
        return self

    def __exit__(self, *_):
        pass

    def names(self):
        return list(self.values)

    def all(self):
        return dict(self.values)

    def write(self, name, kind, data):
        if name not in self.deaf:
            self.values[name] = (kind, data)

    def delete(self, name):
        del self.values[name]


class Prefs(unittest.TestCase):
    def setUp(self):
        self.dir = tempfile.TemporaryDirectory()
        self.addCleanup(self.dir.cleanup)
        self.file = Path(self.dir.name) / "kept.json"
        self.was = {"Fov": FOV, "Volume": (4, b"\x05\0\0\0"), "Keys": (3, b"\0\xffa"), "Empty": (3, b"")}

    def keep(self, store):
        return U.keep("Software\\X", self.file, store)

    def test_comes_back_whole(self):
        s = Store(self.was)
        back, line = self.keep(s)
        self.assertEqual(line, "")
        s.values.update(Fov=(4, b"\0" * 8), New=(4, b"\1\0\0\0"))
        del s.values["Keys"]
        back()
        self.assertEqual(s.values, self.was)
        self.assertFalse(self.file.exists())

    def test_cut_off(self):
        s = Store(self.was)
        self.keep(s)
        s.values["Fov"] = (4, b"\0" * 8)
        back, line = self.keep(s)
        self.assertIn("cut off", line)
        back()
        self.assertEqual(s.values, self.was)

    def test_file_stays_when_a_value_does_not_come_back(self):
        s = Store(self.was, deaf=("Fov",))
        back, _ = self.keep(s)
        s.values["Fov"] = (4, b"\0" * 8)
        with self.assertRaisesRegex(OSError, "Fov"):
            back()
        self.assertTrue(self.file.exists())

    def test_refuses(self):
        with self.assertRaises(OSError):
            self.keep(Store({}))
        self.assertFalse(self.file.exists())
        self.keep(Store(self.was))
        os.utime(self.file, (time.time() - 30 * 3600,) * 2)
        with self.assertRaisesRegex(OSError, "hours old"):
            self.keep(Store(self.was))
        self.file.write_text("[1]", encoding="utf-8")
        with self.assertRaisesRegex(OSError, "can't be read"):
            self.keep(Store(self.was))


if __name__ == "__main__":
    unittest.main()
