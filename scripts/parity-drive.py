"""Drive T-0533's parity samples unattended: fresh launch -> the path -> close, n times.

    python scripts/parity-drive.py P1 --side vanilla -n 3 --out <dir>
    python scripts/parity-drive.py P2 --side vanilla -n 2 --out <dir>
    python scripts/parity-drive.py P1 --side tool -n 3 --preset tests/e2e/states/normal.fosave --out <dir>
    python scripts/parity-drive.py P4 --side vanilla -n 2 --out <dir>
    python scripts/parity-drive.py P5 --side tool --out <dir>      # cfg: OnDeath ReloadSave, QuickLoadSkipMenu false
    python scripts/parity-drive.py P8 --side vanilla -n 2 --slot 4 --fixture tools/ParitySampler/fixtures/cave-mouth.fosave --out <dir>

Real OS input only (scripts/sendinput.py: a hover before every click - the
title menu ignores a bare click); no bridge on the vanilla side. Each
sample is one fresh launch of TheForest.exe (the Unity launcher's Play
pressed as scripts/launch-with-args.py does), so no process history leaks
in; the game is closed after it (WM_CLOSE, then killed after 30 s).

The ParitySampler (tools/ParitySampler, installed with `parity-side.py
sampler install`) does the reading: the driver writes its path.txt (path
id + sample n) before each load and follows its state.txt (scene, loaded,
since_load, heavies, file) - it never asks the game anything else.

Paths (tasks/notes/T-0533.md, Test plan; round 2: P1 P2, round 3: P3 P4 P5 P6 P8):
  P1  run start from the title. Vanilla: Single Player -> Continue -> the
      slot. Tool: the restart key (F7) at the title on the selected run
      spot (selected through the test bridge at each title - the one
      non-input step; a run spot's selection is not kept across launches).
  P2  reset mid-run. A first load as P1 (sample "P2a", held --pre-hold s),
      then vanilla: Esc -> Exit to main menu -> Continue -> the slot;
      tool: the restart key in game. The second load is the P2 sample.
  P3  reset through the title: as P2, but the tool side also exits to the
      title (Esc -> Exit to main menu) and starts the run there (F7).
  P4  death reload, in game: a first load, then the sampler's one named
      action "die" (PlayerStats.Fell, the same on both sides; action.txt).
      Vanilla: the capture, --death-settle s, Esc -> Exit to main menu ->
      Continue. Tool: ForestOverlay's Reload save on death from in game
      ([Deaths] OnDeath = ReloadSave, QuickLoadSkipMenu = true, checked).
  P5  death reload, menu path. Vanilla: "die", --death-settle s, "die"
      again (the second death is the game over) -> the title -> Continue.
      Tool: Reload save on death through the title (QuickLoadSkipMenu =
      false). On the tool side P4 / P5 start from the slot by the menu
      (Continue, not a run): a run from a run spot holds no slot, and its
      Reload save on death loads none (T-0552).
  P6  idle: as P1, held --idle s (default 600) standing at the start.
  P8  cave entry and exit, from the cave-mouth fixture (--fixture): the
      load, --cave-settle s, walk in (W held 2.5 s, E at the door), held
      --inside s, walk out (S held 1.5 s, E), then held to --hold s.
P7, P9-P11 are later rounds.

--tool-start menu (round 4): the tool side is the run file alone (a
runner's install: no practice file, so no run spot and no test bridge -
T-0474: a run spot's Restart is the practice file's, and with the practice
file loaded no official run starts). The tool side then starts like
vanilla, by the menu (Continue): P1 / P6 / P8 load the slot, P2 is the
reset through the title (the run file's only reset of a game loaded by
Continue: F7 resets only a new-game run), P4 / P5 the run file's Reload
save on death. --fixture then goes into --slot on both sides. P3 is P2.

--fixture <.fosave> (a fixture under tools/ParitySampler/fixtures): the
tool side installs it as the run spot (as --preset); the vanilla side writes
its `resume` text (the slot's own __RESUME__ bytes) into --slot's __RESUME__
- refused unless that slot has its SlotN.deter-backup beside it (rule 15) -
so both sides load the same bytes.

The tool side's run spot: `--preset <.fosave>` installs a spot holding that
file (a run preset: the game's own save in its `resume` line, e.g.
tests/e2e/states/normal.fosave = Slot 3's __RESUME__) as segments/
t0533-parity.txt + savestates/segments/t0533-parity.fosave before the first
launch, selects it, and removes both after the last sample.

Menu positions are pixels of a 1920x1200 frame (measured 2026-12-02,
build 20229486), scaled to the window's client size. --out moves each
finished sample's file out of the install into <out>/<side>/. The game
must be closed at the start; the side (parity-side.py) must match --side.
"""
import argparse
import importlib.util
import json
import os
import re
import subprocess
import sys
import time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
HERE = os.path.dirname(os.path.abspath(__file__))
DEFAULT_GAME = r"C:\Program Files (x86)\Steam\steamapps\common\The Forest"
PATHS = ("P1", "P2", "P3", "P4", "P5", "P6", "P8")
# The tool side's [Deaths] settings each death path needs (OnDeath, QuickLoadSkipMenu).
DEATH_CFG = {"P4": ("ReloadSave", "true"), "P5": ("ReloadSave", "false")}
SPOT_ID = "t0533-parity"
SPOT_FILE = "t0533-parity.txt"

