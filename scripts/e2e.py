#!/usr/bin/env python3
"""The end-to-end bridge suite: golden journeys through the live game (docs/harness.md 8a, 8b, 10b, 10c).

    python scripts/e2e.py                  # every journey in tests/e2e/, in name order
    python scripts/e2e.py restart timed    # only journeys whose name contains one of these
    python scripts/e2e.py --main           # in the main install: without --main only a test copy is played
    python scripts/e2e.py --main --smoke          # the post-release smoke: the journeys marked SMOKE
    python scripts/e2e.py --main --smoke --release v0.24.N   # from the release skill, on the tag's Dev build
    python scripts/e2e.py --list           # what there is
    python scripts/e2e.py --evidence       # record each passed journey's tasks (tasks.py evidence --by e2e)
    python scripts/e2e.py --by lane-2 --wait 1800   # the game lock's holder; wait for another driver

The suite drives the plugin's Dev build (T-0472): the test bridge is not in
a Release build, so the release smoke runs on the Dev build of the released
commit (scripts/deploy.ps1, game closed). --update, which installed the
release itself, is refused for that reason.

One game driver at a time (T-0508): the suite takes the shared game lock (`loop.py lock`, in the git
common dir) for its run and frees it at the end; a lock its --by already holds (`loop.py lock take game
--by lane-2`) is used, not freed. Held by someone else: it waits --wait seconds, then exits 2 naming
the holder.

Each journey is a file in tests/e2e/ (NAME, SMOKE, TASKS, run(t)). The game is
driven through the forest MCP server's own code: `forest-bridge-mcp --call
<tool> <json>` (built into tools/BridgeMcp/bin/cli, a copy no running MCP
server locks). Every wait has a timeout. One waits on whoever started it, at each start of the game: a
look at the slot list before a save is loaded (scripts/slot_look.py), so run it in the background.

Test hygiene is code (10b): before the first journey the save slot is copied
to SlotN.e2e-backup in every account's folder, uploads are turned off and the config, git status, god
mode and the main window are noted; after the last one - pass or fail - all
of it is put back and compared, the journeys' own files (segments/e2e.txt,
e2e-* savestates, runs/e2e-*) are deleted, and every run mode attempt the
journeys started is deleted from the site through the admin API (10c,
FOREST_SITE_ADMIN_TOKEN, never printed). A difference is a failure.

The report: tests/e2e/reports/<time>.md (git-ignored), one line per check.
Exit code 0 = every journey passed, 1 = a failure, 2 = could not start.
"""

import argparse
import datetime
import hashlib
import importlib.util
import json
import os
import re
import shutil
import subprocess
import sys
import time
import urllib.error
import urllib.request
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import game_root as G  # noqa: E402 - which install this checkout drives (T-0641)
import slot_look  # noqa: E402
import unity_prefs  # noqa: E402

ROOT = Path(__file__).resolve().parent.parent
JOURNEYS = ROOT / "tests" / "e2e"
REPORTS = JOURNEYS / "reports"
MCP_DIR = ROOT / "tools" / "BridgeMcp"
CLI_DLL = MCP_DIR / "bin" / "cli" / "forest-bridge-mcp.dll"
SITE = "https://forest.deter.cloud"
PLUGIN = "BepInEx_Manager"
HOST = "OverlayPlugin._host"
SLOT = G.slot()  # the known save every journey loads (docs/bridge.md *Loading a save*); a second game has its own
PREFIX = "e2e-"  # every file, spot and savestate a journey makes starts with this


GAME_ROOT = Path(G.game_root())
CONFIG = GAME_ROOT / "BepInEx" / "config" / "ForestOverlay"
BRIDGE = Path((None if G.read_file()[0] else G.user_env("FOREST_BRIDGE")) or CONFIG / "bridge")
LOG = GAME_ROOT / "BepInEx" / "LogOutput.log"
CFG = GAME_ROOT / "BepInEx" / "config" / "com.deter.forestoverlay.cfg"
SAVES = Path(os.environ.get("USERPROFILE", "")) / "AppData" / "LocalLow" / "SKS" / "TheForest"


# A release is a Release build: no test bridge to drive (T-0472).
UPDATE_REFUSED = ("--update installed the latest release, which has no test bridge since T-0472 (the bridge is in "
                  "the Dev build only). Check out the released commit, close the game, deploy its Dev build "
                  "(scripts/deploy.ps1), then run without --update.")


class Fail(Exception):
    """A check that did not hold: the journey stops, the suite goes on."""


class Abort(Exception):
    """The suite cannot go on (no game, no bridge): later journeys are skipped."""


# ---------------------------------------------------------------------------
# The game, through the MCP server's tools


