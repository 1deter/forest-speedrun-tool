"""The game's own settings in the registry, byte for byte: read, kept in a file, written back (round 22 of the test plan).

Unity stores a float as a REG_DWORD of 8 bytes. Python's winreg reads 4 of them and writes 4 back, which empties the
value, so the bytes go through the Windows calls themselves. The file stays until what was written back has been read
again and is the same; a play that was cut off leaves it, and the next one puts that back."""
import json
import os
import time
from pathlib import Path

# In the home folder: two installs of the game share one registry key.
KEPT = Path.home() / "forest-registry-before-round22.json"
OLD_HOURS = 24


class Key:
    """One open key of HKEY_CURRENT_USER. `all()` = {name: (type, bytes)}."""

    def __init__(self, path):
        import ctypes
        import winreg
        self.c, self.reg, self.api = ctypes, winreg, ctypes.WinDLL("advapi32")
        self.key = winreg.OpenKey(winreg.HKEY_CURRENT_USER, path, 0, winreg.KEY_READ | winreg.KEY_WRITE)

    def __enter__(self):
        return self

    def __exit__(self, *_):
        self.key.Close()

    def names(self):
        return [self.reg.EnumValue(self.key, i)[0] for i in range(self.reg.QueryInfoKey(self.key)[1])]

    def read(self, name):
        c, h = self.c, self.c.c_void_p(int(self.key))
        kind, size = c.c_ulong(), c.c_ulong(0)
        self._ok(self.api.RegQueryValueExW(h, c.c_wchar_p(name), None, c.byref(kind), None, c.byref(size)), name)
        data = c.create_string_buffer(max(size.value, 1))
        self._ok(self.api.RegQueryValueExW(h, c.c_wchar_p(name), None, c.byref(kind), data, c.byref(size)), name)
        return kind.value, data.raw[:size.value]

    def write(self, name, kind, data):
        c = self.c
        self._ok(self.api.RegSetValueExW(c.c_void_p(int(self.key)), c.c_wchar_p(name), c.c_ulong(0), c.c_ulong(kind), data, c.c_ulong(len(data))), name)

    def delete(self, name):
        self.reg.DeleteValue(self.key, name)

    def all(self):
        return {n: self.read(n) for n in self.names()}

    @staticmethod
    def _ok(code, name):
        if code:
            raise OSError("the registry answered %d for %s" % (code, name))


def keep(path, file=None, key=Key):
    """Keeps the key's values in `file`, or takes up the file a cut-off play left. Gives back (what writes them back, a
    line to print or ""). OSError when that can't be done: then nothing may be changed."""
    file, line = Path(file or KEPT), ""
    if file.exists():
        hours = (time.time() - file.stat().st_mtime) / 3600
        if hours > OLD_HOURS:
            raise OSError("%s is %d hours old: a play was cut off then and the settings may have been changed since; delete it if the game's options are right" % (file, hours))
        line = "a play cut off %.1f hours ago left %s: at the end those settings come back" % (hours, file)
    else:
        with key(path) as k:
            now = k.all()
        if not now:
            raise OSError("no settings of the game under %s" % path)
        part = file.with_suffix(".part")
        part.write_text(json.dumps({"path": path, "values": {n: [t, d.hex()] for n, (t, d) in now.items()}}), encoding="utf-8")
        os.replace(str(part), str(file))
    try:
        kept = json.loads(file.read_text(encoding="utf-8"))
        want = {n: (t, bytes.fromhex(d)) for n, (t, d) in kept["values"].items()}
        same = kept["path"] == path
    except (ValueError, KeyError, TypeError, AttributeError) as e:
        raise OSError("%s can't be read (%s)" % (file, e))
    if not same or not want:
        raise OSError("%s holds nothing for %s" % (file, path))

    def back():
        with key(path) as k:
            for n in k.names():
                if n not in want:
                    k.delete(n)
            for n, (t, d) in want.items():
                k.write(n, t, d)
            wrong = sorted(n for n, v in k.all().items() if want.get(n) != v) + sorted(set(want) - set(k.names()))
        if wrong:
            raise OSError("%d of the game's settings did not come back (%s); they are in %s" % (len(wrong), ", ".join(wrong[:4]), file))
        file.unlink()
    return back, line