# 1920x1200 frame pixels (screenshots 2026-12-02): title -> Single Player
# -> Continue -> slot k (row of five at y 740); the pause menu's Exit to main menu.
BASE = (1920, 1200)
MENU = {
    "single_player": (300, 540),
    "continue": (256, 608),
    "exit_to_menu": (300, 704),
    # ForestOverlay's FOREST OVERLAY entry under OPTIONS moves the rows below it down one
    # (T-0482, v0.24.449; screenshot 2026-12-10, 1920x1080): Exit to main menu a row lower.
    "exit_to_menu_tool": (300, 771),
}
SLOT_X = {1: 256, 2: 590, 3: 930, 4: 1274, 5: 1620}
SLOT_Y = 740
SCAN = {"esc": 0x01, "f7": 0x41, "w": 0x11, "s": 0x1F, "e": 0x12}
# P8's walk from the cave-mouth fixture (bridge 2026-12-03: Cave5Door, the
# player at 598.9 69.1 940.9 facing 104): (key, seconds held), then E.
WALK = {"in": ("w", 2.5), "out": ("s", 1.5)}


def _load(name, file):
    spec = importlib.util.spec_from_file_location(name, os.path.join(HERE, file))
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod


class DriveError(Exception):
    pass


# ---------------------------------------------------------------- pure parts (tested)

def scale(xy, client):
    """A 1920x1200 frame point mapped onto a client area of another size."""
    w, h = client
    return int(round(xy[0] * w / BASE[0])), int(round(xy[1] * h / BASE[1]))


def slot_point(slot):
    if slot not in SLOT_X:
        raise DriveError("slot must be 1-5, not %r" % slot)
    return SLOT_X[slot], SLOT_Y


def parse_state(text):
    """The sampler's state.txt (key=value lines) as a dict; numbers as numbers."""
    out = {}
    for line in (text or "").splitlines():
        if "=" not in line:
            continue
        k, v = line.split("=", 1)
        k, v = k.strip(), v.strip()
        if v in ("true", "false"):
            out[k] = v == "true"
        else:
            try:
                out[k] = float(v) if "." in v or v.startswith("-") else int(v)
            except ValueError:
                out[k] = v
    return out


# P12 (T-0771): the plane's crash site from the second it began
# (tasks/notes/T-0533.md, P12; docs/game-notes.md *A new game*).
# setPlanePosition seeds UnityEngine.Random with the Unix second
# (DateEx.ToUnixTimestamp: rounded to nearest, less the machine's
# January-1970 UTC offset - 0 on a UTC-offset-free reading) and draws once:
# site = Random.Range(0, 12) = the xorshift128 stream's first value % 12.
U32 = 0xFFFFFFFF
SITES = 12