def ensure_cli():
    """Builds the --call copy when a source file is newer than it."""
    newest = max(p.stat().st_mtime for p in MCP_DIR.glob("*.cs"))
    newest = max(newest, (MCP_DIR / "BridgeMcp.csproj").stat().st_mtime)
    if CLI_DLL.exists() and CLI_DLL.stat().st_mtime >= newest:
        return
    print("e2e: building tools/BridgeMcp into bin/cli ...", flush=True)
    r = subprocess.run(["dotnet", "build", str(MCP_DIR), "-c", "Release", "-o", str(CLI_DLL.parent),
                        "-nologo", "-v", "q"], capture_output=True, text=True)
    if r.returncode != 0:
        raise Abort("tools/BridgeMcp did not build:\n" + (r.stdout + r.stderr)[-2000:])


class Block:
    def __init__(self, cmd):
        self.cmd, self.lines, self.error, self.closed = cmd, [], None, False

    def __repr__(self):
        return "> %s\n%s%s" % (self.cmd, "\n".join(self.lines), "\nerror: " + self.error if self.error else "")


def parse_run(text):
    """The `run` tool's transcript -> blocks (Tools.Run / BridgeReply.Text)."""
    blocks, cur = [], None
    for line in text.replace("\r", "").split("\n"):
        if line.startswith("> "):
            cur = Block(line[2:])
            blocks.append(cur)
        elif cur is None or re.match(r"^-- \d+ command\(s\)", line):
            continue
        elif re.match(r"^ok \([^)]*\)$", line):
            cur.closed = True
        elif line.startswith("error: "):
            cur.error, cur.closed = line[7:], True
        elif line != "(no reply yet - still running in game)":
            cur.lines.append(line)
    return blocks


def parse_value(line):
    """`path = value  (Type)` -> value (ObjectProbe.Get)."""
    v = line.split(" = ", 1)[1] if " = " in line else line
    v = re.sub(r"  \([^()]*\)$", "", v).strip()
    return v[1:-1] if len(v) >= 2 and v[0] == v[-1] == '"' else v


def parse_items(lines):
    """A list's `get`: the value line, then `  [i] item` lines."""
    return [re.sub(r"^\s*\[\d+\]\s*", "", l).strip().strip('"') for l in lines[1:] if re.match(r"^\s*\[\d+\]", l)]


def parse_vec(text):
    nums = re.findall(r"-?\d+(?:\.\d+)?", text)
    if len(nums) < 3:
        raise Fail("no x, y, z in %r" % text)
    return tuple(float(n) for n in nums[:3])


def dist(a, b):
    return sum((x - y) ** 2 for x, y in zip(a, b)) ** 0.5


class Game:
    def __init__(self):
        self._mods = None

    def call(self, tool, args=None, timeout=900):
        """One MCP tool; its text. An error result raises Fail."""
        if tool == "game" and (args or {}).get("action") in ("launch", "restart"):   # before a restart closes it
            why = G.unfit_settings(str(GAME_ROOT))
            if why:
                raise Abort("the game is not started: " + why)
        try:
            r = subprocess.run(["dotnet", str(CLI_DLL), "--call", tool, json.dumps(args or {})],
                               capture_output=True, text=True, encoding="utf-8", timeout=timeout)
        except subprocess.TimeoutExpired:
            raise Fail("%s took over %d s" % (tool, timeout))
        try:
            res = json.loads(r.stdout.strip().splitlines()[-1])
        except (ValueError, IndexError):
            raise Abort("%s: no result from the MCP CLI (%s)" % (tool, (r.stderr or r.stdout)[-500:]))
        text = "\n".join(c.get("text", "") for c in res.get("content", []) if c.get("type") == "text")
        if res.get("isError"):
            raise Fail("%s: %s" % (tool, text))
        if tool == "game":
            self._mods = None
        return text

    def run(self, *lines, timeout=None, errors_ok=False):
        args = {"commands": list(lines)}
        if timeout:
            args["timeout_s"] = timeout
        try:
            text = self.call("run", args, timeout=(timeout or 600) + 60)
        except Fail as e:
            if "not delivered" in str(e) or "not running" in str(e):
                raise Abort(str(e))
            raise
        blocks = parse_run(text)
        if len(blocks) < len(lines) or not all(b.closed for b in blocks):
            raise Fail("the bridge did not finish %r:\n%s" % (list(lines), text[-1500:]))
        if not errors_ok:
            for b in blocks:
                if b.error:
                    raise Fail("`%s`: %s" % (b.cmd, b.error))
        return blocks

    def get(self, target, path):
        b = self.run('get %s %s' % (target, quote(path)))[0]
        return parse_value(b.lines[0]) if b.lines else ""

    def mod(self, module_id):
        """`OverlayPlugin._host._modules[id]` path: the bridge looks the module up by its Id."""
        return "%s._modules[%s]" % (HOST, module_id)

    def status(self):
        lines = self.run("status")[0].lines
        s = {"raw": "\n".join(lines)}
        for line in lines:
            m = re.match(r"scene '([^']*)'", line)
            if m:
                s["scene"] = m.group(1)
            if line.startswith("player "):
                s["player"] = None if "not found" in line else parse_vec(line)
            m = re.match(r"savestates (\w+)", line)
            if m:
                s["savestates"] = m.group(1)
        return s

    def pos(self):
        p = self.status().get("player")
        if p is None:
            raise Fail("no player")
        return p


