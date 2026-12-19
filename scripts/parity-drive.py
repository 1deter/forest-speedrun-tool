"""Drive T-0533's parity samples unattended: fresh launch -> the path -> close, n times.

    python scripts/parity-drive.py P1 --side vanilla -n 3 --out <dir>
    python scripts/parity-drive.py P2 --side vanilla -n 2 --out <dir>
    python scripts/parity-drive.py P1 --side tool -n 3 --preset tests/e2e/states/normal.fosave --out <dir>
    python scripts/parity-drive.py P4 --side vanilla -n 2 --out <dir>
    python scripts/parity-drive.py P5 --side tool --out <dir>      # cfg: OnDeath ReloadSave, QuickLoadSkipMenu false
    python scripts/parity-drive.py P8 --side vanilla -n 2 --slot 4 --fixture tools/ParitySampler/fixtures/cave-mouth.fosave --out <dir>
    python scripts/parity-drive.py P12a --side vanilla -n 4 --site 0,4 --out <dir>   # New Game, aimed at sites 0 / 4
    python scripts/parity-drive.py P12a --side tool --site 4 --category <id> --out <dir>  # the run file alone, F7 at the title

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

--anchor <seconds> (T-0614): the sampler's anchor.txt for the drive - a
sample's second 0 is that game time since the level load (Time.
timeSinceLevelLoad), not the frame FinishGameLoad turned true, and its
lights and heavies are timed on the game clock; both sides then read the
world at the same point of its own start. Removed when the drive ends.
--min-heavies 1 with a short --hold ends a sample after its +5 s heavy.

P12, the new-game start (round 5; tasks/notes/T-0533.md, P12). A sample is
anchored on the sampler's `control` event and held --control-hold s after it.
  P12a  a run's start, fresh launch. Vanilla: Single Player -> New Game ->
        the difficulty (--difficulty), Space tapped every 50 ms from the
        click until the sampler says loaded plus 1.5 s (the opening's skip).
        Tool (the run file alone): F7 at the title on the cfg's new-game
        category (--category) and pick.
  P12b  reset mid-run: a first start as P12a (sample "P12ba") held
        --control-hold s after control, then vanilla: Esc -> Exit to main
        menu -> New Game -> the difficulty; tool: F7 held in the attempt.
  P12c1 death -> automatic restart, the first death counts: the sampler's
        "die" once. Vanilla: --death-settle s into the capture, Esc -> Exit
        to main menu -> New Game. Tool: restarts by itself ([Deaths] OnDeath
        = ReloadSave, QuickLoadOnCapture = true).
  P12c2 the second death only (QuickLoadOnCapture = false): "die", the
        settle, "die" again. Vanilla: the game over's own title -> New Game.
        Tool: restarts by itself.
--site: vanilla draws its crash site from the Unix second the plane begins
(site_for_second); the driver waits on the difficulty list and clicks so
the plane begins on a second that draws one of the --site sites (a comma
list), using the click-to-plane time of this drive's earlier samples
(<out>/p12-drive.jsonl; --lead to force it). A miss is still a sample,
under the site it got. On the tool side --site is the pick (one site): the
driver writes [RunMode] Category / NewGamePicks and [Deaths] OnDeath (P12c:
QuickLoadOnCapture too) into the cfg once, before the drive's first launch,
and puts the cfg file back as it was when the drive ends, the game closed
(no Hard Survival: the run file starts Hard for that pick); it refuses
unless [Site] SendRuns and SendRunAttempts are off (rule 13). Each P12 sample adds a line to
<out>/p12-drive.jsonl: the site, the plane's second, whether the formula
agrees, the lead, the clocks at control; a tool sample is checked against
the run file's log (`new game start`, `attempt n started`, the reset /
restart-on-death lines) and the drive stops when a line is missing.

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
build 20229486; the New Game rows 2026-12-16 in a 1920x1080 frame, each
checked by a hover), scaled to the window's client size. --out moves each
finished sample's file out of the install into <out>/<side>/. The game
must be closed at the start; the side (parity-side.py) must match --side.
--via steam starts each sample through Steam instead of the exe (T-0615);
refused with a fixture loaded by the menu: with Steam up the game loads the
slot's Steam Cloud copy, not the fixture written into the local slot (live,
2026-12-19: the cave-mouth fixture in Slot 4, the cloud's older save loaded).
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
P12_PATHS = ("P12a", "P12b", "P12c1", "P12c2")
PATHS = ("P1", "P2", "P3", "P4", "P5", "P6", "P8") + P12_PATHS
# The tool side's [Deaths] settings each death path needs (OnDeath, QuickLoadSkipMenu).
DEATH_CFG = {"P4": ("ReloadSave", "true"), "P5": ("ReloadSave", "false")}
# P12c's [Deaths] settings on the tool side (OnDeath, QuickLoadOnCapture): c1 the first death
# counts, c2 the capture plays and the second death restarts.
P12_DEATH_CFG = {"P12c1": ("ReloadSave", "true"), "P12c2": ("ReloadSave", "false")}
SPOT_ID = "t0533-parity"
STEAM_APP_ID = "242760"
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
    # Single Player -> NEW GAME (above CONTINUE), then the difficulty list (measured 2026-12-16
    # in a 1920x1080 frame: NEW GAME y 487, rows y 492 / 533 / 574 / 615 / 657; x inside every label).
    "new_game": (240, 541),
}
DIFFICULTY = {"Normal": (150, 547), "Hard": (150, 592), "HardSurvival": (150, 638),
              "Peaceful": (150, 683), "Creative": (150, 730)}
# PlaneCrashLocations' crash site index -> its marker (src/Data/PlaneSites.cs All, the same order;
# the test reads that file): what [RunMode] NewGamePicks names.
SITE_MARKERS = ("planecrashPos1", "planecrashPos10", "planecrashPos11", "planecrashPos12", "planecrashPos14",
                "planecrashPos2", "planecrashPos3", "planecrashPos4", "planecrashPos5", "planecrashPos7",
                "planecrashPos8", "planecrashPos9")
# Seconds from the difficulty click (the call's start) to the plane's first frame, before this
# drive has measured its own (2026-12-16: 4.9 on a fresh launch, 4.5 on a later game of the process).
LEAD = {"fresh": 4.9, "later": 4.5}
DRIVE_LOG = "p12-drive.jsonl"
SLOT_X = {1: 256, 2: 590, 3: 930, 4: 1274, 5: 1620}
SLOT_Y = 740
SCAN = {"esc": 0x01, "f7": 0x41, "w": 0x11, "s": 0x1F, "e": 0x12, "space": 0x39}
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


def parse_sites(text):
    """--site's comma list as a sorted tuple of site indexes ("0,4" -> (0, 4))."""
    out = set()
    for part in str(text).split(","):
        part = part.strip()
        if not part.isdigit() or not 0 <= int(part) < SITES:
            raise DriveError("--site is a comma list of sites 0-%d, not %r" % (SITES - 1, text))
        out.add(int(part))
    return tuple(sorted(out))