def unity_first_draw(seed):
    """UnityEngine.Random's first raw 32-bit value after `Random.seed = seed` (Unity 5.6):
    the state is seeded MT-style (x[i] = 1812433253 * x[i-1] + 1), then one xorshift128 step."""
    s0 = seed & U32
    s1 = (s0 * 1812433253 + 1) & U32
    s2 = (s1 * 1812433253 + 1) & U32
    s3 = (s2 * 1812433253 + 1) & U32
    t = (s0 ^ (s0 << 11)) & U32
    return (s3 ^ (s3 >> 19) ^ t ^ (t >> 8)) & U32


def site_for_second(second, sites=SITES):
    """The crash site (0-11, PlaneCrashLocations index) a plane begun at `second` draws."""
    return unity_first_draw(int(second)) % sites


def next_second_for_site(site, after, sites=SITES, limit=600):
    """The first second >= `after` whose plane draws `site` (for --site aim), or None within `limit` s.
    Neighbouring seconds give unrelated sites, so one comes up every ~12 s on average."""
    if not 0 <= site < sites:
        raise DriveError("site must be 0-%d, not %r" % (sites - 1, site))
    for s in range(int(after), int(after) + limit):
        if site_for_second(s, sites) == site:
            return s
    return None


def plan(path, side, tool_start="spot"):
    """The steps of one sample: ("label", id) / ("menu_load",) / ("key", name) / ("hold", what) /
    ("pause_exit",) / ("wait_title",) / ("wait_load", label) / ("action", name) / ("settle", what) /
    ("walk", "in" | "out")."""
    if path not in PATHS:
        raise DriveError("path must be one of %s, not %r" % (", ".join(PATHS), path))
    if side not in ("vanilla", "tool"):
        raise DriveError("side must be vanilla or tool")
    if tool_start not in ("spot", "menu"):
        raise DriveError("tool_start must be spot or menu")
    by_menu = side == "vanilla" or tool_start == "menu"
    # The tool's death paths start from the slot (a run spot's run holds none - T-0552).
    start = [("key", "f7")] if not by_menu and path not in DEATH_CFG else [("menu_load",)]
    through_title = [("pause_exit",), ("wait_title",)] + start
    if path in ("P1", "P6"):
        return [("label", path), ("wait_title",)] + start + [("wait_load", path),
                                                             ("hold", "idle" if path == "P6" else "main")]
    if path == "P8":
        return [("label", path), ("wait_title",)] + start + [
            ("wait_load", path), ("settle", "cave"), ("walk", "in"), ("settle", "inside"), ("walk", "out"),
            ("hold", "main")]
    first = path + "a"
    steps = [("label", first), ("wait_title",)] + start + [("wait_load", first), ("hold", "pre"), ("label", path)]
    if path == "P2":
        steps += through_title if by_menu else [("key", "f7")]
    elif path == "P3":
        steps += through_title
    elif path == "P4":
        steps += [("action", "die")]
        # vanilla: the capture, then back by the menu; the tool reloads by itself (in game)
        steps += [("settle", "death")] + through_title if side == "vanilla" else []
    elif path == "P5":
        steps += [("action", "die")]
        # vanilla: the second death is the game over -> the title; the tool goes through the title by itself
        steps += [("settle", "death"), ("action", "die"), ("wait_title",), ("menu_load",)] if side == "vanilla" else []
    return steps + [("wait_load", path), ("hold", "main")]


def fixture_resume(fosave_text):
    """A fixture's `resume` text: the game's own __RESUME__ file, byte for byte (ASCII)."""
    for line in fosave_text.splitlines():
        if line.startswith("resume ="):
            r = line.split("=", 1)[1].strip()
            if r:
                return r
    raise DriveError("the fixture has no `resume` line (the game's own save)")


def spot_block(spot_id, fosave_text):
    """The [segment] block of the tool side's run spot over a preset .fosave (its header's position)."""
    pos = None
    has_resume = False
    for line in fosave_text.splitlines():
        if line.startswith("position ="):
            pos = line.split("=", 1)[1].split()
        if line.startswith("resume ="):
            has_resume = True
    if not has_resume:
        raise DriveError("the preset has no `resume` line (the game's own save): a capture is never a run spot (T-0469)")
    if not pos or len(pos) != 3:
        raise DriveError("the preset has no `position = x y z` header line")
    return ("# T-0533 parity run spot - scripts/parity-drive.py deletes this file\n\n[segment]\nid       = %s\n"
            "name     = T-0533 parity (preset)\ncategory = t0533\nspawn    = %s 0.00 0.00\nrun      = Any%%\n"
            % (spot_id, " ".join(pos)))


