"""The game's own settings in the registry, byte for byte: read, kept in a file, written back (round 22 of the test plan).

Unity stores a float as a REG_DWORD of 8 bytes. Python's winreg reads 4 of them and writes 4 back, which empties the
value, so the bytes go through the Windows calls themselves. The file stays until what was written back has been read
again and is the same; a play that was cut off leaves it, and the next one puts that back."""
import json
import os
import re
import subprocess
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


def in_app():
    """The app package this process runs in, "" for none. A packaged app (the Claude app) and all it starts, the game too, keep
    registry changes in a copy of their own: a value read here may not be the one a game started from Steam uses."""
    if os.name != "nt":
        return ""
    import ctypes
    kernel, size = ctypes.WinDLL("kernel32"), ctypes.c_uint32(0)
    if kernel.GetCurrentPackageFullName(ctypes.byref(size), None) != 122:     # 122: a name is there, longer than nothing
        return ""
    name = ctypes.create_unicode_buffer(size.value)
    kernel.GetCurrentPackageFullName(ctypes.byref(size), name)
    return name.value.split("_")[0] or "a packaged app"


def outside(path, prefix):
    """{name: number} of the values as the rest of the PC has them: asked of Windows' own WMI service, which runs outside
    the app; only read. {} when it does not answer."""
    ask = ("$u = 2147483651; $k = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value + '\\%s'; $r = [wmiclass]'root\\default:StdRegProv'; "
           "$r.EnumValues($u, $k).sNames | Where-Object { $_ -like '%s*' } | ForEach-Object { $_ + '=' + $r.GetDWORDValue($u, $k, $_).uValue }") % (path, prefix)
    try:
        said = subprocess.run(["powershell", "-NoProfile", "-NonInteractive", "-Command", ask], capture_output=True, text=True, timeout=60).stdout
    except (OSError, subprocess.SubprocessError):
        return {}
    return {n: int(v) for n, _, v in (l.strip().rpartition("=") for l in said.splitlines()) if n and v.isdigit()}