def quote(arg):
    return '"%s"' % arg if " " in arg else arg


# ---------------------------------------------------------------------------
# The log


class Log:
    def mark(self):
        try:
            return LOG.stat().st_size
        except OSError:
            return 0

    def since(self, mark):
        try:
            with open(LOG, "rb") as f:
                size = f.seek(0, 2)
                f.seek(mark if size >= mark else 0)  # a launch starts a new file
                return f.read().decode("utf-8", "replace")
        except OSError:
            return ""

    def wait(self, pattern, mark, timeout, what=None):
        rx = re.compile(pattern)
        end = time.time() + timeout
        while True:
            m = rx.search(self.since(mark))
            if m:
                return m
            crash = new_crash()
            if crash:
                raise Abort("the game crashed (Unity's crash folder %s) while waiting for /%s/%s - "
                            "python scripts/symbolize-crash.py \"%s\"" % (
                                crash, pattern, " (" + what + ")" if what else "", crash / "crash.dmp"))
            if time.time() > end:
                raise Fail("no log line /%s/ within %d s%s" % (pattern, timeout, " (" + what + ")" if what else ""))
            time.sleep(0.5)


CRASH_FOLDER = re.compile(r"^\d{4}-\d{2}-\d{2}_\d{6}$")   # Unity's crash folder: YYYY-MM-DD_HHMMSS


def crash_folders(root=None):
    """Unity's crash folders (`<date>_<time>/crash.dmp` beside TheForest.exe) in the game root, by name."""
    root = Path(root) if root is not None else GAME_ROOT
    try:
        found = [d for d in root.iterdir() if CRASH_FOLDER.match(d.name) and (d / "crash.dmp").is_file()]
    except OSError:
        return {}
    return {d.name: d for d in found}


CRASH_BASELINE = set(crash_folders())   # what the game root held before this suite ran (T-0189)


def new_crashes(root=None, before=None):
    """The crash folders made since `before` (default: when the suite started), oldest first."""
    before = CRASH_BASELINE if before is None else before
    return [d for name, d in sorted(crash_folders(root).items()) if name not in before]


def new_crash():
    """The first crash folder made since the suite started, or None."""
    found = new_crashes()
    return found[0] if found else None


# ---------------------------------------------------------------------------
# Shared steps


def in_game(g):
    s = g.status()
    return s.get("player") is not None and s.get("scene", "").startswith("ForestMain")


def check_save_read(lines, slot):
    """The bridge's answer to GetLocalSlotPath: the folder the game reads the slot from must hold a save.
    Without one the game starts a new game and says nothing (Steam not running: it reads another folder, T-1239)."""
    m = re.search(r' returned "?([^"]*)"?$', lines[-1] if lines else "")
    if not m or not m.group(1):
        raise Fail("the game did not say where it reads slot %d from: %s" % (slot, lines))
    folder = Path(m.group(1))
    if not any(folder.glob("*__RESUME__")):
        raise Fail("no save in slot %d where the game reads it (%s): it starts a new game instead. "
                   "Without Steam running the game reads the saves in the folder 0, not your account's: start Steam, "
                   "then the game again" % (slot, folder))


_looker = None


def look_first(g):
    """Nothing is loaded before the slot list was looked at, at this start of the game."""
    global _looker
    _looker = _looker or slot_look.Looker(sys.modules[__name__])
    _looker(g)


def load_slot(t, slot=SLOT, timeout=150):
    """Title screen -> the slot's save (docs/bridge.md *Loading a save*), once somebody looked at the slot list."""
    g = t.game
    if in_game(g):
        return
    look_first(g)
    mark = t.log.mark()
    lines = g.run("type TitleScreen")[0].lines
    m = re.search(r"#(-?\d+)", "\n".join(lines))
    if not m:
        raise Fail("no TitleScreen on screen: %s" % lines)
    h = "#" + m.group(1)
    asked = g.run("call %s TitleScreen.OnLoad" % h, "wait 1", "call %s TitleScreen.OnSlotSelection %d" % (h, slot),
                  "call static:TheForest.Utils.SaveSlotUtils GetLocalSlotPath")[-1]
    check_save_read(asked.lines, slot)
    # With the practice file loaded its SavestateModule logs "Load n finished"; the run file alone
    # never does, so there only the scene and the player count (T-0694).
    if g.get("static:ForestOverlay.Core.PracticePack", "Loaded").lower() == "true":
        t.log.wait(r"Load \d+ finished", mark, timeout, "slot %d loading" % slot)
    end = time.time() + timeout
    while not in_game(g):
        if time.time() > end:
            raise Fail("slot %d loaded but no player in ForestMain within %d s" % (slot, timeout))
        time.sleep(1)
    t.ok("slot %d loaded in %.0f s" % (slot, time.time() - t.started))
    if t.after_load:
        t.after_load()