def cfg_value(cfg_text, section, key):
    """A BepInEx cfg value (None when absent)."""
    cur = None
    for line in cfg_text.splitlines():
        t = line.strip()
        if t.startswith("[") and t.endswith("]"):
            cur = t[1:-1]
        elif cur == section and "=" in t and not t.startswith("#"):
            k, v = t.split("=", 1)
            if k.strip() == key:
                return v.strip()
    return None


def sample_file_for(state, label, n):
    """True when the sampler's open file is this label's sample n."""
    f = state.get("file") or ""
    return bool(state.get("loaded")) and ("-%s-s%d-" % (label, n)) in f


def run_mode_started(log_text, since_line):
    """ForestOverlay's 'Run mode: attempt n started' after line since_line of LogOutput.log."""
    lines = log_text.splitlines()[since_line:]
    return any(re.search(r"Run mode: attempt \d+ started", l) for l in lines)


# ---------------------------------------------------------------- the game

class Game:
    def __init__(self, root, log=print):
        self.root = root
        self.log = log
        self.cfg = os.path.join(root, "BepInEx", "config")
        self.sdir = os.path.join(self.cfg, "ParitySampler")
        self.si = _load("sendinput", "sendinput.py")
        self.launcher = _load("launch_with_args", "launch-with-args.py")
        self.proc = None

    # -- files
    def state(self):
        try:
            with open(os.path.join(self.sdir, "state.txt"), encoding="utf-8") as f:
                return parse_state(f.read())
        except OSError:
            return {}

    def write_path(self, label, n):
        os.makedirs(self.sdir, exist_ok=True)
        with open(os.path.join(self.sdir, "path.txt"), "w", encoding="utf-8") as f:
            f.write("%s\n%d\n" % (label, n))

    def write_action(self, name):
        os.makedirs(self.sdir, exist_ok=True)
        with open(os.path.join(self.sdir, "action.txt"), "w", encoding="utf-8") as f:
            f.write(name + "\n")

    def spot_paths(self):
        fo = os.path.join(self.cfg, "ForestOverlay")
        return (os.path.join(fo, "segments", SPOT_FILE),
                os.path.join(fo, "savestates", "segments", SPOT_ID + ".fosave"))

    def install_spot(self, preset):
        txt, fosave = self.spot_paths()
        for f in (txt, fosave):
            if os.path.exists(f):
                raise DriveError("%s exists already - a run spot left from an earlier drive? remove it first" % f)
        with open(preset, encoding="utf-8") as f:
            block = spot_block(SPOT_ID, f.read())
        os.makedirs(os.path.dirname(fosave), exist_ok=True)
        with open(preset, "rb") as src, open(fosave, "wb") as dst:
            dst.write(src.read())
        with open(txt, "w", encoding="utf-8") as f:
            f.write(block)
        self.log("  run spot %s installed over %s" % (SPOT_ID, os.path.basename(preset)))

    def remove_spot(self):
        for f in self.spot_paths():
            try:
                os.remove(f)
            except OSError:
                pass

    def cfg_text(self):
        try:
            with open(os.path.join(self.cfg, "com.deter.forestoverlay.cfg"), encoding="utf-8-sig") as f:
                return f.read()
        except OSError:
            return ""

    def log_text(self):
        try:
            with open(os.path.join(self.root, "BepInEx", "LogOutput.log"), encoding="utf-8", errors="replace") as f:
                return f.read()
        except OSError:
            return ""

    # -- process
    def running(self):
        r = subprocess.run(["tasklist", "/FI", "IMAGENAME eq TheForest.exe", "/NH"], capture_output=True, text=True)
        return "TheForest.exe" in r.stdout

    def launch(self):
        try:
            os.remove(os.path.join(self.sdir, "state.txt"))
        except OSError:
            pass
        exe = os.path.join(self.root, "TheForest.exe")
        self.proc = subprocess.Popen([exe], cwd=self.root)
        end = time.time() + 120
        while time.time() < end:
            time.sleep(0.4)
            if self.proc.poll() is not None:
                raise DriveError("TheForest.exe exited at start (code %s)" % self.proc.returncode)
            if self.launcher.click_play(self.proc.pid):
                self.log("  launched (pid %d), Play pressed" % self.proc.pid)
                return
        raise DriveError("no launcher Play button within 120 s")

    def close(self):
        if not self.running():
            return "not running"
        subprocess.run(["taskkill", "/IM", "TheForest.exe"], capture_output=True)
        end = time.time() + 30
        while time.time() < end:
            if not self.running():
                return "closed"
            time.sleep(1)
        subprocess.run(["taskkill", "/F", "/IM", "TheForest.exe"], capture_output=True)
        time.sleep(3)
        return "killed"

    # -- waiting on the sampler
    def wait_for(self, what, test, timeout):
        end = time.time() + timeout
        while time.time() < end:
            s = self.state()
            if test(s):
                return s
            if self.proc is not None and self.proc.poll() is not None:
                raise DriveError("the game exited while waiting for %s" % what)
            time.sleep(1)
        raise DriveError("timed out after %d s waiting for %s (state %s)" % (timeout, what, self.state()))

    # -- input
    def client(self):
        import ctypes
        from ctypes import wintypes
        hwnd = self.si._game_window()
        rc = wintypes.RECT()
        ctypes.windll.user32.GetClientRect(hwnd, ctypes.byref(rc))
        return rc.right, rc.bottom

    def click(self, xy):
        x, y = scale(xy, self.client())
        if self.si.main(["hover", "0.2", str(x), str(y)]) != 0 or self.si.main(["click", "0.3", str(x), str(y)]) != 0:
            raise DriveError("the click at (%d, %d) was not sent (focus?)" % (x, y))

    def key(self, name, hold=0.1):
        if self.si.main(["key", "0.3", "%02X" % SCAN[name], str(hold)]) != 0:
            raise DriveError("the %s key was not sent (focus?)" % name)

    def walk(self, way):
        k, held = WALK[way]
        self.key(k, held)
        time.sleep(0.5)
        self.key("e")
        self.log("  walked %s (%s %.1f s, E)" % (way, k.upper(), held))

    # -- the vanilla side's fixture slot
    @staticmethod
    def slot_dir(slot):
        base = os.path.join(os.path.expanduser("~"), "AppData", "LocalLow", "SKS", "TheForest")
        users = [d for d in os.listdir(base) if d.isdigit()] if os.path.isdir(base) else []
        if len(users) != 1:
            raise DriveError("expected one Steam user folder under %s, found %d" % (base, len(users)))
        return os.path.join(base, users[0], "SinglePlayer", "Slot%d" % slot)

    def put_fixture(self, fixture, slot):
        """Writes the fixture's resume text into the slot's __RESUME__ (its .deter-backup must exist)."""
        d = self.slot_dir(slot)
        if not os.path.isdir(d + ".deter-backup"):
            raise DriveError("Slot%d has no Slot%d.deter-backup beside it - back the slot up first (rule 15)" % (slot, slot))
        with open(fixture, encoding="utf-8") as f:
            data = fixture_resume(f.read()).encode("ascii")
        with open(os.path.join(d, "__RESUME__"), "wb") as f:
            f.write(data)
        import hashlib
        self.log("  Slot%d __RESUME__ <- %s (%s)" % (slot, os.path.basename(fixture), hashlib.sha256(data).hexdigest()[:16]))

    def bridge(self, command, timeout=30):
        """One test-bridge command (tool side only): in.txt in one rename, done when the game took it."""
        d = os.path.join(self.cfg, "ForestOverlay", "bridge")
        tmp, dst = os.path.join(d, "in.tmp"), os.path.join(d, "in.txt")
        with open(tmp, "w", encoding="utf-8") as f:
            f.write(command + "\n")
        os.replace(tmp, dst)
        end = time.time() + timeout
        while time.time() < end:
            if not os.path.exists(dst):
                time.sleep(1)
                return
            time.sleep(0.5)
        raise DriveError("the test bridge did not take %r (is it on?)" % command)


