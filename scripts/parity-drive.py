"""Drive T-0533's parity samples unattended: fresh launch -> the path -> close, n times.

    python scripts/parity-drive.py P1 --side vanilla -n 3 --out <dir>
    python scripts/parity-drive.py P2 --side vanilla -n 2 --out <dir>
    python scripts/parity-drive.py P1 --side tool -n 3 --preset tests/e2e/states/normal.fosave --out <dir>
    python scripts/parity-drive.py P4 --side vanilla -n 2 --out <dir>
    python scripts/parity-drive.py P5 --side tool --out <dir>      # cfg: OnDeath ReloadSave, QuickLoadSkipMenu false
    python scripts/parity-drive.py P8 --side vanilla -n 2 --slot 4 --fixture tools/ParitySampler/fixtures/cave-mouth.fosave --out <dir>
    python scripts/parity-drive.py P12a --side vanilla --cover 2 -n 60 --out <dir>   # every site twice, aimed
    python scripts/parity-drive.py P12a --side tool --cover 2 --out <dir>            # the sites vanilla got
    python scripts/parity-drive.py P12c --shape first --side vanilla --site 4 --cover 8 -n 16 --out <dir>

Real OS input only (scripts/sendinput.py: a hover before every click - the
title menu ignores a bare click); no bridge on the vanilla side. Each
sample is one fresh launch of TheForest.exe (the Unity launcher's Play
pressed as scripts/launch-with-args.py does), so no process history leaks
in; the game is closed after it (WM_CLOSE, then killed after 30 s).

The ParitySampler (tools/ParitySampler, installed with `parity-side.py
sampler install`) does the reading: the driver writes its path.txt (path
id + sample n) before each load and follows its state.txt (scene, loaded,
since_load, heavies, file) - it never asks the game anything else.

Paths (tasks/notes/T-0533.md, Test plan; round 2: P1 P2, round 3: P3 P4 P5 P6 P8, round 5: P12):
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

P12, the new-game start (round 5; tasks/notes/T-0533.md, P12 *The paths*).
Keyed by difficulty and crash site, anchored on the sampler's `control`
event, the sample held --control-hold s (40) after control:
  P12a  a run's start, fresh launch. Vanilla: Single Player -> New Game ->
        the difficulty, Space tapped every 50 ms from the click until the
        sample is open (state.txt loaded=true) plus 1.5 s (the skip).
        Tool: the run file alone, F7 at the title; the log must show
        `new game start (F7)` and `attempt 1 started`.
  P12b  reset mid-run. A first start as P12a held --pre-hold s after
        control (sample "P12b_pre"), then vanilla: Esc -> Exit to main menu
        -> New Game -> the difficulty; tool: F7 held in the attempt
        (`attempt 1 ended - reset - F7 on a new-game start`).
  P12c  death -> automatic restart, --shape first | second (samples
        "P12c1" / "P12c2"). first ([Deaths] QuickLoadOnCapture = true): the
        sampler's "die" once; the tool restarts by itself, vanilla waits
        --death-settle s into the capture, then Esc -> Exit to main menu ->
        New Game. second (QuickLoadOnCapture = false): "die", the settle,
        "die" again; the tool restarts by itself, vanilla takes the game
        over's own title -> New Game.
  --difficulty Hard | HardSurvival puts the difficulty in the sample's
  path id (P12a_Hard): its own group in parity-compare. The tool has no
  Hard Survival start (the Runs tab offers none: RunsBoard.Difficulties).

  Sites. Vanilla draws its site from the second the plane begins
  (site_for_second). --site 4[,0] aims the difficulty click at a second
  that draws one of them (the click-to-plane lead: --lead-fresh 5 s for a
  launch's first game, --lead-later 3.25 s after, then the median of the
  leads this drive measured from each sample's planecrash event); a miss
  is still a sample, under the site it got. --cover K samples until every
  aimed site (all 12 without --site) has K samples of the path in
  <out>/vanilla, at most -n launches. The tool side runs after vanilla
  with its picks = the sites vanilla's samples got, sample for sample
  (--picks-from, default <out>/vanilla; tool sample n takes the site of
  vanilla's sample n, a sample already in <out>/tool is skipped, --cover K
  stops at K a site), or one fixed --site.

  The tool side's set-up, written before the launch and put back after
  the last sample (com.deter.forestoverlay.cfg and categories.txt are
  copied to <file>.parity-backup first; --restore-config puts them back
  after a drive that was killed): a local draft category `parity-newgame`
  (start = newgame, clock = control) appended to categories.txt,
  [RunMode] Category and NewGamePicks, [Site] SendRuns / SendRunAttempts
  off, [Network] CheckAtStartup / RefreshAutomatically off (a fetched
  list would replace the local category - and no update check per
  launch), P12c's [Deaths] OnDeath = ReloadSave and QuickLoadOnCapture.
  The attempts' run-reports move to <out>/run-reports/.

  A sample with no planecrash / control event or no site - and a tool
  sample whose site is not its pick or whose log lacks a line above - goes
  to <out>/rejected/<side>/ and is not counted. --retries N re-drives a
  sample that timed out or crashed under its number.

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
build 20229486), scaled to the window's client size; --xy name=x,y
replaces one for a drive (new_game, Normal, Hard, HardSurvival, ...: a row
not measured yet is refused until it is given). --out moves each
finished sample's file out of the install into <out>/<side>/. The game
must be closed at the start; the side (parity-side.py) must match --side.
"""
import argparse
import calendar
import hashlib
import importlib.util
import json
import math
import os
import re
import subprocess
import sys
import time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
HERE = os.path.dirname(os.path.abspath(__file__))
DEFAULT_GAME = r"C:\Program Files (x86)\Steam\steamapps\common\The Forest"
P12 = ("P12a", "P12b", "P12c")
PATHS = ("P1", "P2", "P3", "P4", "P5", "P6", "P8") + P12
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
# P12's rows (T-0533 round 5). Measured by forest-tester on the vanilla side in a 1920x1080 frame
# (tasks/notes/pr-checks-run49.md 4, 2026-12-16): SINGLE PLAYER (300, 486), NEW GAME (240, 488),
# NORMAL (160, 492), the pause menu's EXIT TO MAIN MENU (300, 634). The two rows this table already
# held come out of scale() at 1080 exactly as measured there (540 -> 486, 704 -> 634), so the two new
# ones are those points brought to this frame (y * 1200 / 1080). TO CONFIRM LIVE with a hover at the
# first P12 sample. HARD and HARD SURVIVAL are not measured: None until --xy gives them.
MENU["new_game"] = (240, 542)
DIFFICULTY_ROW = {"Normal": (160, 547), "Hard": None, "HardSurvival": None}
SLOT_X = {1: 256, 2: 590, 3: 930, 4: 1274, 5: 1620}
SLOT_Y = 740
SCAN = {"esc": 0x01, "f7": 0x41, "w": 0x11, "s": 0x1F, "e": 0x12, "space": 0x39}
# P8's walk from the cave-mouth fixture (bridge 2026-12-03: Cave5Door, the
# player at 598.9 69.1 940.9 facing 104): (key, seconds held), then E.
WALK = {"in": ("w", 2.5), "out": ("s", 1.5)}
# sendinput's own click once the cursor is on the row: the cursor set, 0.1 s, down, 0.05 s, up.
CLICK_S = 0.16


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