def to_title(t, timeout=90):
    """Back to the title screen without closing the game (docs/bridge.md: a reset)."""
    g = t.game
    g.run("call static:UnityEngine.SceneManagement.SceneManager LoadScene TitleScene")
    end = time.time() + timeout
    while not (g.status().get("scene") == "TitleScene" and
               re.search(r"#-?\d+", "\n".join(g.run("type TitleScreen")[0].lines))):
        if time.time() > end:
            raise Fail("no title screen after %d s" % timeout)
        time.sleep(1)


def spot_ids(text):
    return {m.strip().lower() for m in re.findall(r"(?m)^\s*id\s*=(.*)$", text)}


def without_spots(text, ids):
    """A spot file's text without the [segment] blocks of these ids."""
    head, *blocks = re.split(r"(?m)^(?=[ \t]*\[segment\])", text)
    return head + "".join(b for b in blocks if not spot_ids(b) & ids)


def segments(t, text):
    """Adds the journey's spots to segments/e2e.txt (the clean-up deletes it) and reloads the list. A spot already
    in it is replaced: of two with one id the game keeps the first, so a corrected spot would never be read."""
    path = CONFIG / "segments" / "e2e.txt"
    old = path.read_text(encoding="utf-8") if path.exists() else "# e2e test spots - scripts/e2e.py deletes this file\n"
    path.write_text(without_spots(old, spot_ids(text)) + "\n" + text.strip() + "\n", encoding="utf-8")
    t.game.run("call %s %s.Reload" % (PLUGIN, t.game.mod("practice")))


def savestate_header(path):
    head = {}
    with open(path, encoding="utf-8-sig") as f:
        for line in f:
            if " = " not in line:
                if head:
                    break
                continue
            k, v = line.rstrip("\n").split(" = ", 1)
            head[k.strip()] = v
            if k.strip() == "data":
                break
    return head


# ---------------------------------------------------------------------------
# A journey's context


class Context:
    def __init__(self, game, log, journey):
        self.game, self.log, self.journey = game, log, journey
        self.lines, self.started, self.shots, self.attempts = [], time.time(), [], []
        self.after_load = None   # called when load_slot has put him in a world

    def ok(self, what):
        self.lines.append("ok    " + what)
        print("  ok    " + what, flush=True)

    def note(self, what):
        self.lines.append("note  " + what)
        print("  note  " + what, flush=True)

    def check(self, cond, what, detail=""):
        if not cond:
            raise Fail(what + (": " + detail if detail else ""))
        self.ok(what)

    def near(self, pos, want, tol, what):
        d = dist(pos, want)
        self.check(d <= tol, "%s within %.1f m (%.2f m)" % (what, tol, d),
                   "at %s, want %s" % (fmt(pos), fmt(want)))

    def cut_bush(self, near, radius=6):
        """Cuts the bush whose view is nearest `near` (BushDamage.Hit 5); its scene object's name."""
        g = self.game
        g.run("tp %.2f %.2f %.2f" % near, "wait 1.5")
        views = g.run("type BushDamage %d" % radius)[0].lines
        m = re.search(r"#(-?\d+)", "\n".join(views))
        if not m:
            raise Fail("no bush within %d m of %s" % (radius, fmt(near)))
        scene = [l for l in g.run("type LOD_Bush %d" % radius)[0].lines if "Nature_Spawned/" in l]
        if not scene:
            raise Fail("the bush view has no Nature_Spawned scene object")
        name = re.search(r"Nature_Spawned/(\S+)", scene[0]).group(1)
        # The control: `has` finds it while it stands, so "still cut" later means something.
        self.check(self.has(name), "bush %s standing before the cut" % name)
        g.run("call #%s BushDamage.Hit 5" % m.group(1), "wait 1.5")
        self.check(not self.has(name), "bush %s cut" % name)
        return name

    def has(self, name):
        """The bush stands: an active Nature_Spawned/<name>. Not `find all` - with savestates in use
        NatureKeeper keeps each cut bush's copy under an inactive holder (Game/NatureKeeper.cs)."""
        lines = self.game.run("find %s" % name)[0].lines
        return any(re.search(r"\sNature_Spawned/%s\s" % re.escape(name), l + " ") for l in lines)

    def shot(self, name):
        b = self.game.run("shot " + PREFIX + name)[0]
        path = BRIDGE / (PREFIX + name + ".png")
        end = time.time() + 10
        while not (path.exists() and path.stat().st_size > 0) and time.time() < end:
            time.sleep(0.3)
        self.check(path.exists() and path.stat().st_size > 0, "shot %s" % path.name, " ".join(b.lines))
        self.shots.append(path)
        return path


def fmt(v):
    return "(%s)" % ", ".join("%.2f" % x for x in v)


# ---------------------------------------------------------------------------
# Test hygiene (10b, 10c)


def tree_digest(folder):
    h, size = hashlib.sha1(), 0
    for p in sorted(folder.rglob("*")):
        if p.is_file():
            data = p.read_bytes()
            size += len(data)
            h.update(str(p.relative_to(folder)).encode() + b"\0" + data)
    return h.hexdigest(), size