# ---------------------------------------------------------------- one sample

def drive_sample(g, path, side, n, args):
    labels = {}
    g.launch()
    for step in plan(path, side, args.tool_start):
        kind = step[0]
        if kind == "label":
            g.write_path(step[1], n)
            labels["current"] = step[1]
        elif kind == "wait_title":
            g.wait_for("the title screen", lambda s: s.get("scene") == "TitleScene" and not s.get("loaded"), 240)
            time.sleep(args.title_settle)
            if side == "tool" and args.select and args.tool_start == "spot":
                g.bridge("select " + args.select)   # at every title: kept within a launch? not relied on
                labels["selected"] = args.select
        elif kind == "menu_load":
            g.click(MENU["single_player"])
            time.sleep(1.5)
            g.click(MENU["continue"])
            time.sleep(1.5)
            g.click(slot_point(args.slot))
        elif kind == "key":
            g.key(step[1])
        elif kind == "wait_load":
            s = g.wait_for("the %s load" % step[1], lambda st, lab=step[1]: sample_file_for(st, lab, n), 240)
            labels[step[1]] = s.get("file")
            g.log("  %s loaded: %s" % (step[1], s.get("file")))
        elif kind == "action":
            g.write_action(step[1])
            g.log("  action %s asked" % step[1])
        elif kind == "settle":
            time.sleep({"death": args.death_settle, "cave": args.cave_settle, "inside": args.inside}[step[1]])
        elif kind == "walk":
            g.walk(step[1])
        elif kind == "hold":
            hold = {"main": args.hold, "pre": args.pre_hold, "idle": args.idle}[step[1]]
            g.wait_for("since_load >= %d s and 2 heavies" % hold,
                       lambda st: st.get("loaded") and st.get("since_load", 0) >= hold and st.get("heavies", 0) >= 2,
                       hold + 120)
        elif kind == "pause_exit":
            g.key("esc")
            time.sleep(1.5)
            g.click(MENU["exit_to_menu_tool" if side == "tool" else "exit_to_menu"])
    # A fresh launch starts a new LogOutput.log: the whole file is this sample's.
    run_mode = run_mode_started(g.log_text(), 0) if side == "tool" else None
    how = g.close()
    return {"path": path, "side": side, "n": n, "files": {k: v for k, v in labels.items() if k not in ("current", "selected")},
            "run_mode": run_mode, "closed": how}