def aim_click_time(sites, now, lead, margin=0.3, limit=900):
    """(second, click time): the first second whose plane draws one of `sites` and that a click
    `lead` s before it still reaches (click time >= now + margin); None within `limit` s. The plane's
    second is the wall clock rounded to nearest, so the aim is the second's middle: the click may be
    0.5 s early or late."""
    sites = set(sites)
    for s in sites:
        if not 0 <= s < SITES:
            raise DriveError("site must be 0-%d, not %r" % (SITES - 1, s))
    first = int(math.ceil(now + margin + lead))
    for s in range(first, first + limit):
        if site_for_second(s) in sites:
            return s, s - lead
    return None


class Aim:
    """The click-to-plane lead the aim uses, per kind of game ("fresh": a launch's first, "later"):
    the start value until a sample's planecrash event gave one, then the median of the last five."""

    def __init__(self, fresh=5.0, later=3.25):
        self.start = {"fresh": float(fresh), "later": float(later)}
        self.seen = {"fresh": [], "later": []}

    def add(self, kind, lead):
        if 0.5 <= lead <= 30.0:   # anything else is not a click-to-plane time (a wrong clock, a retry)
            self.seen[kind].append(float(lead))

    def lead(self, kind):
        last = sorted(self.seen[kind][-5:])
        if not last:
            return self.start[kind]
        mid = len(last) // 2
        return last[mid] if len(last) % 2 else (last[mid - 1] + last[mid]) / 2.0


# ---- P12: labels, the plan, the sample's own record

DIFFICULTIES = ("Normal", "Hard", "HardSurvival")
SHAPES = {"first": "1", "second": "2"}   # P12c: the death that counts -> the sample's path id (P12c1 / P12c2)
# The tool's [Deaths] QuickLoadOnCapture per shape (OnDeath = ReloadSave on both).
SHAPE_CFG = {"first": "true", "second": "false"}
# PlaneCrashLocations.markers in the game's own order: index = crashSite (src/Data/PlaneSites.cs, All).
SITE_MARKERS = ("planecrashPos1", "planecrashPos10", "planecrashPos11", "planecrashPos12", "planecrashPos14",
                "planecrashPos2", "planecrashPos3", "planecrashPos4", "planecrashPos5", "planecrashPos7",
                "planecrashPos8", "planecrashPos9")
CATEGORY_ID = "parity-newgame"
CATEGORY_BLOCK = ("[category]\nid = %s\nname = Parity new game (T-0533, local)\nversion = 1\nstatus = draft\n"
                  "difficulty = any\ncreative = no\nmultiplayer = no\nstart = newgame\nclock = control\n" % CATEGORY_ID)
CFG_FILE = "com.deter.forestoverlay.cfg"
BACKUP = ".parity-backup"
ABSENT = ".parity-absent"   # beside a file the drive created: put back = delete it


def p12_label(path, shape=None, difficulty="Normal", pre=False):
    """A P12 sample's path id (letters, digits and _ only - the sampler's Safe): P12a, P12b, P12c1 /
    P12c2, + _Hard / _HardSurvival (the compare's difficulty key), + _pre for the game before the sample."""
    if path not in P12:
        raise DriveError("not a P12 path: %r" % path)
    if difficulty not in DIFFICULTIES:
        raise DriveError("difficulty must be one of %s, not %r" % (", ".join(DIFFICULTIES), difficulty))
    if path == "P12c":
        if shape not in SHAPES:
            raise DriveError("P12c needs --shape first (the first death counts) or second (the capture is kept)")
        path += SHAPES[shape]
    return path + ("" if difficulty == "Normal" else "_" + difficulty) + ("_pre" if pre else "")