def pick_aim(sites, earliest, horizon=120):
    """The second to aim the plane at: one in [earliest, earliest + horizon) that draws a wanted
    site, preferring a second whose neighbours draw wanted sites too (a plane half a second early
    or late is then still wanted), then the earliest. None when no second in the window draws one
    (one site: 40 s without it happens once in 30 starts - live 2026-12-17 - so the window is 120 s)."""
    wanted = set(sites)
    best = None
    for s in range(int(earliest), int(earliest) + horizon):
        if site_for_second(s) not in wanted:
            continue
        score = (site_for_second(s - 1) in wanted) + (site_for_second(s + 1) in wanted)
        if best is None or score > best[0]:
            best = (score, s)
    return None if best is None else best[1]


def median(values):
    v = sorted(values)
    if not v:
        return None
    m = len(v) // 2
    return v[m] if len(v) % 2 else (v[m - 1] + v[m]) / 2.0


def lead_from_log(lines, kind, last=5):
    """The click-to-plane seconds to aim with: the median of the last `last` measured leads of
    this kind ("fresh" / "later") in the drive log's lines (JSON, one a sample), else LEAD's."""
    seen = []
    for line in lines:
        try:
            r = json.loads(line)
        except ValueError:
            continue
        if r.get("kind") == kind and r.get("side") == "vanilla" and isinstance(r.get("lead"), (int, float)):
            seen.append(float(r["lead"]))
    m = median(seen[-last:])
    return LEAD[kind] if m is None else m