def changed_files(before, after):
    """The relative paths that differ between two folders (added, gone or changed)."""
    def files(d):
        return {str(p.relative_to(d)): p for p in d.rglob("*") if p.is_file()}
    a, b = files(before), files(after)
    return sorted(k for k in set(a) | set(b) if k not in a or k not in b or a[k].read_bytes() != b[k].read_bytes())


def slot_dirs():
    """The slot in every account's folder: which one the game reads depends on whether Steam runs (T-1239)."""
    return [d for d in sorted(p / "SinglePlayer" / ("Slot%d" % SLOT) for p in SAVES.glob("*")) if d.is_dir()]


def slot_name(slot):
    return "%s/%s" % (slot.parent.parent.name, slot.name)


# The task file other agents write while a suite runs (the pipelined loop, author 2026-10-21; T-0448).
TASK_PATHS = ("tasks/tasks.jsonl", "tasks/loop.jsonl", "tasks/notes/", "docs/tasks.md")


def without_task_files(porcelain):
    return "".join(l for l in porcelain.splitlines(True) if not l[3:].strip().startswith(TASK_PATHS))


def git_status():
    out = subprocess.run(["git", "status", "--porcelain"], cwd=ROOT, capture_output=True, text=True).stdout
    return without_task_files(out)


def own_files():
    found = [CONFIG / "segments" / "e2e.txt"]
    found += list((CONFIG / "savestates").glob(PREFIX + "*.fosave"))
    found += list((CONFIG / "savestates" / "segments").glob(PREFIX + "*.fosave"))
    found += [p for p in (CONFIG / "runs").glob(PREFIX + "*")]
    # A run mode attempt's local report (RunModeModule): its `started` names the e2e run spot.
    for txt in (CONFIG / "run-reports").glob("attempt-*.txt"):
        try:
            if "(own spot %s" % PREFIX in txt.read_text(encoding="utf-8-sig", errors="replace")[:600]:
                found += [txt, txt.with_suffix(".log")]
        except OSError:
            pass
    return [p for p in found if p.exists()]


def forget_sent(attempts):
    """Drops deleted test attempts from the Runs tab's list (uploads/attempts/sent.txt: `id|state|time`)."""
    path = CONFIG / "uploads" / "attempts" / "sent.txt"
    if not attempts or not path.exists():
        return 0
    raw = path.read_bytes()
    lines = raw.split(b"\n")
    keep = [l for l in lines if l.split(b"|", 1)[0].lstrip(b"\xef\xbb\xbf").strip().decode("utf-8", "replace") not in attempts]
    if len(keep) != len(lines):
        if raw.startswith(b"\xef\xbb\xbf") and not keep[0].startswith(b"\xef\xbb\xbf"):
            keep[0] = b"\xef\xbb\xbf" + keep[0]
        path.write_bytes(b"\n".join(keep))
    return len(lines) - len(keep)


def remove(paths):
    for p in paths:
        if p.is_dir():
            shutil.rmtree(p, ignore_errors=True)
        else:
            try:
                p.unlink()
            except OSError:
                pass


def config_values(text):
    """The `key = value` lines of a config file."""
    return set(l.strip() for l in text.splitlines() if "=" in l and not l.lstrip().startswith("#"))


# Config values that act for the runner: never shown, not even in part (T-1239).
SECRET = re.compile(r"(token|speedrunkey|api_?key|secret|password)$", re.I)


def config_changes(before, after):
    """What differs between two config texts, "-" was and "+" is; of a secret only empty, set or changed."""
    was, now = config_values(before), config_values(after)
    out = []
    for sign, lines, others in (("-", was - now, now - was), ("+", now - was, was - now)):
        for line in sorted(lines):
            key, value = [x.strip() for x in line.split("=", 1)]
            if SECRET.search(key):
                other = [o.split("=", 1)[1].strip() for o in others if o.split("=", 1)[0].strip() == key]
                word = "empty" if not value else "changed" if sign == "+" and any(other) else "set"
                line = "%s = (%s)" % (key, word)
            out.append(sign + line)
    return out