def p12_plan(path, side, shape=None, difficulty="Normal"):
    """P12's steps: ("new_game",) = the vanilla menu + the Space taps; ("start_f7", "tap" | "hold") =
    the tool's F7 (held in an attempt: T-0516) and its log line; ("hold_control", "main" | "pre") =
    wait for control, then the hold after it."""
    if side == "tool" and difficulty == "HardSurvival":
        raise DriveError("the tool has no Hard Survival start (the Runs tab offers none and a stored pick "
                         "reads as Hard: RunsBoard.Difficulties / StripDifficulty)")
    lab = p12_label(path, shape, difficulty)
    pre = p12_label(path, shape, difficulty, pre=True)
    vanilla = side == "vanilla"
    start = [("new_game",)] if vanilla else [("start_f7", "tap")]
    if path == "P12a":
        return [("label", lab), ("wait_title",)] + start + [("wait_load", lab), ("hold_control", "main")]
    steps = [("label", pre), ("wait_title",)] + start + [("wait_load", pre), ("hold_control", "pre"), ("label", lab)]
    through_title = [("pause_exit",), ("wait_title",), ("new_game",)]
    if path == "P12b":
        steps += through_title if vanilla else [("start_f7", "hold")]
    elif shape == "first":
        # the first death counts: the tool restarts by itself; vanilla leaves the capture by the menu
        steps += [("action", "die")] + ([("settle", "death")] + through_title if vanilla else [])
    else:
        # the second death only: the capture is kept on both sides, the second death is the game over
        steps += [("action", "die"), ("settle", "death"), ("action", "die")]
        steps += [("wait_title",), ("new_game",)] if vanilla else []
    return steps + [("wait_load", lab), ("hold_control", "main")]


def p12_log_checks(path, shape=None):
    """(regex, least count) of the ForestOverlay log lines a tool-side P12 sample must show."""
    start = r"Run mode: new game start \(F7\) - "
    checks = [(start, 2 if path == "P12b" else 1), (r"Run mode: attempt 1 started ", 1)]
    if path == "P12b":
        checks += [(r"Run mode: attempt 1 ended - reset - F7 on a new-game start", 1)]
    if path == "P12c":
        checks += [(r"Run mode: restart on death - ", 1), (r"Run mode: new game start \(death\) - ", 1)]
    if path != "P12a":
        checks += [(r"Run mode: attempt 2 started ", 1)]
    return checks


def log_missing(log_text, checks):
    """The checks (their regex) the log does not meet."""
    return [rx for rx, least in checks if len(re.findall(rx, log_text or "")) < least]


def parse_utc(iso):
    """A .NET round-trip UTC stamp ('2026-12-16T06:40:05.1234567Z') as epoch seconds; None when it is not one."""
    m = re.match(r"^(\d{4})-(\d\d)-(\d\d)T(\d\d):(\d\d):(\d\d)(\.\d+)?Z?$", iso or "")
    if not m:
        return None
    whole = calendar.timegm(tuple(int(x) for x in m.groups()[:6]) + (0, 0, 0))
    return whole + float(m.group(7) or 0)


def sample_info(lines):
    """A sample file's own record: {"path", "n", "site", "unix", "plane_utc", "control"} from its header and
    the sampler's planecrash / control events (the site at control wins, as in parity-compare)."""
    info = {"path": None, "n": None, "site": None, "unix": None, "plane_utc": None, "control": False}
    for i, line in enumerate(lines):
        head = line[:48]
        if i == 0:
            if '"header"' not in head:
                return info
        elif '"event"' not in head:
            continue   # a heavy record is megabytes: only the header and the events are parsed
        try:
            r = json.loads(line)
        except ValueError:
            continue
        if r.get("type") == "header":
            info["path"], info["n"] = r.get("path"), r.get("sample")
            continue
        what = r.get("what")
        if what not in ("planecrash", "control"):
            continue
        v = dict(p.split("=", 1) for p in (r.get("detail") or "").split() if "=" in p)
        site = int(v["site"]) if re.match(r"^\d+$", v.get("site", "")) else None
        if what == "planecrash" and info["unix"] is None:
            info["unix"] = int(v["unix"]) if re.match(r"^\d+$", v.get("unix", "")) else None
            info["plane_utc"] = parse_utc(v.get("utc"))
            if info["site"] is None:
                info["site"] = site
        elif what == "control" and not info["control"]:
            info["control"] = True
            if site is not None:
                info["site"] = site
    return info


def p12_problems(info, side, pick=None):
    """Why a P12 sample is not one (empty: it is). A tool sample must sit at its pick."""
    probs = []
    if info.get("unix") is None:
        probs.append("no planecrash event")
    if not info.get("control"):
        probs.append("no control event")
    if info.get("site") is None:
        probs.append("no crash site read")
    elif side == "tool" and pick is not None and info["site"] != pick:
        probs.append("site %d is not the pick %d" % (info["site"], pick))
    return probs


def formula_note(info):
    """'' when the sample's site is the formula's for its plane second, else what differs (reported, not
    a rejection: the sampler's second is its own frame's, a boundary can fall between)."""
    if info.get("unix") is None or info.get("site") is None:
        return ""
    want = site_for_second(info["unix"])
    return "" if want == info["site"] else "the formula gives site %d for second %d" % (want, info["unix"])


def site_counts(infos, label):
    """{site: samples} over the valid samples of one path id."""
    out = {}
    for i in infos:
        if i.get("path") == label and not p12_problems(i, "vanilla"):
            out[i["site"]] = out.get(i["site"], 0) + 1
    return out