def move_out(g, side, files, out):
    """Moves this sample's JSONL files from the install to <out>/<side>/."""
    if not out:
        return []
    src = os.path.join(g.sdir, side)
    dst = os.path.join(out, side)
    os.makedirs(dst, exist_ok=True)
    moved = []
    for name in files:
        if name and os.path.isfile(os.path.join(src, name)):
            os.replace(os.path.join(src, name), os.path.join(dst, name))
            moved.append(os.path.join(dst, name))
    return moved


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("path", choices=PATHS)
    ap.add_argument("--side", required=True, choices=("vanilla", "tool"))
    ap.add_argument("-n", type=int, default=1, help="samples (one fresh launch each)")
    ap.add_argument("--start", type=int, default=1, help="number of the first sample")
    ap.add_argument("--slot", type=int, default=3, help="the preset's slot (vanilla Continue)")
    ap.add_argument("--select", help="tool side: the run spot to select through the test bridge at the title")
    ap.add_argument("--preset", help="tool side: install a run spot over this preset .fosave for the drive (and select it)")
    ap.add_argument("--idle", type=int, default=600, help="P6: seconds held standing at the start")
    ap.add_argument("--fixture", help="P8: a fixture .fosave - the tool side's run spot, the vanilla side's --slot __RESUME__")
    ap.add_argument("--death-settle", type=float, default=12.0,
                    help="P4 / P5 vanilla: seconds after the death before Esc / the second death")
    ap.add_argument("--cave-settle", type=float, default=20.0, help="P8: seconds after the load before walking in")
    ap.add_argument("--inside", type=float, default=60.0, help="P8: seconds held inside the cave")
    ap.add_argument("--hold", type=int, default=120, help="seconds a sample is held after its load")
    ap.add_argument("--pre-hold", type=int, default=40, help="P2: seconds the first load is held")
    ap.add_argument("--title-settle", type=float, default=4.0, help="seconds after the title scene before input")
    ap.add_argument("--tool-start", default="spot", choices=("spot", "menu"),
                    help="tool side: spot = a run spot (F7, needs the practice file's bridge); "
                         "menu = the run file alone, started by the menu as vanilla")
    ap.add_argument("--out", help="move each sample's files here (<out>/<side>/)")
    ap.add_argument("--game-root", default=os.environ.get("FOREST_ROOT") or DEFAULT_GAME)
    args = ap.parse_args(argv)

    by_menu = args.side == "vanilla" or args.tool_start == "menu"
    if args.side == "tool" and by_menu and (args.preset or args.select):
        print("parity-drive: --tool-start menu loads the slot by the menu - no --preset / --select")
        return 2
    side_mod = _load("parity_side", "parity-side.py")
    actual = side_mod.side(args.game_root)
    if actual != args.side:
        print("parity-drive: the install is on the %s side, not %s (scripts/parity-side.py)" % (actual, args.side))
        return 2
    if not os.path.isfile(os.path.join(args.game_root, "BepInEx", "plugins", side_mod.SAMPLER_NAME)):
        print("parity-drive: the sampler is not installed (parity-side.py sampler install)")
        return 2
    if args.path == "P8" and not args.fixture:
        print("parity-drive: P8 starts from a fixture (--fixture tools/ParitySampler/fixtures/cave-mouth.fosave)")
        return 2
    if args.side == "tool" and args.fixture and not by_menu:
        if args.preset:
            print("parity-drive: --fixture is the tool side's preset - give one of them")
            return 2
        args.preset = args.fixture
    if args.side == "tool" and args.preset:
        args.select = SPOT_ID
    if args.side == "tool" and not by_menu and args.path not in DEATH_CFG and not args.select:
        print("parity-drive: the tool side needs --preset <.fosave> or --select <run spot id> (a run starts on a run spot)")
        return 2
    g = Game(args.game_root)
    if g.running():
        print("parity-drive: The Forest is running - close it first (each sample is a fresh launch)")
        return 2
    if args.side == "tool" and args.path in DEATH_CFG:
        want = DEATH_CFG[args.path]
        have = (cfg_value(g.cfg_text(), "Deaths", "OnDeath"), cfg_value(g.cfg_text(), "Deaths", "QuickLoadSkipMenu"))
        if have != want:
            print("parity-drive: tool %s needs [Deaths] OnDeath = %s, QuickLoadSkipMenu = %s (the cfg has %s, %s)"
                  % ((args.path,) + want + have))
            return 2
    results = []
    installed = []   # the spot this drive installed (a refusal installs nothing - and removes nothing)
    try:
        if by_menu and args.fixture:
            g.put_fixture(args.fixture, args.slot)
        if args.side == "tool" and args.preset:
            g.install_spot(args.preset)
            installed.append(SPOT_ID)
        for i in range(args.n):
            n = args.start + i
            print("%s %s sample %d (%d of %d)" % (args.side, args.path, n, i + 1, args.n))
            r = drive_sample(g, args.path, args.side, n, args)
            r["moved"] = move_out(g, args.side, list(r["files"].values()), args.out)
            results.append(r)
            print("  done: %s" % json.dumps({k: r[k] for k in ("files", "run_mode", "closed")}))
    except (DriveError, KeyboardInterrupt) as e:
        print("parity-drive: stopped: %s - closing the game (%s)" % (e, g.close()))
        return 1
    finally:
        for name in ("path.txt", "action.txt"):
            try:
                os.remove(os.path.join(g.sdir, name))
            except OSError:
                pass
        if installed:
            g.close()
            g.remove_spot()
    print("parity-drive: %d sample(s) done" % len(results))
    return 0


if __name__ == "__main__":
    sys.exit(main())