class Hygiene:
    def __init__(self, game):
        self.g, self.problems, self.lines = game, [], []
        self.slots = []  # (folder, its copy, its digest)

    def before(self):
        self.git = git_status()
        self.cfg_bytes = CFG.read_bytes() if CFG.exists() else b""
        self.cfg = self.cfg_bytes.decode("utf-8-sig")
        remove(own_files())  # left by a run that was killed
        for old in BRIDGE.glob(PREFIX + "*.png"):
            remove([old])
        self.back_up_slots()
        up = self.g.mod("upload")
        self.uploads = self.g.get(PLUGIN, up + "._enabled.Value")
        self.g.run("set %s %s._enabled.Value false" % (PLUGIN, up))
        # The one-time send question (T-0457) hides the window's tabs until answered.
        self.asked = self.g.get(PLUGIN, up + "._asked.Value")
        self.g.run("set %s %s._asked.Value true" % (PLUGIN, up))
        self.god = self.g.get("static:Cheats", "GodMode")
        self.energy = self.g.get("static:Cheats", "InfiniteEnergy")
        self.panel = self.g.get(PLUGIN, self.g.mod("mainwindow") + ".PanelOpen")
        self.lines.append("uploads were %s - off for the suite; god mode %s, infinite energy %s, window open %s"
                          % (self.uploads, self.god, self.energy, self.panel))

    def back_up_slots(self):
        found = [(slot, slot.with_name(slot.name + ".e2e-backup")) for slot in slot_dirs()]
        for slot, backup in found:   # before the first copy: a refusal leaves none behind
            if backup.exists():
                raise Abort("%s exists - an earlier e2e run did not finish: compare it with %s, put it back "
                            "if the slot changed, delete it, then run again" % (backup, slot.name))
        for slot, backup in found:
            shutil.copytree(slot, backup)
            digest = tree_digest(slot)
            self.slots.append((slot, backup, digest))
            self.lines.append("slot %s backed up (%d bytes)" % (slot_name(slot), digest[1]))

    def put_slots_back(self):
        for slot, backup, digest in self.slots:
            now = tree_digest(slot)
            if now == digest:
                remove([backup])
                self.lines.append("slot %s unchanged (%d bytes); backup removed" % (slot_name(slot), now[1]))
                continue
            changed = changed_files(backup, slot)
            remove([slot])
            shutil.copytree(backup, slot)
            ok = tree_digest(slot) == digest
            if ok:
                remove([backup])
            self.problems.append("slot %s changed during the suite (%d -> %d bytes; %s) - %s" % (
                slot_name(slot), digest[1], now[1], ", ".join(changed) or "no file differs",
                "put back from the backup" if ok else "put back, but it still differs: the backup is kept"))

    def after(self, attempts):
        g = self.g
        remove(own_files())
        try:
            # The spots list is the practice file's: with the run file alone there is no practice
            # module to reload, and the rest below must still be put back (T-0693).
            if in_game(g) and g.get("static:ForestOverlay.Core.PracticePack", "Loaded").lower() == "true":
                g.run("call %s %s.Reload" % (PLUGIN, g.mod("practice")))
            g.run("set %s %s._enabled.Value %s" % (PLUGIN, g.mod("upload"), self.uploads.lower()))
            g.run("set %s %s._asked.Value %s" % (PLUGIN, g.mod("upload"), self.asked.lower()))
            g.run("set static:Cheats GodMode %s" % self.god.lower(), "set static:Cheats InfiniteEnergy %s" % self.energy.lower())
            if g.get(PLUGIN, g.mod("mainwindow") + ".PanelOpen") != self.panel:
                g.run("call %s %s.TogglePanel" % (PLUGIN, g.mod("mainwindow")))
            self.lines.append("uploads, god mode, infinite energy and the window put back")
        except (Fail, Abort) as e:
            try:
                state = g.call("status")
            except (Fail, Abort) as e2:  # a frozen game: status itself fails; the slot below must still be put back
                state = str(e2)
            if "game: not running" in state and self.cfg_bytes:
                # Closed (a crash): the config file is the settings' home - write back the one we found.
                CFG.write_bytes(self.cfg_bytes)
                self.lines.append("game closed: the config file written back as found (uploads %s)" % self.uploads)
            else:
                self.problems.append("could not put the game settings back: %s" % e)

        self.put_slots_back()

        cfg = CFG.read_text(encoding="utf-8-sig") if CFG.exists() else ""
        # The values, not the text: BepInEx rewrites the file (order, comments) when it saves.
        changes = config_changes(self.cfg, cfg)
        if changes:
            self.problems.append("the plugin's config changed: %s" % "; ".join(changes))
        else:
            self.lines.append("config values unchanged" + (" (the file was rewritten)" if cfg != self.cfg else ""))

        if git_status() != self.git:
            self.problems.append("git status changed during the suite:\n" + git_status())
        else:
            self.lines.append("git status unchanged")

        left = own_files()
        if left:
            self.problems.append("still on disk: %s" % ", ".join(str(p) for p in left))
        self.delete_attempts(attempts)

    def delete_attempts(self, attempts):
        if not attempts:
            return
        token = G.user_env("FOREST_SITE_ADMIN_TOKEN")
        if not token:
            self.problems.append("FOREST_SITE_ADMIN_TOKEN not set - delete these test attempts by hand: %s"
                                 % ", ".join(attempts))
            return
        gone = []
        for a in attempts:
            req = urllib.request.Request("%s/api/admin/attempts/%s" % (SITE, a), method="DELETE",
                                         headers={"X-Admin-Token": token, "User-Agent": "forest-e2e"})
            try:
                with urllib.request.urlopen(req, timeout=20) as r:
                    self.lines.append("site: test attempt %s deleted (%d)" % (a, r.status))
                    gone.append(a)
            except urllib.error.HTTPError as e:
                if e.code == 404:
                    self.lines.append("site: test attempt %s was not on the site" % a)
                    gone.append(a)
                else:
                    self.problems.append("site: deleting attempt %s failed: HTTP %d" % (a, e.code))
            except urllib.error.URLError as e:
                self.problems.append("site: deleting attempt %s failed: %s" % (a, e.reason))
        n = forget_sent(gone)
        if n:
            self.g.run("set %s %s._recentDirty true" % (PLUGIN, self.g.mod("upload")), errors_ok=True)
            self.lines.append("Runs tab: %d deleted test attempt(s) dropped from uploads/attempts/sent.txt" % n)