def p12_label(path, difficulty="Normal"):
    """The sample's path id: the path, with the difficulty when it is not Normal (its own compare group)."""
    return path if difficulty == "Normal" else path + difficulty


def p12_events(lines):
    """The sampler's planecrash / control events of one sample file's lines: {"site", "unix",
    "plane_utc", "tsl", "time_of_day", "since_plane"} (the keys read; the site at control wins)."""
    out = {}
    for line in lines:
        if '"event"' not in line or ("planecrash" not in line and '"control"' not in line):
            continue
        try:
            r = json.loads(line)
        except ValueError:
            continue
        if r.get("type") != "event" or r.get("what") not in ("planecrash", "control"):
            continue
        kv = dict(p.split("=", 1) for p in (r.get("detail") or "").split() if "=" in p)
        if r["what"] == "planecrash" and "unix" not in out:
            if kv.get("unix", "").isdigit():
                out["unix"] = int(kv["unix"])
            if "utc" in kv:
                out["plane_utc"] = kv["utc"]
            if kv.get("site", "").isdigit():
                out.setdefault("site", int(kv["site"]))
        elif r["what"] == "control" and "tsl" not in out:
            if kv.get("site", "").isdigit():
                out["site"] = int(kv["site"])
            for k in ("tsl", "time_of_day", "since_plane"):
                try:
                    out[k] = float(kv[k])
                except (KeyError, ValueError):
                    pass
    return out


def utc_seconds(iso):
    """The sampler's "o" UTC stamp (2026-12-16T21:02:46.5483647Z) as Unix seconds (float)."""
    import calendar
    m = re.match(r"(\d{4})-(\d\d)-(\d\d)T(\d\d):(\d\d):(\d\d)(\.\d+)?Z$", iso or "")
    if not m:
        return None
    whole = calendar.timegm(tuple(int(x) for x in m.groups()[:6]) + (0, 0, 0))
    return whole + float(m.group(7) or 0)


def set_cfg_values(cfg_text, values):
    """A BepInEx cfg with `values` ({(section, key): value}) written: an existing `key = ...` line
    of the section is replaced in place, a missing key goes under the section's header, a missing
    section to the end. Everything else (comments, order, line endings) is kept."""
    nl = "\r\n" if "\r\n" in cfg_text else "\n"
    lines = cfg_text.split(nl)
    todo = dict(values)
    header = {}
    cur = None
    for i, line in enumerate(lines):
        t = line.strip()
        if t.startswith("[") and t.endswith("]"):
            cur = t[1:-1]
            header[cur] = i
        elif cur is not None and "=" in t and not t.startswith("#"):
            k = t.split("=", 1)[0].strip()
            if (cur, k) in todo:
                lines[i] = "%s = %s" % (k, todo.pop((cur, k)))
    for (section, key), value in sorted(todo.items(), key=lambda kv: -header.get(kv[0][0], -1)):
        new = "%s = %s" % (key, value)
        if section in header:
            lines.insert(header[section] + 1, new)
        else:
            if lines and lines[-1] == "":
                lines.pop()
            lines += ["", "[%s]" % section, new, ""]
            header[section] = len(lines) - 3
    return nl.join(lines)