def next_sample_n(infos, label):
    """The next free sample number of a path id."""
    return max([i["n"] for i in infos if i.get("path") == label and isinstance(i.get("n"), int)] or [0]) + 1


def mirror_picks(vanilla_infos, tool_infos, label, cover=None):
    """The tool side's samples, [(n, site)]: vanilla's valid samples of this path id in sample order, each
    at the site vanilla got; a number the tool side already holds is skipped, and with `cover` a site is
    taken at most that many times (the tool's own samples counted)."""
    by_n = {}
    for i in vanilla_infos:   # a number driven twice: the later file wins (the list is in file-name order)
        if i.get("path") == label and isinstance(i.get("n"), int) and not p12_problems(i, "vanilla"):
            by_n[i["n"]] = i["site"]
    done = set(i["n"] for i in tool_infos if i.get("path") == label and not p12_problems(i, "tool"))
    have = site_counts(tool_infos, label)
    picks = []
    for n in sorted(by_n):
        site = by_n[n]
        if n in done:
            continue
        if cover is not None and have.get(site, 0) >= cover:
            continue
        have[site] = have.get(site, 0) + 1
        picks.append((n, site))
    return picks


def parse_sites(text):
    """--site '4' / '4,0' -> [4, 0]."""
    try:
        sites = [int(x) for x in (text or "").split(",") if x.strip() != ""]
    except ValueError:
        raise DriveError("--site takes site indexes 0-%d (4 or 4,0), not %r" % (SITES - 1, text))
    for s in sites:
        if not 0 <= s < SITES:
            raise DriveError("site must be 0-%d, not %r" % (SITES - 1, s))
    return sites


def menu_points(overrides=None):
    """Every menu point by name (MENU + the difficulty rows), with --xy's name=x,y replacements."""
    pts = dict(MENU)
    pts.update(DIFFICULTY_ROW)
    for item in overrides or []:
        m = re.match(r"^(\w+)=(\d+),(\d+)$", item.strip())
        if not m or m.group(1) not in pts:
            raise DriveError("--xy takes name=x,y in the 1920x1200 frame (names: %s), not %r"
                             % (", ".join(sorted(pts)), item))
        pts[m.group(1)] = (int(m.group(2)), int(m.group(3)))
    return pts


def menu_point(points, name):
    xy = points.get(name)
    if xy is None:
        raise DriveError("the %s row is not measured yet: hover it at 1920x1200 and give --xy %s=x,y" % (name, name))
    return xy


# ---- P12: the tool side's cfg and category (text in, text out)

def cfg_set(cfg_text, section, key, value):
    """A BepInEx cfg with [section] key = value: the line replaced, or added to the section, or the
    section added. Every other byte is kept (comments, order, line ends)."""
    nl = "\r\n" if "\r\n" in cfg_text else "\n"
    lines = cfg_text.splitlines(True)
    cur, last, new = None, None, "%s = %s" % (key, value)
    for i, raw in enumerate(lines):
        t = raw.strip()
        if t.startswith("[") and t.endswith("]"):
            cur = t[1:-1]
            if cur == section:
                last = i
        elif cur == section:
            if t:
                last = i
            if "=" in t and not t.startswith("#") and t.split("=", 1)[0].strip() == key:
                lines[i] = new + (raw[len(raw.rstrip("\r\n")):] or nl)
                return "".join(lines)
    if last is not None:
        if not lines[last].endswith(("\n", "\r")):
            lines[last] += nl
        lines.insert(last + 1, nl + new + nl)
        return "".join(lines)
    text = "".join(lines)
    if text and not text.endswith(("\n", "\r")):
        text += nl
    return text + (nl if text else "") + "[%s]" % section + nl + nl + new + nl


def picks_set(stored, category_id, difficulty, marker):
    """[RunMode] NewGamePicks with this category's pick set, the others kept in order (Data/NewGamePick.Set)."""
    keep = [p for p in (stored or "").split(";") if "=" in p and p.split("=", 1)[0] != category_id and p.split("=", 1)[0]]
    return ";".join(keep + ["%s=%s %s" % (category_id, difficulty, marker)])


def add_category(categories_text, block=CATEGORY_BLOCK, category_id=CATEGORY_ID):
    """categories.txt with the local draft category appended (unchanged when it holds that id already)."""
    text = categories_text or ""
    if re.search(r"(?m)^id\s*=\s*%s\s*$" % re.escape(category_id), text):
        return text
    nl = "\r\n" if "\r\n" in text else "\n"
    if text and not text.endswith(("\n", "\r")):
        text += nl
    return text + (nl if text else "") + block.replace("\n", nl)


def tool_cfg(cfg_text, path, shape, difficulty, site):
    """The tool side's cfg for one P12 sample: the category, its pick, uploads and fetches off, P12c's deaths."""
    t = cfg_set(cfg_text, "RunMode", "Category", CATEGORY_ID)
    picks = picks_set(cfg_value(t, "RunMode", "NewGamePicks"), CATEGORY_ID, difficulty, SITE_MARKERS[site])
    t = cfg_set(t, "RunMode", "NewGamePicks", picks)
    for section, key in (("Site", "SendRuns"), ("Site", "SendRunAttempts"),
                         ("Network", "CheckAtStartup"), ("Network", "RefreshAutomatically")):
        t = cfg_set(t, section, key, "false")
    if path == "P12c":
        t = cfg_set(t, "Deaths", "OnDeath", "ReloadSave")
        t = cfg_set(t, "Deaths", "QuickLoadOnCapture", SHAPE_CFG[shape])
    return t