# ---------------------------------------------------------------------------
# The suite


def load_journeys():
    # Journeys `import e2e`: this module, not a second copy whose Fail the
    # runner would not catch.
    sys.modules.setdefault("e2e", sys.modules[__name__])
    found = []
    for path in sorted(JOURNEYS.glob("[0-9][0-9]_*.py")):
        spec = importlib.util.spec_from_file_location("e2e_" + path.stem, path)
        mod = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(mod)
        mod.ID = path.stem[3:]
        found.append(mod)
    return found


def expected_version():
    m = re.search(r"<Version>([^<]+)</Version>", (ROOT / "ForestOverlay.csproj").read_text(encoding="utf-8-sig"))
    return m.group(1) if m else None


def record(cmd):
    r = subprocess.run([sys.executable, str(ROOT / "scripts" / "tasks.py")] + cmd, capture_output=True, text=True)
    if r.returncode != 0:
        print("e2e: tasks.py %s failed: %s" % (cmd[0], (r.stdout + r.stderr).strip()))


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__.split("\n\n")[0])
    ap.add_argument("only", nargs="*", help="journeys whose name contains one of these")
    ap.add_argument("--smoke", action="store_true", help="only the SMOKE journeys (8b)")
    ap.add_argument("--update", action="store_true",
                    help="refused since T-0472: a release has no bridge - deploy the Dev build instead")
    ap.add_argument("--release", help="add the result as a note on the tasks released in this version")
    ap.add_argument("--evidence", action="store_true", help="record passed journeys' TASKS (--by e2e)")
    ap.add_argument("--list", action="store_true")
    ap.add_argument("--by", default="e2e", help="the game lock's holder (T-0508): the lane's worker, e.g. main")
    ap.add_argument("--wait", type=float, default=0.0, help="seconds to wait while another driver holds the game")
    ap.add_argument("--main", action="store_true", help="play in the main install, not a test copy")
    a = ap.parse_args(argv)
    if a.update:
        print("e2e: cannot start - " + UPDATE_REFUSED)
        return 2

    journeys = load_journeys()
    if a.smoke:
        journeys = [j for j in journeys if getattr(j, "SMOKE", False)]
    if a.only:
        journeys = [j for j in journeys if any(o in j.ID for o in a.only)]
    if a.list:
        for j in journeys:
            print("%-14s %-5s %-24s %s" % (j.ID, "smoke" if getattr(j, "SMOKE", False) else "",
                                           " ".join(getattr(j, "TASKS", [])), j.NAME))
        return 0
    if not journeys:
        print("e2e: no journey matches")
        return 2
    why = refusal(a.main)
    if why:
        print("e2e: cannot start - " + why)
        return 2
    L = shared_locks()
    lock = G.lock_name(str(GAME_ROOT))
    try:
        took = L.take(lock, a.by, wait=a.wait, pid=os.getpid(), say=lambda m: print("e2e: " + m, flush=True))
    except L.LoopError as e:
        print("e2e: cannot start - %s" % str(e).replace("\n", " / "))
        return 2
    try:
        return suite(a, journeys)
    finally:
        try:
            window_back()
        finally:
            if took:
                L.release_lock(lock, a.by)


def refusal(main):
    """Why no test may run here (T-2137): not the install that was meant, or settings that send. None = go on."""
    return G.wrong_install(str(GAME_ROOT), main) or G.unfit_settings(str(GAME_ROOT))


def shared_locks():
    """scripts/loop.py's shared locks (T-0508)."""
    sys.path.insert(0, str(ROOT / "scripts"))
    import loop
    return loop


def keep_window():
    """The author's saved window size, before the suite starts the game (I-1285). An open game: said that it is not kept."""
    if os.name == "nt":
        print("e2e: " + unity_prefs.OwnWindow().keep()[1], flush=True)


def window_back():
    """However the suite ended, a kept size goes back once the game is closed; a suite leaves it open mostly, so then
    the one who closes it is told how."""
    own = unity_prefs.OwnWindow()
    if os.name != "nt" or not own.kept()[0]:
        return
    print("e2e: " + ("the game is open: once it is closed, `python scripts/window-size.py back` puts the author's window size back"
                     if own.runs() is not False and not own.kept()[1] else own.back()[1]), flush=True)