def p12_cfg(path, category, difficulty, site):
    """The cfg lines the tool side's P12 start needs: the category, its pick, P12c's death settings."""
    if not category:
        raise DriveError("tool P12 needs --category <id> (a `start = newgame` category in the install's categories)")
    if site is None or not 0 <= site < SITES:
        raise DriveError("tool P12 needs --site <one site 0-%d> (the pick)" % (SITES - 1))
    if difficulty == "HardSurvival":
        # RunsBoard.StripDifficulty: a stored Hard Survival pick reads as Hard (live 2026-12-16: GameSetup.Difficulty Hard)
        raise DriveError("the run file starts no Hard Survival game (a Hard Survival pick starts Hard) - no tool side for it")
    values = {("RunMode", "Category"): category,
              ("RunMode", "NewGamePicks"): "%s=%s %s" % (category, difficulty, SITE_MARKERS[site])}
    if path in P12_DEATH_CFG:
        values[("Deaths", "OnDeath")], values[("Deaths", "QuickLoadOnCapture")] = P12_DEATH_CFG[path]
    else:
        values[("Deaths", "OnDeath")] = "GameDeath"   # the default: P12a / P12b the same whatever ran before
    return values


def p12_log_checks(log_text, path):
    """What the run file's log must hold after a tool P12 sample: {check: found}."""
    def has(pattern):
        return re.search(pattern, log_text) is not None
    checks = {"new game start (F7)": has(r"Run mode: new game start \(F7\)"),
              "attempt 1 started": has(r"Run mode: attempt 1 started")}
    if path == "P12b":
        checks["attempt 1 ended - reset"] = has(r"Run mode: attempt 1 ended - reset")
        checks["attempt 2 started"] = has(r"Run mode: attempt 2 started")
    if path in P12_DEATH_CFG:
        checks["restart on death"] = has(r"Run mode: restart on death")
        checks["new game start (death)"] = has(r"Run mode: new game start \(death\)")
        checks["attempt 2 started"] = has(r"Run mode: attempt 2 started")
    return checks


def plan_p12(path, side, label):
    """P12's steps: ("new_game", "fresh" | "later") is the vanilla menu start with its aim and Space
    taps, ("key", "f7") / ("key_hold", "f7") the tool's; ("wait_control",) then ("hold", "control")."""
    first = [("new_game", "fresh")] if side == "vanilla" else [("key", "f7")]
    game = [("wait_control",), ("hold", "control")]
    if path == "P12a":
        return [("label", label), ("wait_title",)] + first + [("wait_load", label)] + game
    pre = label + "a"
    steps = [("label", pre), ("wait_title",)] + first + [("wait_load", pre)] + game + [("label", label)]
    again = [("wait_title",), ("new_game", "later")]
    if path == "P12b":
        # F7 is held: past 30 s into an attempt a tap does nothing (hold to restart, T-0516)
        steps += [("pause_exit",)] + again if side == "vanilla" else [("key_hold", "f7")]
    elif path == "P12c1":
        steps += [("action", "die")]
        steps += [("settle", "death"), ("pause_exit",)] + again if side == "vanilla" else []
    elif path == "P12c2":
        steps += [("action", "die"), ("settle", "death"), ("action", "die")]
        steps += again if side == "vanilla" else []
    return steps + [("wait_load", label)] + game


def plan(path, side, tool_start="spot", label=None):
    """The steps of one sample: ("label", id) / ("menu_load",) / ("key", name) / ("hold", what) /
    ("pause_exit",) / ("wait_title",) / ("wait_load", label) / ("action", name) / ("settle", what) /
    ("walk", "in" | "out"); P12's own in plan_p12."""
    if path not in PATHS:
        raise DriveError("path must be one of %s, not %r" % (", ".join(PATHS), path))
    if side not in ("vanilla", "tool"):
        raise DriveError("side must be vanilla or tool")
    if path in P12_PATHS:
        return plan_p12(path, side, label or path)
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


def via_problem(via, by_menu, fixture):
    """Why this launch cannot load the sample's save, or None. Through Steam the game takes a
    slot's Steam Cloud copy over the local file (CoopSteamCloud), so a fixture written into the
    local slot is never the save that loads."""
    if via == "steam" and by_menu and fixture:
        return ("--via steam loads the slot's Steam Cloud copy, not the fixture written into the slot - "
                "use --via exe (SteamAPI down: the local file loads)")
    return None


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