class SavedWindow:
    """The window size the game saves (Unity's own values, "Screenmanager ..."), kept around a round and written back once
    the game is closed: a game that ends in a step with a size of its own saves that one. The file outlives a round that is
    killed; the next one takes it up. Each install has its file, the values are shared: while a round plays in another
    install (`plays(name)`), its file holds the size from before both. A file that isn't used is named with its size.
    What a round finds is what it puts back, so a size lost before it (a game started by hand or by e2e.py saves its own as
    it closes, also after the round beside it has ended) would be kept as the right one: a size that is not HOME is said
    at the start and is a problem at the end. It is never changed to HOME by itself: it may have been chosen.
    Started from the Claude app, this script and its games read and write the app's own copy of the registry (`in_app`). What
    is kept is then that copy; the author's setting is read beside it (`outside`), and only that one is judged."""
    PATH, NAMES, FILE = "Software\\SKS\\TheForest", "Screenmanager ", "forest-window-before-%s.json"
    HOME = "2560x1664"      # the author's own size on the test PC, in a window: change it here when they do

    def __init__(self, closed, say, install, plays=lambda name: False, key=Key, folder=None, app=None, real=outside):
        self.key, self.want, self.unkept, self.app, self.real, self.first = key, {}, [], "", real, {}
        folder = Path(folder or Path.home())
        self.file = folder / (self.FILE % install)
        if not closed:      # an open game keeps its size: each step puts back what it changed
            if self.file.exists():
                say("a round before this one left the game's saved window size in %s: it goes back when a round starts with the game closed" % self.file)
            else:
                say("the game is open, so this round does not keep the game's saved window size: look at it afterwards")
            return
        if key is Key and os.name != "nt":
            return
        try:
            own, others = {}, []
            for f in sorted(folder.glob(self.FILE % "*")):
                values, old = self._kept(f)
                name = f.name[len(self.FILE.split("%s")[0]):-len(self.FILE.split("%s")[1])]
                if f == self.file and values and not old:
                    own = values
                elif f != self.file and values and plays(name):
                    others.append(values)
                    say("the other install (%s) is in use: the window size kept there, %s, goes back at the end" % (name, self._words(values)))
                else:
                    say("%s, left by a round that was cut off, is not used%s: it holds %s; set the game's resolution by hand if that is the right one"
                        % (f, " (over %d hours old)" % OLD_HOURS if old else "", self._words(values)))
                    if f == self.file:
                        os.replace(str(f), str(f.with_suffix(".old")))
            with key(self.PATH) as k:
                now = self._size(k)
                self.want = own or (others[0] if others else now)
                if own and own != now:
                    say("a round before this one was cut off: the game's saved window size is back as it was")
                    self._write(k)
            if not self.want:
                raise OSError("none is saved")
            part = self.file.with_suffix(".part")
            part.write_text(json.dumps({n: [t, d.hex()] for n, (t, d) in self.want.items()}), encoding="utf-8")
            os.replace(str(part), str(self.file))
            self.app = (app or (in_app if key is Key else lambda: ""))()
            if self.app:
                self.first = self._real()
                say("the window size kept is %s, from the registry copy of the app this runs in (%s), which the games it starts use; the author's own setting is %s"
                    % (self._found(self.want), self.app, self._found(self.first) if self.first else "not read: Windows did not answer, look at it"))
            if self._lost():
                say("LOOK  " + self._lost())
        except OSError as e:
            self.want, self.unkept = {}, ["the game's saved window size could not be kept (%s): look at it" % e]
            say(self.unkept[0])

    @staticmethod
    def _kept(file):
        """(what a file holds, {} when it can't be read; whether it is so old that the size may have been changed since)."""
        try:
            old = time.time() - file.stat().st_mtime > OLD_HOURS * 3600
            return {n: (t, bytes.fromhex(d)) for n, (t, d) in json.loads(file.read_text(encoding="utf-8")).items()}, old
        except (OSError, ValueError, TypeError, AttributeError):
            return {}, False

    @staticmethod
    def _words(values):
        side = {k: next((int.from_bytes(d, "little") for n, (_, d) in values.items() if k in n), None) for k in ("Width", "Height")}
        return "%sx%s" % (side["Width"], side["Height"]) if None not in side.values() else "nothing that can be read"

    def _found(self, values):
        """The size, and that it fills the screen."""
        return self._words(values) + (" full screen" if any("fullscreen" in n.lower() and any(d) for n, (_, d) in values.items()) else "")

    def _real(self):
        """The author's own values, read outside the app; {} when they can't be."""
        return {n: (4, v.to_bytes(4, "little")) for n, v in self.real(self.PATH, self.NAMES).items()}

    def _lost(self):
        """What to say when the size kept is not the author's, else ""."""
        if self.app:
            now = self._found(self.first)
            return "" if not self.first or now == self.HOME else "the author's own saved window size was %s before this round, not %s: set the resolution in a game started from Steam" % (now, self.HOME)
        found = self._found(self.want)
        return "" if found == self.HOME else ("the game's saved window size was %s before this round, not the author's %s: it was lost before, and the round puts "
                                              "back what it found; set the game's resolution by hand" % (found, self.HOME))

    def _size(self, k):
        return {n: k.read(n) for n in k.names() if n.startswith(self.NAMES)}

    def _write(self, k):
        for n, (t, d) in self.want.items():
            k.write(n, t, d)

    def back(self, closed):
        """The problems. An open game would save its own size over it as it closes, so then the file waits."""
        if not self.want:
            return self.unkept
        try:
            with self.key(self.PATH) as k:
                wrong = lambda: [n for n, v in self.want.items() if self._size(k).get(n) != v]
                if wrong() and not closed:
                    return ["the game's saved window size is not as found and the game is open: it goes back when the next round starts with it closed"]
                if wrong():
                    self._write(k)
                if wrong():
                    raise OSError("it did not take")
            if closed:      # an open one may still save another size as it closes
                self.file.unlink()
        except OSError as e:
            return ["the game's saved window size (%s) is not back (%s); it is in %s" % (self._words(self.want), e, self.file)]
        now = self._real() if self.first else {}
        if now and now != self.first:
            return ["the author's own saved window size is %s, it was %s before this round" % (self._found(now), self._found(self.first))]
        return [self._lost()] if self._lost() else []


# --- The author's own size around starts by hand and e2e.py (I-1285) ---
# A game started from Steam runs outside the Claude app and saves its size in the author's own registry, which a script in
# the app can't change by itself. Windows' WMI service can, for it runs outside. One file for all installs: they share the
# values. It stays until the size is back, so a `keep` after a cut-off session still knows the size from before it.
OWN = "forest-window-own.json"
OWN_NAME = re.compile(r"Screenmanager (Resolution (Width|Height)|Is Fullscreen mode)(_h\d+)?")   # the only values ever written