def f7_hold(cfg_text):
    """Seconds F7 is held in an attempt: past [Hotkeys] holdSeconds (0.5 by default, T-0516) by half a second."""
    try:
        hold = float(cfg_value(cfg_text, "Hotkeys", "holdSeconds") or 0.5)
    except ValueError:
        hold = 0.5
    return min(max(hold, 0.0), 5.0) + 0.5


def plan(path, side, tool_start="spot", shape=None, difficulty="Normal"):
    """The steps of one sample: ("label", id) / ("menu_load",) / ("key", name) / ("hold", what) /
    ("pause_exit",) / ("wait_title",) / ("wait_load", label) / ("action", name) / ("settle", what) /
    ("walk", "in" | "out"); P12's own in p12_plan."""
    if path not in PATHS:
        raise DriveError("path must be one of %s, not %r" % (", ".join(PATHS), path))
    if side not in ("vanilla", "tool"):
        raise DriveError("side must be vanilla or tool")
    if tool_start not in ("spot", "menu"):
        raise DriveError("tool_start must be spot or menu")
    if path in P12:
        return p12_plan(path, side, shape, difficulty)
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
        self.menu = menu_points()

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

    def hover(self, xy):
        x, y = scale(xy, self.client())
        if self.si.main(["hover", "0.2", str(x), str(y)]) != 0:
            raise DriveError("the hover at (%d, %d) was not sent (focus?)" % (x, y))

    def click_now(self, xy):
        """A click with no lead-in (the cursor is on the row already: hover first); returns the time it ended."""
        x, y = scale(xy, self.client())
        if self.si.main(["click", "0", str(x), str(y)]) != 0:
            raise DriveError("the click at (%d, %d) was not sent (focus?)" % (x, y))
        return time.time()

    def tap_until(self, name, test, extra=1.5, timeout=240, every=0.05):
        """Taps a key every `every` s until test(state.txt) holds, then `extra` s more; returns the taps.
        Only while the game has focus (never into another window)."""
        scan = SCAN[name]
        end, done_at, taps, loops = time.time() + timeout, None, 0, 0
        while True:
            now = time.time()
            if done_at is None:
                if now > end:
                    raise DriveError("timed out after %d s tapping %s (state %s)" % (timeout, name, self.state()))
                if loops % 4 == 0 and test(self.state()):
                    done_at = now + extra
            elif now >= done_at:
                return taps
            if self.proc is not None and self.proc.poll() is not None:
                raise DriveError("the game exited while tapping %s" % name)
            loops += 1
            if self.si.game_focused():
                self.si.key(scan, False)
                time.sleep(0.02)
                self.si.key(scan, True)
                taps += 1
                time.sleep(max(0.0, every - 0.02))
            else:
                self.si.bring_to_front()
                time.sleep(0.2)

    # -- P12: the tool side's files (cfg, categories.txt), backed up and put back
    def tool_files(self):
        return (os.path.join(self.cfg, CFG_FILE), os.path.join(self.cfg, "ForestOverlay", "categories.txt"))

    def backup_tool_files(self):
        files = self.tool_files()
        for f in files:
            if os.path.exists(f + BACKUP) or os.path.exists(f + ABSENT):
                raise DriveError("%s has a %s / %s beside it - an earlier drive did not put it back: "
                                 "run parity-drive.py <path> --side tool --restore-config first"
                                 % (f, BACKUP, ABSENT))
        if not os.path.isfile(files[0]):
            raise DriveError("%s not found - launch ForestOverlay once first" % files[0])
        for f in files:
            if os.path.isfile(f):
                with open(f, "rb") as src, open(f + BACKUP, "wb") as dst:
                    dst.write(src.read())
            else:
                os.makedirs(os.path.dirname(f), exist_ok=True)
                with open(f + ABSENT, "w") as m:
                    m.write("parity-drive.py created the file beside this one\n")
            self.log("  backed up %s (%s)" % (os.path.basename(f), self.sha(f)))

    def restore_tool_files(self):
        """Puts back what backup_tool_files kept; returns what it did per file."""
        done = []
        for f in self.tool_files():
            if os.path.isfile(f + BACKUP):
                os.replace(f + BACKUP, f)
                done.append("%s put back (%s)" % (os.path.basename(f), self.sha(f)))
            elif os.path.isfile(f + ABSENT):
                for x in (f, f + ABSENT):
                    try:
                        os.remove(x)
                    except OSError:
                        pass
                done.append("%s removed (it was not there before)" % os.path.basename(f))
        return done

    @staticmethod
    def sha(path):
        try:
            with open(path, "rb") as f:
                return hashlib.sha256(f.read()).hexdigest()[:16]
        except OSError:
            return "absent"

    @staticmethod
    def read_text(path):
        """(text, had a BOM) of a UTF-8 file, line ends kept; ('', False) when absent."""
        try:
            with open(path, "rb") as f:
                data = f.read()
        except OSError:
            return "", False
        bom = data.startswith(b"\xef\xbb\xbf")
        return data[3 if bom else 0:].decode("utf-8"), bom

    @staticmethod
    def write_text(path, text, bom):
        with open(path, "wb") as f:
            f.write((b"\xef\xbb\xbf" if bom else b"") + text.encode("utf-8"))

    def write_tool_setup(self, path, shape, difficulty, site):
        """The cfg and categories.txt of one tool-side P12 sample (game closed)."""
        cfg, cats = self.tool_files()
        text, bom = self.read_text(cfg)
        self.write_text(cfg, tool_cfg(text, path, shape, difficulty, site), bom)
        text, bom = self.read_text(cats)
        self.write_text(cats, add_category(text), bom)

    def run_reports(self):
        d = os.path.join(self.cfg, "ForestOverlay", "run-reports")
        return set(os.listdir(d)) if os.path.isdir(d) else set()

    def move_run_reports(self, before, out):
        """Moves the run-reports written since `before` to <out>/run-reports/."""
        new = sorted(self.run_reports() - before)
        if not new or not out:
            return new
        src = os.path.join(self.cfg, "ForestOverlay", "run-reports")
        dst = os.path.join(out, "run-reports")
        os.makedirs(dst, exist_ok=True)
        for name in new:
            os.replace(os.path.join(src, name), os.path.join(dst, name))
        return new

    def sample_files(self, side, n, labels):
        """The install's sample files of sample n under these path ids (any load of the launch)."""
        d = os.path.join(self.sdir, side)
        if not os.path.isdir(d):
            return []
        ends = tuple("-%s-s%d-L" % (lab, n) for lab in labels)
        return sorted(f for f in os.listdir(d) if f.endswith(".jsonl") and re.search(r"-L\d+\.jsonl$", f)
                      and any(e in f for e in ends))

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