def anchor_text(seconds):
    """anchor.txt for the sampler: one number, seconds of game time since the level load."""
    if seconds is None:
        return None
    if not (0 <= seconds < 60):
        raise DriveError("--anchor is seconds of game time since the level load (0-60), not %r" % seconds)
    return "%.4f\n" % seconds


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
    def __init__(self, root, log=print, via="exe"):
        self.root = root
        self.via = via
        self.log = log
        self.cfg = os.path.join(root, "BepInEx", "config")
        self.sdir = os.path.join(self.cfg, "ParitySampler")
        self._si = None
        self._launcher = None
        self.proc = None

    # loaded on first use: sendinput needs Windows, the cfg helpers (and their tests on CI) do not
    @property
    def si(self):
        if self._si is None:
            self._si = _load("sendinput", "sendinput.py")
        return self._si

    @property
    def launcher(self):
        if self._launcher is None:
            self._launcher = _load("launch_with_args", "launch-with-args.py")
        return self._launcher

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

    def write_anchor(self, text):
        """The sampler's anchor.txt (None removes it): read at each load."""
        path = os.path.join(self.sdir, "anchor.txt")
        if text is None:
            try:
                os.remove(path)
            except OSError:
                pass
            return
        os.makedirs(self.sdir, exist_ok=True)
        with open(path, "w", encoding="utf-8") as f:
            f.write(text)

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

    def write_cfg(self, values):
        """Writes `values` ({(section, key): value}) into ForestOverlay's cfg (BOM and line endings kept)."""
        path = os.path.join(self.cfg, "com.deter.forestoverlay.cfg")
        with open(path, "rb") as f:
            raw = f.read()
        bom = raw.startswith(b"\xef\xbb\xbf")
        text = set_cfg_values(raw.decode("utf-8-sig"), values)
        with open(path, "wb") as f:
            f.write((b"\xef\xbb\xbf" if bom else b"") + text.encode("utf-8"))

    def cfg_raw(self):
        """The cfg file's bytes (None when there is none) - what restore_cfg puts back."""
        try:
            with open(os.path.join(self.cfg, "com.deter.forestoverlay.cfg"), "rb") as f:
                return f.read()
        except OSError:
            return None

    def restore_cfg(self, raw):
        """Puts the cfg file back byte for byte (the game closed: the plugin rewrites it while it runs)."""
        if raw is None:
            return False
        with open(os.path.join(self.cfg, "com.deter.forestoverlay.cfg"), "wb") as f:
            f.write(raw)
        return True

    def sample_lines(self, side, name):
        try:
            with open(os.path.join(self.sdir, side, name), encoding="utf-8") as f:
                return f.readlines()
        except OSError:
            return []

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

    def pid(self):
        """The running TheForest.exe's process id, or None."""
        r = subprocess.run(["tasklist", "/FI", "IMAGENAME eq TheForest.exe", "/NH", "/FO", "CSV"],
                           capture_output=True, text=True)
        for line in r.stdout.splitlines():
            parts = [p.strip('"') for p in line.split('","')]
            if len(parts) > 1 and parts[0].lower() == "theforest.exe" and parts[1].isdigit():
                return int(parts[1])
        return None

    def launch_by_steam(self):
        """--via steam: Steam starts the game (steam://rungameid, as the bridge MCP's `game launch`),
        so Steam knows it runs and SteamAPI is up; the launcher's Play pressed as for the exe."""
        self.proc = None   # not our child: the waits cannot see it exit, they time out instead
        os.startfile("steam://rungameid/" + STEAM_APP_ID)
        end = time.time() + 120
        while time.time() < end:
            time.sleep(0.4)
            pid = self.pid()
            if pid is not None and self.launcher.click_play(pid):
                self.log("  launched by Steam (pid %d), Play pressed" % pid)
                return
        raise DriveError("no launcher Play button within 120 s of the Steam launch (a Steam dialog?)")

    def launch(self):
        try:
            os.remove(os.path.join(self.sdir, "state.txt"))
        except OSError:
            pass
        if self.via == "steam":
            self.launch_by_steam()
            return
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
                if self.via == "steam":
                    time.sleep(3)   # Steam notices the exit before the next launch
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

    def tap_until_loaded(self, extra=1.5, timeout=90):
        """Space tapped every 50 ms until the sampler says a sample is open, plus `extra` s (the
        opening's skip: taken on the first frame the cutscene reads it). Only while the game has
        focus - a tap never goes to another window."""
        end = time.time() + timeout
        loaded_at = None
        taps = 0
        while time.time() < end:
            if not self.si.game_focused():
                raise DriveError("the game lost focus during the Space taps")
            self.si.key(SCAN["space"], False)
            time.sleep(0.02)
            self.si.key(SCAN["space"], True)
            time.sleep(0.03)
            taps += 1
            if taps % 5 == 0:
                if loaded_at is None and self.state().get("loaded"):
                    loaded_at = time.time()
                if loaded_at is not None and time.time() - loaded_at >= extra:
                    return taps
                if self.proc is not None and self.proc.poll() is not None:
                    raise DriveError("the game exited during the Space taps")
        raise DriveError("no load within %d s of the New Game click (state %s)" % (timeout, self.state()))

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

