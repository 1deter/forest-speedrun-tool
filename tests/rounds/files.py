"""What the rounds with files share (r.shared("files")): a file held open by another program, spots and runs on disk, the
notices on screen. Only rounds with a SITE use it: their overlay folder comes back whole."""
import contextlib
import os
import re
import stat
import time

import e2e

SEGMENTS = e2e.CONFIG / "segments"
OWN = SEGMENTS / "my-segments.txt"
STATES = e2e.CONFIG / "savestates" / "segments"


class Held:
    """The file open with no sharing, as a backup or an editor may hold it."""

    def __init__(self, path):
        self.path, self.handle = path, None

    def open(self):
        if os.name != "nt":   # the script's own tests
            self.handle = open(self.path, "rb")
            return self
        import ctypes
        k = ctypes.WinDLL("kernel32", use_last_error=True)
        k.CreateFileW.restype = ctypes.c_void_p
        k.CreateFileW.argtypes = [ctypes.c_wchar_p, ctypes.c_uint32, ctypes.c_uint32, ctypes.c_void_p, ctypes.c_uint32, ctypes.c_uint32, ctypes.c_void_p]
        h = k.CreateFileW(str(self.path), 0xC0000000, 0, None, 3, 0x80, None)   # read and write, share none, it must exist
        if h in (None, ctypes.c_void_p(-1).value):
            raise e2e.Fail("%s could not be held open (error %d)" % (self.path.name, ctypes.get_last_error()))
        self.handle = h
        return self

    def close(self):
        if self.handle is None:
            return
        if os.name != "nt":
            self.handle.close()
        else:
            import ctypes
            k = ctypes.WinDLL("kernel32")
            k.CloseHandle.argtypes = [ctypes.c_void_p]
            k.CloseHandle(self.handle)
        self.handle = None

    def __enter__(self):
        return self.open()

    def __exit__(self, *a):
        self.close()


@contextlib.contextmanager
def read_only(path):
    os.chmod(str(path), stat.S_IREAD)
    try:
        yield
    finally:
        for p in (path, path.with_name(path.name + ".bak")):
            if p.exists():
                os.chmod(str(p), stat.S_IREAD | stat.S_IWRITE)


def practice(r, field):
    return "%s %s.%s" % (e2e.PLUGIN, r.g.mod("practice"), field)


def get(r, module, field):
    return r.g.get(e2e.PLUGIN, r.g.mod(module) + "." + field)


def entry(sid, name=None):
    """A spot anywhere on the flat ground, enough for a list."""
    return "[segment]\nid       = %s\nname     = %s\ncategory = e2e\nspawn    = 650.00 95.15 -693.00 270 0\nstart    = event first-input\nend      = box 638 95.05 -693.00 3 60 60\n\n" % (sid, name or sid)


def in_list(r, *ids):
    """Which of the ids the plugin's list of spots holds."""
    lines = r.g.run("spots")[0].lines
    if not lines:
        r.stop("the list of spots did not answer")
        return None
    text = "\n".join(lines)
    return [i for i in ids if re.search(r"(?m)^\s*" + re.escape(i) + r"  '", text)]


def in_file(path, *ids):
    text = path.read_text(encoding="utf-8-sig") if path.exists() else ""
    return [i for i in ids if re.search(r"(?m)^id\s*= %s\s*$" % re.escape(i), text)]


def leftovers(folder):
    """The .tmp and .bak files in it."""
    return sorted(p.name for p in folder.rglob("*") if p.suffix in (".tmp", ".bak")) if folder.exists() else []


def notices(r):
    """What the notices on screen say, first lines."""
    path = r.g.mod("practice") + ".Ctx.Notice._stack."
    n = int(r.g.get(e2e.PLUGIN, path + "Count") or 0)
    out = []
    for i in range(n):
        try:
            out.append(r.g.get(e2e.PLUGIN, "%s_shown[%d].What" % (path, i)).strip('"'))
        except e2e.Fail as e:
            if "is null" not in str(e):
                raise   # null: it went away since it was counted
    return out


def notice(r, what, seconds=4):
    """True once a notice says it, False after the time."""
    end = time.time() + seconds
    while True:
        if what in notices(r):
            return True
        if time.time() > end:
            return False
        time.sleep(0.15)


def runs_folder(sid):
    return e2e.CONFIG / "runs" / sid


def runs(sid):
    return sorted(p for p in runs_folder(sid).glob("*.run*") if p.suffix in (".run", ".fpk"))


def finished(r, sid, times=1):
    """Runs of the spot, each on disk before the next."""
    f = r.load("08_first_move")
    for _ in range(times):
        n = len(runs(sid))
        f.finish(r.context(), sid)
        r.until("the run of %s on disk" % sid, lambda: len(runs(sid)) > n, 15)


def save_spot(r):
    """F6's own method; the new spot's id."""
    r.g.run("call " + practice(r, "QuickSaveSpot"), "wait 3")
    return get(r, "practice", "_selected.Id").strip('"')