def start_lines(log_text):
    """(started, refused): the log's 'Run mode: new game start (F7) - ...' count and its last refusal."""
    refused = re.findall(r"Run mode: new game start \(F7\) refused - (.*)", log_text or "")
    return len(re.findall(r"Run mode: new game start \(F7\) - ", log_text or "")), (refused[-1].strip() if refused else None)


def new_game(g, label, n, args, ctx, labels):
    """Vanilla's New Game: Single Player -> New Game -> (the aim's wait) -> the difficulty, then Space
    tapped until the sample is open + 1.5 s (the cutscene takes the skip on the first frame it reads it)."""
    kind = "fresh" if not labels["clicks"] else "later"
    g.click(menu_point(g.menu, "single_player"))
    time.sleep(1.5)
    g.click(menu_point(g.menu, "new_game"))
    time.sleep(1.5)
    row = menu_point(g.menu, args.difficulty)
    g.hover(row)
    second = None
    sites = ctx.get("aim_sites")
    if sites:
        lead = ctx["aim"].lead(kind)
        aimed = aim_click_time(sites, time.time() + CLICK_S, lead)
        if aimed:
            second, at = aimed
            g.log("  aim: site %d at second %d, the click %.1f s from now (lead %.2f s, %s)"
                  % (site_for_second(second), second, at - time.time(), lead, kind))
            while time.time() < at - CLICK_S:
                time.sleep(min(0.25, max(0.005, at - CLICK_S - time.time())))
    clicked = g.click_now(row)
    labels["clicks"][label] = (clicked, kind, second)
    taps = g.tap_until("space", lambda st: sample_file_for(st, label, n))
    g.log("  New Game (%s) clicked, Space tapped %d times" % (args.difficulty, taps))


def start_f7(g, how, args, labels):
    """The tool's F7 (a tap at the title; held in an attempt, T-0516) and its log line, or why it refused."""
    before = start_lines(g.log_text())[0]
    g.key("f7", 0.1 if how == "tap" else f7_hold(g.cfg_text()))
    end = time.time() + 20
    while time.time() < end:
        started, refused = start_lines(g.log_text())
        if started > before:
            return
        if refused:
            raise DriveError("F7 did not start the new game: %s" % refused)
        time.sleep(1)
    raise DriveError("no 'Run mode: new game start (F7)' line within 20 s of F7")


def hold_control(g, label, n, seconds, heavies):
    """Waits for control in this sample, then `seconds` after it (and the control+35 heavy for the sample)."""
    g.wait_for("control in %s" % label, lambda st: sample_file_for(st, label, n) and st.get("control"), 240)
    since = time.time()
    g.wait_for("%d s after control and %d heavies" % (seconds, heavies),
               lambda st: sample_file_for(st, label, n) and st.get("control")
               and time.time() - since >= seconds and st.get("heavies", 0) >= heavies,
               seconds + 120)


def drive_sample(g, path, side, n, args, ctx=None):
    ctx = ctx or {}
    labels = {"clicks": {}}
    g.launch()
    for step in plan(path, side, args.tool_start, getattr(args, "shape", None), getattr(args, "difficulty", "Normal")):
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
            g.click(menu_point(g.menu, "single_player"))
            time.sleep(1.5)
            g.click(menu_point(g.menu, "continue"))
            time.sleep(1.5)
            g.click(slot_point(args.slot))
        elif kind == "key":
            g.key(step[1])
        elif kind == "new_game":
            new_game(g, labels["current"], n, args, ctx, labels)
        elif kind == "start_f7":
            start_f7(g, step[1], args, labels)
        elif kind == "hold_control":
            # the sample: the control+5 and control+35 heavies beside the load's two; the game before it: the time only
            if step[1] == "main":
                hold_control(g, labels["current"], n, args.control_hold, 4)
            else:
                hold_control(g, labels["current"], n, args.pre_hold, 0)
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
            g.click(menu_point(g.menu, "exit_to_menu_tool" if side == "tool" else "exit_to_menu"))
    # A fresh launch starts a new LogOutput.log: the whole file is this sample's.
    log_text = g.log_text() if side == "tool" else ""
    run_mode = run_mode_started(log_text, 0) if side == "tool" else None
    how = g.close()
    return {"path": path, "side": side, "n": n,
            "files": {k: v for k, v in labels.items() if k not in ("current", "selected", "clicks")},
            "run_mode": run_mode, "closed": how, "clicks": labels["clicks"], "log": log_text}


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