def game_kind(games_done):
    """The drive log's kind of a launch's next game: "fresh" for its first, "later" for any after it
    (a reset's, and the one the tool starts by itself after a death)."""
    return "later" if games_done else "fresh"


def aim_and_click(g, args, kind, info):
    """The vanilla New Game start: Single Player -> New Game, the wait for a second that draws a
    wanted site (--site), the difficulty click, the Space taps. Fills info (the click, the aim)."""
    g.click(MENU["single_player"])
    time.sleep(1.5)
    g.click(MENU["new_game"])
    time.sleep(1.5)
    info["kind"] = kind
    if args.sites:
        lead = args.lead if args.lead is not None else lead_from_log(drive_log_lines(args.out), kind)
        target = pick_aim(args.sites, time.time() + lead + 0.6)
        if target is None:
            raise DriveError("no second in the next 120 s draws a site of %s" % (args.sites,))
        info.update({"aim_unix": target, "aim_site": site_for_second(target), "aim_lead": round(lead, 3)})
        while time.time() < target - lead:
            time.sleep(min(0.5, max(0.0, target - lead - time.time())))
    info["click"] = time.time()
    g.click(DIFFICULTY[args.difficulty])
    info["taps"] = g.tap_until_loaded()


def drive_log_lines(out):
    try:
        with open(os.path.join(out, DRIVE_LOG), encoding="utf-8") as f:
            return f.readlines()
    except (OSError, TypeError):
        return []


def p12_record(g, path, side, n, label, file, info, args):
    """One line of <out>/p12-drive.jsonl for a P12 game: its site, second, lead and clocks."""
    ev = p12_events(g.sample_lines(side, file or ""))
    rec = {"path": path, "side": side, "n": n, "label": label, "file": file, "difficulty": args.difficulty}
    rec.update(ev)
    rec.update({k: info[k] for k in ("kind", "aim_unix", "aim_site", "aim_lead", "taps") if k in info})
    if "unix" in ev and side == "vanilla":   # the tool's site is the pick, not the second's
        rec["formula_site"] = site_for_second(ev["unix"])
    plane = utc_seconds(ev.get("plane_utc"))
    if plane is not None and "click" in info:
        rec["lead"] = round(plane - info["click"], 3)
    if "aim_site" in info:
        rec["hit"] = ev.get("site") in args.sites
    if side == "tool":
        rec["pick"] = args.sites[0] if args.sites else None
        rec["hit"] = ev.get("site") == rec["pick"]
    return rec


