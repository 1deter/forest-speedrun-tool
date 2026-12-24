"""T-2110: the same Full load again and again in one game start; seconds, stall and memory of each (candidate against v0.24.510)."""
import ctypes, json, os, re, subprocess, time
from ctypes import wintypes as w
import e2e

NAME, FILES = "Full load series", "both"
N, SID = int(os.environ.get("SERIES_N", "18")), "e2e-b-ser"
NOW, PACE = "get static:UnityEngine.Time realtimeSinceStartup", "get static:UnityEngine.Time timeScale"
SAVE = e2e.PLUGIN + " OverlayPlugin._host._modules[savestates]."
SAVE = SAVE if "OverlayPlugin" not in e2e.PLUGIN else e2e.PLUGIN + " "


class PMC(ctypes.Structure):
    _fields_ = [("cb", w.DWORD), ("faults", w.DWORD)] + [(n, ctypes.c_size_t) for n in ("peak", "ws", "a", "b", "c", "d", "page", "ppage", "private")]


def memory():
    """(private, working set) of the game in MB"""
    out = subprocess.run(["tasklist", "/FI", "IMAGENAME eq TheForest.exe", "/FO", "CSV", "/NH"], capture_output=True, text=True).stdout
    h = ctypes.windll.kernel32.OpenProcess(0x1010, False, int(out.split('"')[3]))
    c = PMC(); c.cb = ctypes.sizeof(c)
    ctypes.windll.psapi.GetProcessMemoryInfo(w.HANDLE(h), ctypes.byref(c), c.cb)
    ctypes.windll.kernel32.CloseHandle(h)
    return round(c.private / 2**20), round(c.ws / 2**20)


def heap(r, full):
    b = r.g.run("call static:System.GC GetTotalMemory %s" % full)[0]
    return round(int(re.search(r"returned (\d+)", "\n".join(b.lines)).group(1)) / 2**20)


def one(r, i, out):
    f = r.shared("05_clock_start").first(r)
    mark = r.mark()
    b = r.g.run(NOW, "restart " + SID, *[NOW, PACE, "wait 0.03"] * 130, timeout=300)
    t0, b = f.number(b[0]), b[2:]
    at = [f.number(x) for x in b[::3]]
    still = [t for t, x in zip(at, b[1::3]) if f.number(x) == 0]
    steps = [round(y - x, 2) for x, y in zip(at, at[1:])]
    m = re.search(r"held at capture, equipped again for the animator: ([^|\r\n]*)", r.said(mark))
    p, ws = memory()
    row = dict(load=i, seconds=round(at[0] - t0, 2), stall=round(still[0] - at[0], 2) if still else None, longest=max(steps),
               heap=heap(r, "false"), private=p, ws=ws, hands=m.group(1).strip() if m else None)
    out.append(row)
    r.say(json.dumps(row))


def census(r, label):
    m = r.g.mod("savestates")
    r.g.run('set %s %s._censusLabel "%s"' % (e2e.PLUGIN, m, label), "set %s %s._censusDue 0.01" % (e2e.PLUGIN, m), "wait 8", errors_ok=True)


def series(r):
    b7, f5 = r.shared("07_start_b"), r.shared("05_clock_start")
    f, out = f5.first(r), []
    r.cheats(GodMode=True, NoEnemies=False)
    y = f5.on_place(r)
    b7.dress(r, True)
    f5.make_state(r, SID, (f.X, y, f.Z), hands=True, load=True)
    p = memory()
    r.say("before: private %d ws %d heap %d" % (p[0], p[1], heap(r, "false")))
    for i in range(1, N + 1):
        one(r, i, out)
        if i == 1 or i == N:
            census(r, "after load %d" % i)
    r.say("LoadStep Running.Count " + str(r.g.get("static:ForestOverlay.Game.LoadStep", "Running.Count")))
    a = [heap(r, "true") for _ in range(2)]
    r.g.run("call static:ForestOverlay.Game.LoadStep Running.Clear")
    c = [heap(r, "true") for _ in range(2)]
    r.say("heap after a full collection: before the clear %s, after it %s; private %s" % (a, c, memory()))
    one(r, N + 1, out)
    if f.holding(r.g):
        f.move(r.g)
    r.g.run("tab close", "press Lighter 5", "wait 3")
    r.look("the lighter taken out after the last Full load", r.shot("lighter"))
    r.say("left hand " + str(r.g.get("static:TheForest.Utils.LocalPlayer", "Inventory.LeftHand._itemId")))
    (r.folder / "series.json").write_text(json.dumps(out, indent=1))


STEPS = [("s", "the series", ["T-2520"], series, False)]