def suite(a, journeys):
    game, log = Game(), Log()
    started = datetime.datetime.now()
    results, hygiene, attempts = [], None, []
    try:
        ensure_cli()
        status = game.call("status")
        fresh_launch = False  # the launch journey restarts the game unless this run just (re)started it
        keep_window()
        if "game: not running" in status:
            print("e2e: launching the game", flush=True)
            print("  " + game.call("game", {"action": "launch"}).replace("\n", "\n  "), flush=True)
            fresh_launch = True
        hygiene = Hygiene(game)
        hygiene.before()
        for line in hygiene.lines:
            print("hygiene: " + line)
    except (Abort, Fail) as e:
        print("e2e: cannot start - %s" % e)
        return 2

    aborted = None
    for j in journeys:
        t = Context(game, log, j)
        t.version = expected_version()
        t.fresh_launch = fresh_launch
        print("%s - %s" % (j.ID, j.NAME), flush=True)
        if aborted:
            results.append((j, "skipped", aborted, t, 0))
            continue
        verdict, why = "pass", ""
        try:
            j.run(t)
        except Fail as e:
            verdict, why = "FAIL", str(e)
        except Abort as e:
            verdict, why, aborted = "FAIL", str(e), "after an abort: %s" % e
        except Exception as e:  # a bug in the journey: report it, keep going
            verdict, why = "ERROR", "%s: %s" % (type(e).__name__, e)
        if getattr(j, "FATAL", False) and verdict != "pass" and not aborted:
            aborted = "%s failed" % j.ID
        attempts += t.attempts
        took = time.time() - t.started
        print("  %s (%.0f s)%s" % (verdict, took, " - " + why if why else ""), flush=True)
        results.append((j, verdict, why, t, took))

    crashes = new_crashes()
    if crashes:
        # The crash dialog keeps TheForest.exe up with the bridge dead: close it, so the clean-up's
        # game steps fail fast and the next run launches cleanly. The dump stays for symbolize-crash.py.
        hygiene.problems.append("the game crashed - %s (closed it)" % ", ".join(d.name for d in crashes))
        try:
            game.call("game", {"action": "close"})
        except (Fail, Abort):
            pass
    before = len(hygiene.lines)
    hygiene.after(attempts)
    # One the clean-up itself made (it closes and restarts the game) counts too.
    named = {d.name for d in crashes}
    later = [d for d in new_crashes() if d.name not in named]
    if later:
        hygiene.problems.append("the game crashed during the clean-up - %s" % ", ".join(d.name for d in later))
        crashes += later
    for line in hygiene.lines[before:]:
        print("hygiene: " + line)
    for p in hygiene.problems:
        print("hygiene: PROBLEM " + p)

    passed = all(r[1] == "pass" for r in results) and not hygiene.problems
    path = write_report(started, results, hygiene, passed, a)
    summary = "%d/%d journeys passed%s%s" % (sum(1 for r in results if r[1] == "pass"), len(results),
                                            "" if not hygiene.problems else ", %d hygiene problem(s)" % len(hygiene.problems),
                                            "" if not crashes else ", Unity crash folder(s): %s" % ", ".join(d.name for d in crashes))
    print("e2e: %s - %s" % ("PASS" if passed else "FAIL", summary))
    print("e2e: report %s" % path.relative_to(ROOT))

    if a.evidence:
        for j, verdict, why, t, took in results:
            if verdict == "pass":
                for tid in getattr(j, "TASKS", []):
                    record(["evidence", tid, "e2e %s passed (%s): %s" % (j.ID, started.strftime("%Y-%m-%d %H:%M"),
                                                                      "; ".join(l[6:] for l in t.lines if l.startswith("ok"))),
                            "--by", "e2e"])
    if a.release:
        for tid in released_tasks(a.release):
            record(["note", tid, "post-release smoke %s (Dev build) on %s: %s (%s)" % (a.release, started.strftime("%Y-%m-%d"),
                                                                           "PASS" if passed else "FAIL", summary)])
    return 0 if passed else 1


def released_tasks(version):
    path = ROOT / "tasks" / "tasks.jsonl"
    out = []
    for line in path.read_text(encoding="utf-8").splitlines():
        if line.strip():
            t = json.loads(line)
            if t.get("release") == version:
                out.append(t["id"])
    return out


def write_report(started, results, hygiene, passed, a):
    REPORTS.mkdir(parents=True, exist_ok=True)
    path = REPORTS / (started.strftime("%Y%m%d-%H%M%S") + (".smoke" if a.smoke else "") + ".md")
    out = ["# e2e %s - %s" % (started.strftime("%Y-%m-%d %H:%M"), "PASS" if passed else "FAIL"), "",
           "Plugin expected v%s; game %s." % (expected_version(), GAME_ROOT), ""]
    for j, verdict, why, t, took in results:
        out.append("## %s - %s: %s (%.0f s)" % (j.ID, j.NAME, verdict, took))
        out += ["- " + l for l in t.lines]
        if why:
            out.append("- **%s**" % why.replace("\n", " / "))
        for s in t.shots:
            out.append("- shot `%s`" % s)
        out.append("")
    out.append("## Hygiene")
    out += ["- " + l for l in hygiene.lines] + ["- **PROBLEM** " + p for p in hygiene.problems]
    path.write_text("\n".join(out) + "\n", encoding="utf-8")
    return path


if __name__ == "__main__":
    sys.exit(main())