def drive_sample(g, path, side, n, args):
    labels = {}
    p12 = path in P12_PATHS
    records = []
    info = {}
    control_at = {}
    g.launch()
    for step in plan(path, side, args.tool_start, p12_label(path, args.difficulty) if p12 else None):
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
        elif kind == "new_game":
            info = {}
            aim_and_click(g, args, step[1], info)
        elif kind == "key":
            info = {"kind": game_kind(len(records))}
            g.key(step[1])
        elif kind == "key_hold":
            info = {"kind": game_kind(len(records))}
            g.key(step[1], 0.8)
        elif kind == "wait_load":
            s = g.wait_for("the %s load" % step[1], lambda st, lab=step[1]: sample_file_for(st, lab, n), 240)
            labels[step[1]] = s.get("file")
            g.log("  %s loaded: %s" % (step[1], s.get("file")))
        elif kind == "wait_control":
            lab = labels["current"]
            g.wait_for("control in %s" % lab, lambda st, lab=lab: sample_file_for(st, lab, n) and st.get("control"), 120)
            control_at[lab] = time.time()
            rec = p12_record(g, path, side, n, lab, labels.get(lab), info, args)
            records.append(rec)
            info = {"kind": game_kind(len(records))}   # a game with no start step of its own (the tool's, after a death)
            g.log("  %s control: site %s (formula %s), second %s, lead %s, tsl %s, time of day %s%s" % (
                lab, rec.get("site"), rec.get("formula_site"), rec.get("unix"), rec.get("lead"), rec.get("tsl"),
                rec.get("time_of_day"), "" if "hit" not in rec else ", aim %s" % ("hit" if rec["hit"] else "MISSED")))
        elif kind == "action":
            g.write_action(step[1])
            g.log("  action %s asked" % step[1])
        elif kind == "settle":
            time.sleep({"death": args.death_settle, "cave": args.cave_settle, "inside": args.inside}[step[1]])
        elif kind == "walk":
            g.walk(step[1])
        elif kind == "hold" and step[1] == "control":
            # control + 35's heavy is the 4th of a P12 sample (load+5, load+35, control+5, control+35)
            since = control_at[labels["current"]]
            g.wait_for("%d s after control and 4 heavies" % args.control_hold,
                       lambda st: st.get("loaded") and time.time() - since >= args.control_hold and st.get("heavies", 0) >= 4,
                       args.control_hold + 120)
        elif kind == "hold":
            hold = {"main": args.hold, "pre": args.pre_hold, "idle": args.idle}[step[1]]
            g.wait_for("since_load >= %d s and %d heavies" % (hold, args.min_heavies),
                       lambda st: st.get("loaded") and st.get("since_load", 0) >= hold
                       and st.get("heavies", 0) >= args.min_heavies,
                       hold + 120)
        elif kind == "pause_exit":
            g.key("esc")
            time.sleep(1.5)
            g.click(MENU["exit_to_menu_tool" if side == "tool" else "exit_to_menu"])
    # A fresh launch starts a new LogOutput.log: the whole file is this sample's.
    run_mode = run_mode_started(g.log_text(), 0) if side == "tool" else None
    checks = p12_log_checks(g.log_text(), path) if side == "tool" and p12 else {}
    how = g.close()
    return {"path": path, "side": side, "n": n, "files": {k: v for k, v in labels.items() if k not in ("current", "selected")},
            "run_mode": run_mode, "closed": how, "p12": records, "checks": checks}