def write_outside(path, values):
    """Writes {name: number} as the rest of the PC has them, through WMI. True when Windows took each. Only the game's own
    window size: any other key or value is refused before a command is made."""
    if path != SavedWindow.PATH or not values or not all(OWN_NAME.fullmatch(n) for n in values):
        raise ValueError("only the game's saved window size may be written")
    sets = "; ".join("if ($r.SetDWORDValue($u, $k, '%s', [uint32]%d).ReturnValue -ne 0) { exit 1 }" % (n, v) for n, v in sorted(values.items()))
    ask = ("$ErrorActionPreference = 'Stop'; $u = [uint32]2147483651; $k = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value + '\\%s'; "
           "$r = [wmiclass]'root\\default:StdRegProv'; %s; exit 0") % (path, sets)
    try:
        return subprocess.run(["powershell", "-NoProfile", "-NonInteractive", "-Command", ask], capture_output=True, text=True, timeout=60).returncode == 0
    except (OSError, subprocess.SubprocessError):
        return False


def forest_runs():
    """Whether a game of any install is open; None when Windows does not say."""
    try:
        done = subprocess.run(["tasklist", "/fi", "IMAGENAME eq TheForest.exe", "/nh"], capture_output=True, text=True, timeout=60)
    except (OSError, subprocess.SubprocessError):
        return None
    return None if done.returncode else "theforest.exe" in done.stdout.lower()


class OwnWindow:
    """The author's own saved window size, kept before the first start of a game and put back after the last one closed."""

    def __init__(self, folder=None, read=outside, write=write_outside, runs=forest_runs):
        self.file, self.read, self.write, self.runs = Path(folder or Path.home()) / OWN, read, write, runs

    @staticmethod
    def words(values):
        def of(part):
            return next((v for n, v in values.items() if part in n), None)
        if of("Width") is None or of("Height") is None:
            return "nothing that can be read"
        return "%dx%d%s" % (of("Width"), of("Height"), " full screen" if of("Fullscreen") else "")

    def now(self):
        return {n: v for n, v in self.read(SavedWindow.PATH, SavedWindow.NAMES).items() if OWN_NAME.fullmatch(n)}

    def kept(self):
        """(the values in the file or {}, whether they are too old to be put back)."""
        try:
            old = time.time() - self.file.stat().st_mtime > OLD_HOURS * 3600
            values = json.loads(self.file.read_text(encoding="utf-8"))
            right = bool(values) and all(OWN_NAME.fullmatch(n) and type(v) is int and 0 <= v < 1 << 32 for n, v in values.items())
            return (values if right else {}), old
        except (OSError, ValueError, TypeError, AttributeError):
            return {}, False

    def keep(self):
        """(True when a size is kept, the line to say)."""
        values, old = self.kept()
        if values and not old:
            return True, "the author's window size was kept before (%s, not put back yet) and stays so; now it is %s" % (self.words(values), self.words(self.now()))
        now = self.now()
        if not now:
            return False, "the author's window size could not be read, so it is NOT kept: look at the game's resolution afterwards"
        if self.runs() is not False:
            return False, "a game is open and may save another size as it closes, so the author's window size is NOT kept (now %s): keep it with every game closed" % self.words(now)
        part = self.file.with_suffix(".part")
        try:
            part.write_text(json.dumps(now), encoding="utf-8")
            os.replace(str(part), str(self.file))
        except OSError as e:
            return False, "the author's window size (%s) is NOT kept: %s" % (self.words(now), e)
        line = "the author's window size is kept: %s" % self.words(now)
        if values:
            line += " (a file over %d hours old said %s: not used)" % (OLD_HOURS, self.words(values))
        if self.words(now) != SavedWindow.HOME:
            line += ". LOOK: it is not their %s; it was lost before this" % SavedWindow.HOME
        return True, line

    def back(self):
        """(True when the size is as kept, the line to say)."""
        values, old = self.kept()
        if not values:
            return False, "no window size is kept (%s): nothing changed; now it is %s" % (self.file, self.words(self.now()))
        if old:
            return False, "the size kept (%s) is over %d hours old and may have been changed since: nothing changed; now it is %s. Delete %s if that is right" % (
                self.words(values), OLD_HOURS, self.words(self.now()), self.file)
        if self.runs() is not False:
            return False, "a game is open (or Windows does not say) and would save its own size as it closes: close it, then again"
        now = self.now()
        changed = {n: v for n, v in values.items() if now.get(n) != v}
        if changed and not (self.write(SavedWindow.PATH, changed) and all(self.now().get(n) == v for n, v in values.items())):
            return False, "the author's window size is NOT back: it is %s, kept is %s (%s). Set it in the game's own Options, in a game started from Steam" % (
                self.words(self.now()), self.words(values), self.file)
        line = "the author's window size is %s, %s" % (self.words(values), "put back; it was %s" % self.words(now) if changed else "as it was")
        try:
            self.file.unlink()
        except OSError as e:
            return False, "%s; but %s could not be deleted (%s): delete it, or the next `keep` takes it up" % (line, self.file, e)
        return True, line