# ---------------------------------------------------------------- P12 (the new-game start)

def read_infos(folder, cache):
    """sample_info of every .jsonl in a folder, in file-name (= time) order; read once per file."""
    out = []
    if not folder or not os.path.isdir(folder):
        return out
    for name in sorted(os.listdir(folder)):
        full = os.path.join(folder, name)
        if not name.endswith(".jsonl") or not os.path.isfile(full):
            continue
        if full not in cache:
            with open(full, encoding="utf-8", errors="replace") as f:
                cache[full] = sample_info(f)
        out.append(cache[full])
    return out


def finish_p12(g, r, args, ctx, label, pick):
    """After a P12 sample's game closed: its own record read from its files, the aim's lead measured,
    the sample checked, its files moved to <out>/<side>/ or <out>/rejected/<side>/. Returns (info, problems)."""
    side = args.side
    names = g.sample_files(side, r["n"], (label, label + "_pre"))
    info = None
    for name in names:
        with open(os.path.join(g.sdir, side, name), encoding="utf-8", errors="replace") as f:
            i = sample_info(f)
        click = r["clicks"].get(i.get("path"))
        if click and i.get("plane_utc") is not None:
            clicked, kind, second = click
            lead = i["plane_utc"] - clicked
            ctx["aim"].add(kind, lead)
            g.log("  %s: click to plane %.2f s (%s)%s" % (i["path"], lead, kind, "" if second is None else
                  "; aimed at second %d (site %d), the plane began at %s (site %s)"
                  % (second, site_for_second(second), i.get("unix"), i.get("site"))))
        if i.get("path") == label:
            info = i
    probs = p12_problems(info, side, pick) if info else ["no %s sample file" % label]
    if side == "tool":
        probs += ["the log lacks /%s/" % rx for rx in log_missing(r["log"], p12_log_checks(args.path, args.shape))]
    note = formula_note(info) if info else ""
    dst = os.path.join(args.out, "rejected") if probs else args.out
    moved = move_out(g, side, names, dst)
    print("  %s: site %s, plane second %s%s%s -> %s" % (
        "REJECTED (%s)" % "; ".join(probs) if probs else "ok", info and info.get("site"), info and info.get("unix"),
        ", " + note if note else "", "" if r["closed"] == "closed" else ", game " + r["closed"],
        os.path.dirname(moved[0]) if moved else "no file moved"))
    return info, probs


def drive_p12(g, args):
    """The P12 drive (docstring, P12): vanilla aimed / covering the sites, or the tool mirroring vanilla's."""
    side, label = args.side, p12_label(args.path, args.shape, args.difficulty)
    out_side = os.path.join(args.out, side)
    cache = {}
    ctx = {"aim": Aim(args.lead_fresh, args.lead_later), "aim_sites": None}
    sites = parse_sites(args.site)
    tally = {"ok": 0, "failed": [], "in_a_row": 0}

    def one(n, pick):
        for attempt in range(args.retries + 1):
            print("%s %s sample %d%s%s" % (side, label, n, "" if pick is None else " at site %d (%s)" % (pick, SITE_MARKERS[pick]),
                                           " - try %d" % (attempt + 1) if attempt else ""))
            if side == "tool":
                g.write_tool_setup(args.path, args.shape, args.difficulty, pick)
            try:
                r = drive_sample(g, args.path, side, n, args, ctx)
            except DriveError as e:
                how = g.close()
                moved = move_out(g, side, g.sample_files(side, n, (label, label + "_pre")), os.path.join(args.out, "rejected"))
                print("  failed: %s (game %s, %d file(s) to rejected)" % (e, how, len(moved)))
                continue
            _info, probs = finish_p12(g, r, args, ctx, label, pick)
            if not probs:
                tally["ok"] += 1
                tally["in_a_row"] = 0
                return True
        tally["failed"].append(n)
        tally["in_a_row"] += 1
        if tally["in_a_row"] >= 3:
            raise DriveError("three samples in a row failed (%s) - something is wrong, not sampling on" % tally["failed"][-3:])
        return False

    if side == "vanilla":
        aimed = sites or list(range(SITES))
        n = args.start if args.start is not None else next_sample_n(read_infos(out_side, cache), label)
        cap = args.n if args.n is not None else (5 * args.cover * len(aimed) if args.cover else 1)
        for _launch in range(cap):
            if args.cover:
                counts = site_counts(read_infos(out_side, cache), label)
                need = [s for s in aimed if counts.get(s, 0) < args.cover]
                if not need:
                    print("parity-drive: every aimed site has %d %s sample(s)" % (args.cover, label))
                    break
                print("sites still short of %d: %s" % (args.cover, ", ".join("%d (%d)" % (s, counts.get(s, 0)) for s in need)))
                ctx["aim_sites"] = None if args.no_aim else need
            else:
                ctx["aim_sites"] = None if args.no_aim else (sites or None)
            one(n, None)
            n += 1
    else:
        tool_infos = read_infos(out_side, cache)
        if sites:
            if len(sites) != 1:
                raise DriveError("the tool side takes one --site (its pick), or none to mirror vanilla's samples")
            first = args.start if args.start is not None else next_sample_n(tool_infos, label)
            picks = [(first + i, sites[0]) for i in range(args.n or 1)]
        else:
            src = args.picks_from or os.path.join(args.out, "vanilla")
            picks = mirror_picks(read_infos(src, cache), tool_infos, label, args.cover)
            if args.start is not None:
                picks = [p for p in picks if p[0] >= args.start]
            if args.n is not None:
                picks = picks[:args.n]
            if not picks:
                print("parity-drive: nothing to mirror - no vanilla %s sample under %s that <out>/tool lacks" % (label, src))
                return 0
        print("the tool's picks (sample: site): %s" % ", ".join("%d: %d" % p for p in picks))
        for n, site in picks:
            one(n, site)
    print("parity-drive: %d %s sample(s) done%s" % (tally["ok"], label,
          ", failed: %s" % tally["failed"] if tally["failed"] else ""))
    return 1 if tally["failed"] else 0


