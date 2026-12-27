"""T-0612 outer driver for GcHammer (tools/GcHammer): relaunches the game until
N Continue loads have run, records crashes (Unity crash folders) with the last
GcHammer event, one JSON line a launch in rig-<label>.jsonl in the current folder.
GcHammer.dll must be in BepInEx/plugins and config/GcHammer/plan.txt set (see
GcHammer.cs). Close the game first; uploads off; back up the slot.

    python tools/GcHammer/rig.py <label> <loads> [max_minutes]
"""
import importlib.util
import json
import os
import subprocess
import sys
import time

ROOT = os.environ.get("FOREST_ROOT", r"C:\Program Files (x86)\Steam\steamapps\common\The Forest")
WT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
sys.path.insert(0, os.path.join(WT, "scripts"))
spec = importlib.util.spec_from_file_location("lw", WT + r"\scripts\launch-with-args.py")
lw = importlib.util.module_from_spec(spec)
spec.loader.exec_module(lw)

label = sys.argv[1]
target = int(sys.argv[2])
max_min = float(sys.argv[3]) if len(sys.argv) > 3 else 600
EV = os.path.join(ROOT, "BepInEx", "config", "GcHammer", "events.txt")
OUT = os.path.join(os.getcwd(), "rig-%s.jsonl" % label)

from game_root import unfit_settings  # noqa: E402
why = unfit_settings(ROOT, bridge=False)
if why:
    sys.exit("not started: " + why)


def crash_dirs():
    return set(d for d in os.listdir(ROOT) if len(d) == 17 and d[4] == "-" and d[10] == "_"
               and os.path.isfile(os.path.join(ROOT, d, "crash.dmp")))


def running():
    r = subprocess.run(["tasklist", "/FI", "IMAGENAME eq TheForest.exe", "/NH"], capture_output=True, text=True)
    return "TheForest.exe" in r.stdout


def kill():
    subprocess.run(["taskkill", "/F", "/IM", "TheForest.exe"], capture_output=True)
    time.sleep(3)


def events():
    try:
        with open(EV, encoding="utf-8") as f:
            return f.read().splitlines()
    except OSError:
        return []


def rec(**kw):
    kw["label"] = label
    kw["t"] = time.strftime("%H:%M:%S")
    with open(OUT, "a") as f:
        f.write(json.dumps(kw) + "\n")
    print(json.dumps(kw), flush=True)


def launch():
    p = subprocess.Popen([os.path.join(ROOT, "TheForest.exe")], cwd=ROOT)
    end = time.time() + 120
    while time.time() < end:
        time.sleep(0.4)
        if p.poll() is not None:
            return None
        if lw.click_play(p.pid):
            return p
    return p


seen = crash_dirs()
start = time.time()
base = len(events())
loads = 0
crashes = 0
launches = 0
while loads < target and time.time() - start < max_min * 60:
    if running():
        kill()
    p = launch()
    launches += 1
    mark = len(events())
    last_change = time.time()
    last_n = mark
    while True:
        time.sleep(2)
        ev = events()
        if len(ev) != last_n:
            last_n = len(ev)
            last_change = time.time()
        alive = p is not None and p.poll() is None
        new = sorted(crash_dirs() - seen)
        if new or not alive:
            if alive:
                time.sleep(5)
                kill()
            time.sleep(3)
            new = sorted(crash_dirs() - seen)
            seen |= set(new)
            mine = ev[mark:]
            n_cont = sum(1 for e in mine if " continue " in e)
            loads += n_cont
            if new:
                crashes += 1
            rec(launch=launches, continues=n_cont, crash=new, last=mine[-3:] if mine else [], loads=loads, crashes=crashes)
            break
        if time.time() - last_change > 240:
            kill()
            rec(launch=launches, hang=True, last=ev[-3:])
            break
rec(done=True, loads=loads, crashes=crashes, launches=launches, minutes=round((time.time() - start) / 60, 1))