def write_drive_log(out, records, checks):
    if not out or not records:
        return
    os.makedirs(out, exist_ok=True)
    with open(os.path.join(out, DRIVE_LOG), "a", encoding="utf-8") as f:
        for r in records:
            r = dict(r)
            if checks:
                r["checks"] = checks
            f.write(json.dumps(r, sort_keys=True) + "\n")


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
    ap.add_argument("--site", help="P12: vanilla - aim the plane at one of these sites (comma list, 0-11); "
                                   "tool - the pick (one site)")
    ap.add_argument("--difficulty", default="Normal", choices=("Normal", "Hard", "HardSurvival"),
                    help="P12: the new game's difficulty")
    ap.add_argument("--category", help="P12 tool side: the `start = newgame` category id written to [RunMode] Category")
    ap.add_argument("--lead", type=float, help="P12 vanilla: seconds from the difficulty click to the plane "
                                               "(default: this drive's own, from <out>/p12-drive.jsonl)")
    ap.add_argument("--control-hold", type=int, default=40, help="P12: seconds a game is held after control")
    ap.add_argument("--anchor", type=float, help="the sampler's anchor: a sample's second 0 is this game time since "
                                                 "the level load, not FinishGameLoad (T-0614)")
    ap.add_argument("--min-heavies", type=int, default=2, help="heavies a held sample must have written (2: +5 and +35 s)")
    ap.add_argument("--via", default="exe", choices=("exe", "steam"),
                    help="how a sample's game starts: TheForest.exe directly (rounds 2-6: SteamAPI stays down) "
                         "or through Steam (steam://rungameid - Steam knows the game runs; T-0615)")
    ap.add_argument("--out", help="move each sample's files here (<out>/<side>/)")
    ap.add_argument("--game-root", default=os.environ.get("FOREST_ROOT") or DEFAULT_GAME)
    args = ap.parse_args(argv)

    p12 = args.path in P12_PATHS
    try:
        args.sites = parse_sites(args.site) if args.site else ()
        anchor = anchor_text(args.anchor)
        if p12 and args.side == "tool":
            args.tool_start = "menu"   # the run file alone: no run spot, no bridge
            if len(args.sites) != 1:
                raise DriveError("tool P12 needs --site <one site 0-%d> (the pick)" % (SITES - 1))
            p12_values = p12_cfg(args.path, args.category, args.difficulty, args.sites[0])
    except DriveError as e:
        print("parity-drive: %s" % e)
        return 2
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
    problem = via_problem(args.via, by_menu, args.fixture)
    if problem:
        print("parity-drive: %s" % problem)
        return 2
    g = Game(args.game_root, via=args.via)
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
    cfg_before = None
    if p12 and args.side == "tool":
        sends = [k for k in ("SendRuns", "SendRunAttempts") if cfg_value(g.cfg_text(), "Site", k) != "false"]
        if sends:
            print("parity-drive: tool P12 starts run mode attempts - turn [Site] %s off first (rule 13)" % " and ".join(sends))
            return 2
        cfg_before = g.cfg_raw()
        g.write_cfg(p12_values)
        print("  cfg: %s" % ", ".join("[%s] %s = %s" % (k[0], k[1], v) for k, v in sorted(p12_values.items())))
    results = []
    installed = []   # the spot this drive installed (a refusal installs nothing - and removes nothing)
    g.write_anchor(anchor)   # None: an anchor.txt left by an earlier drive goes too
    if anchor:
        print("  anchor: second 0 = %s s of game time since the level load" % anchor.strip())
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
            write_drive_log(args.out, r["p12"], r["checks"])
            print("  done: %s" % json.dumps({k: r[k] for k in ("files", "run_mode", "closed")}))
            missing = [k for k, ok in sorted(r["checks"].items()) if not ok]
            if missing:
                raise DriveError("the run file's log has no %s" % ", ".join("'%s'" % m for m in missing))
    except (DriveError, KeyboardInterrupt) as e:
        print("parity-drive: stopped: %s - closing the game (%s)" % (e, g.close()))
        return 1
    finally:
        for name in ("path.txt", "action.txt", "anchor.txt"):
            try:
                os.remove(os.path.join(g.sdir, name))
            except OSError:
                pass
        if installed:
            g.close()
            g.remove_spot()
        if cfg_before is not None:
            if g.running():
                g.close()
            g.restore_cfg(cfg_before)
            print("  cfg: put back as it was")
    print("parity-drive: %d sample(s) done" % len(results))
    return 0


if __name__ == "__main__":
    sys.exit(main())