def main_p12(g, args):
    """P12's checks, the tool side's set-up and its clean-up around drive_p12."""
    try:
        plan(args.path, args.side, args.tool_start, args.shape, args.difficulty)   # the shape, the difficulty
        parse_sites(args.site)
        g.menu = menu_points(args.xy)
        if args.side == "vanilla":
            for name in ("single_player", "new_game", args.difficulty, "exit_to_menu"):
                menu_point(g.menu, name)
    except DriveError as e:
        print("parity-drive: %s" % e)
        return 2
    if not args.out:
        print("parity-drive: P12 needs --out (the sites are counted there and the tool side mirrors <out>/vanilla)")
        return 2
    if args.side == "tool":
        if os.path.isfile(os.path.join(g.root, "BepInEx", "plugins", "ForestOverlay.Practice.dll")):
            print("parity-drive: ForestOverlay.Practice.dll is in plugins/ - no official run starts with the practice "
                  "file loaded (T-0474): the tool side is the run file alone, move it aside")
            return 2
        key = cfg_value(g.cfg_text(), "Hotkeys", "run.startNewGame")
        if key not in (None, "F7"):
            print("parity-drive: [Hotkeys] run.startNewGame is %s, the driver presses F7" % key)
            return 2
    backed_up = False
    before = g.run_reports() if args.side == "tool" else set()
    try:
        if args.side == "tool":
            g.backup_tool_files()
            backed_up = True
        return drive_p12(g, args)
    except (DriveError, KeyboardInterrupt) as e:
        print("parity-drive: stopped: %s - closing the game (%s)" % (e, g.close()))
        return 1
    finally:
        for name in ("path.txt", "action.txt"):
            try:
                os.remove(os.path.join(g.sdir, name))
            except OSError:
                pass
        if backed_up:
            g.close()
            for line in g.restore_tool_files():
                print("  " + line)
            moved = g.move_run_reports(before, args.out)
            print("  %d run report(s) moved to %s" % (len(moved), os.path.join(args.out, "run-reports")))


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("path", choices=PATHS)
    ap.add_argument("--side", required=True, choices=("vanilla", "tool"))
    ap.add_argument("-n", type=int, help="samples (one fresh launch each; default 1). P12: the most launches "
                                         "(--cover: 5 x what is asked; the tool's mirror: every sample left)")
    ap.add_argument("--start", type=int, help="number of the first sample (default 1; P12: the next free one)")
    ap.add_argument("--shape", choices=sorted(SHAPES), help="P12c: first = the first death counts, second = the second only")
    ap.add_argument("--difficulty", default="Normal", choices=DIFFICULTIES, help="P12: the new game's difficulty")
    ap.add_argument("--site", help="P12: crash site index(es) 0-11, e.g. 4 or 4,0 - vanilla aims its click at them, "
                                   "the tool takes one as its pick (none: it mirrors vanilla's samples)")
    ap.add_argument("--cover", type=int, help="P12: sample until every aimed site has this many samples in <out>/<side>")
    ap.add_argument("--no-aim", action="store_true", help="P12 vanilla: take the site the second gives (no wait before the click)")
    ap.add_argument("--picks-from", help="P12 tool: the vanilla samples whose sites it takes (default <out>/vanilla)")
    ap.add_argument("--lead-fresh", type=float, default=5.0, help="P12 aim: s from the click to the plane, a launch's first game")
    ap.add_argument("--lead-later", type=float, default=3.25, help="P12 aim: the same for a later game of the launch")
    ap.add_argument("--control-hold", type=int, default=40, help="P12: seconds a sample is held after control")
    ap.add_argument("--retries", type=int, default=1, help="P12: times a failed or rejected sample is driven again")
    ap.add_argument("--xy", action="append", help="a menu point for this drive, name=x,y in the 1920x1200 frame (repeatable)")
    ap.add_argument("--restore-config", action="store_true",
                    help="P12 tool: put the cfg and categories.txt back from their .parity-backup, then stop")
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

    if args.restore_config:
        g = Game(args.game_root)
        if g.running():
            print("parity-drive: The Forest is running - close it first")
            return 2
        for line in g.restore_tool_files() or ["nothing to put back (no %s file)" % BACKUP]:
            print("parity-drive: " + line)
        return 0
    if args.path not in P12:
        args.n = 1 if args.n is None else args.n
        args.start = 1 if args.start is None else args.start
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
    if args.path in P12:
        g = Game(args.game_root)
        if g.running():
            print("parity-drive: The Forest is running - close it first (each sample is a fresh launch)")
            return 2
        return main_p12(g, args)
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
