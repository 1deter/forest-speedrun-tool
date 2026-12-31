#!/usr/bin/env python3
"""Plays a round of the test plan (tasks/notes/final-test-plan.md) with one command (T-2201).

    python scripts/play-round.py 5                 # deploy, start, load, play, put everything back, close
    python scripts/play-round.py 5 --alone         # its real-input and timed steps (no other game may run)
    python scripts/play-round.py 5 --only 3 7      # some steps
    python scripts/play-round.py 5 --main          # in the main install: without --main only a test copy is played
    python scripts/play-round.py 5 --list          # the steps and the tasks they close, no game needed
    python scripts/play-round.py 5 --by tester-2 --wait 1800    # the game lock's holder; wait for it

A round is a file in tests/rounds/ (`05_clock_start.py`): NAME, FILES ("both" or "run": what is deployed),
and STEPS, a list of (id, what it is, its tasks, function, alone). A step gets a Round and says each thing to be
seen with one of:

    r.read(what, want, value, holds)   # pass / FAIL by a value read from the game; None = NOT READ
    r.look(what, picture, ...)         # for eyes: names the picture, never a verdict
    r.by_hand(what)                    # a part no script plays

There is no way to say pass without a value: a step that stops says NOT READ with the reason, and its tasks
stay open. A step that can guard the feature for good is a journey of the e2e suite (tests/e2e/), played here by
r.journey(name).

More a round may hold: START = "title" (its steps begin at the title screen, no save is loaded), PRACTICE = the ids
of the steps that need the practice file though FILES is "run" (played last, the game deployed and started again),
SITE and BOARDS = a local website of its own (scripts/round_site.py; r.site); the overlay's folder and config then
come back whole, so a round that changes files has one, with SITE = {} if it needs no category. tests/rounds/<name>.py without a
number is a helper of several rounds: r.shared(name).

The screen gets one line per thing seen, then the tasks. Everything else (each bridge call and its reply) is in
tests/e2e/reports/round05-<time>/log.txt, the pictures on sheet1.jpg ... beside it. Evidence is recorded by the
tester who read the result, not by this script. A result is kept while the installed plugin is from the same sources, so --alone and
--only add to what was played before.

The game, its locks and the clean-up are the e2e suite's (scripts/e2e.py): slot backup, uploads off, config
compared. The save must be the test save: the slot in the saves folder 0 (title screen: ANONYMOUS).
Exit code: 0 nothing failed, 1 a FAIL, a stopped step or something not put back, 2 could not start.
"""

import argparse
import contextlib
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
import traceback
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import e2e  # noqa: E402
import round_site  # noqa: E402
import unity_prefs  # noqa: E402

ROUNDS = e2e.ROOT / "tests" / "rounds"
PASS, FAIL, LOOK, NOT_READ, BY_HAND = "pass", "FAIL", "look", "NOT READ", "by hand"
TILE = (640, 400)      # a picture on the sheet, at the most
PER_SHEET = 12
FLUSH = 2.5             # seconds: longer than the log listener's own


class NotRead(Exception):
    """The step can't go on: nothing is said about the game, its tasks stay open."""


class LoggedGame(e2e.Game):
    """Every bridge call and its reply go to the log file (stdout is the log while a round plays)."""

    def call(self, tool, args=None, timeout=900):
        print("\n[%s] %s %s" % (datetime.datetime.now().strftime("%H:%M:%S"), tool, json.dumps(args or {})), flush=True)
        try:
            text = super().call(tool, args, timeout)
        except Exception as e:
            print("  ! %s" % e, flush=True)
            raise
        print("  " + text.replace("\n", "\n  "), flush=True)
        return text


class Round:
    """What a step works with. `g` the game, `log` its log, `folder` where this run's files go."""

    def __init__(self, game, log, folder, say, number):
        self.g, self.log, self.folder, self.say, self.number = game, log, folder, say, number
        self.lines, self.step, self._undo, self.site, self.launched = [], None, [], None, False
        self._cheats = {}   # what this step asked of the game's cheat flags

    # --- what a step says --------------------------------------------------

    def _next(self):
        """The id of the step's next line: 1a, 1b ..."""
        n = 1 + sum(1 for l in self.lines if l["step"] == self.step)
        return "%s%s" % (self.step, chr(96 + n) if n <= 26 else "-%d" % n)

    def _line(self, status, what, want="", read="", shots=()):
        line = {"id": self._next(), "step": self.step, "status": status,
                "what": what, "want": want, "read": read, "shots": [list(s) for s in shots]}
        self.lines.append(line)
        self.say(show(line))
        print("== " + show(line), flush=True)
        return line

    def read(self, what, want, value, holds):
        """`value` as read from the game, `holds(value)` whether it is as it should be. No value: NOT READ."""
        if value is None or value == "":
            return self._line(NOT_READ, what, want, "nothing came back")
        try:
            good = bool(holds(value))
        except (TypeError, ValueError, IndexError, KeyError) as e:
            return self._line(NOT_READ, what, want, "%s (%s)" % (short(value), e))
        return self._line(PASS if good else FAIL, what, want, short(value))

    def look(self, what, *shots, crop=None):
        """`shots`: names given to shot(); `crop` = (left, top, right, bottom) as parts of the picture."""
        missing = [s for s in shots if not (self.folder / (s + ".png")).exists()]
        if missing or not shots:
            return self._line(NOT_READ, what, "a picture", "no picture %s" % ", ".join(missing))
        # Kept under the line's own name: a later step may take a picture of the same name.
        own = ["%s-%s" % (self._next(), s) for s in shots]
        for s, to in zip(shots, own):
            shutil.copyfile(str(self.folder / (s + ".png")), str(self.folder / (to + ".png")))
        return self._line(LOOK, what, shots=[(s, crop) for s in own])

    def by_hand(self, what, *only):
        """What the script can't show. `only`: the tasks that wait for it; none named = every task of the step."""
        line = self._line(BY_HAND, what)
        line["only"] = list(only)
        return line

    def stop(self, why):
        raise NotRead(why)

    # --- helpers -------------------------------------------------------------

    def shot(self, name):
        """A picture of the game as it stands, kept as <name>.png in the round's folder."""
        self.shot_after(name)
        return name

    def shot_after(self, name, *lines):
        """The same with bridge lines played just before it, in one go; gives back their answers."""
        full = "%sr%s-%s" % (e2e.PREFIX, self.number, name)
        source = e2e.BRIDGE / (full + ".png")
        e2e.remove([source])
        blocks = self.g.run(*lines, "shot " + full)
        for _ in range(40):
            if source.exists() and source.stat().st_size > 0:
                break
            time.sleep(0.25)
        else:
            self.stop("the picture %s was not written" % name)
        time.sleep(0.2)
        shutil.move(str(source), str(self.folder / (name + ".png")))
        return blocks[:-1]

    def pair(self, one, two, gap):
        """Two pictures `gap` seconds apart by the game's own waits (each picture takes 1 s of it)."""
        names = ["%sr%s-%s" % (e2e.PREFIX, self.number, n) for n in (one, two)]
        sources = [e2e.BRIDGE / (n + ".png") for n in names]
        e2e.remove(sources)
        self.g.run("shot " + names[0], "wait %.2f" % (gap - 1), "shot " + names[1])
        for name, source in zip((one, two), sources):
            self.until("the picture " + name, lambda: source.exists() and source.stat().st_size > 0)
            time.sleep(0.2)
            shutil.move(str(source), str(self.folder / (name + ".png")))

    def undo(self, *lines):
        """Bridge lines played when the step ends, whatever happens in it (the last one first)."""
        self._undo.append(lines)

    def set(self, module, field, value):
        """Sets a field of an overlay module and puts the value found back when the step ends."""
        path = "%s.%s" % (self.g.mod(module), field)
        old = self.g.get(e2e.PLUGIN, path)
        if old == "" and not any(re.search(r' = ""(\s|$)', l) for l in self.g.run("get %s %s" % (e2e.PLUGIN, e2e.quote(path)))[0].lines):   # an empty text is a value (I-1306)
            self.stop("%s %s could not be read, so it is not changed" % (module, field))
        self.undo("set %s %s %s" % (e2e.PLUGIN, path, plain(old)))
        self.g.run("set %s %s %s" % (e2e.PLUGIN, path, plain(value)))

    def option(self, name, value):
        """A declared setting by its id (the bridge's `setting`), its first value back when the step ends."""
        back = ("setting %s restore" % name,)
        if self.g.run("setting " + name)[0].error:
            self.stop("no setting " + name)
        self.g.run("setting %s %s" % (name, value), "wait 0.3")
        if back not in self._undo:
            self._undo.append(back)

    def cheats(self, **values):
        """The game's own cheat flags for this step: GodMode, NoEnemies, InfiniteEnergy. A load from the title screen
        takes them back; context() sets them again after it."""
        for name, on in sorted(values.items()):
            old = self.g.get("static:Cheats", name)
            self.undo("set static:Cheats %s %s" % (name, old.lower()))
            self.g.run("set static:Cheats %s %s" % (name, str(bool(on)).lower()))
            self._cheats[name] = bool(on)

    def _cheats_again(self):
        if self._cheats:
            self.g.run(*["set static:Cheats %s %s" % (name, str(on).lower()) for name, on in sorted(self._cheats.items())])

    def window(self, width, height, full=False):
        """The game's window at this size; the size found comes back when the step ends."""
        now = [self.g.get("static:UnityEngine.Screen", n) for n in ("width", "height", "fullScreen")]
        size = "call static:UnityEngine.Screen SetResolution %s %s %s"
        if [str(width), str(height), str(bool(full))] == now:
            return
        self.undo(size % (now[0], now[1], now[2].lower()), "wait 2")
        self.g.run(size % (width, height, str(bool(full)).lower()), "wait 2")
        got = [self.g.get("static:UnityEngine.Screen", n) for n in ("width", "height")]
        if got != [str(width), str(height)]:
            self.stop("the window is %s, not %dx%d" % ("x".join(got), width, height))

    def real(self, *args):
        """Real mouse or keys (scripts/sendinput.py). ALONE steps only: it takes the focus."""
        if not self.alone:
            self.stop("real input outside the --alone block")
        r = subprocess.run([sys.executable, str(e2e.ROOT / "scripts" / "sendinput.py")] + [str(a) for a in args],
                           capture_output=True, text=True, cwd=str(e2e.ROOT))
        print("[sendinput %s] %s%s" % (" ".join(map(str, args)), r.stdout, r.stderr), flush=True)
        if r.returncode != 0:
            self.stop("the input was not sent: " + (r.stdout + r.stderr).strip()[-160:])

    def flush(self):
        """BepInEx writes the log about every 2 s: what the game said by now is in the file after this. Prefer a
        value read over the bridge; the log is for what only it says, between two of these."""
        time.sleep(FLUSH)

    def mark(self):
        self.flush()
        return self.log.mark()

    def said(self, mark):
        """The log since mark(), whole up to now."""
        self.flush()
        return self.log.since(mark)

    def until(self, what, get, seconds=10):
        """Asks until get() is true; stops the step after the time."""
        end = time.time() + seconds
        while not get():
            if time.time() > end:
                self.stop("%s: not within %d s" % (what, seconds))
            time.sleep(0.2)

    def load(self, name):
        """A journey's module (tests/e2e/<name>.py), for its helpers."""
        return load_file(e2e.JOURNEYS / (name + ".py"), "e2e_" + name)

    def shared(self, name):
        """tests/rounds/<name>.py, what several rounds use."""
        return load_file(ROUNDS / (name + ".py"), "rounds_" + name)

    def restart_game(self, between=None):
        """The game closed and started again, up to the title screen (the test save's folder checked once more).
        `between()`: work on its files while it is closed (a round with a SITE puts the overlay's folder back)."""
        self.g.call("game", {"action": "close"})
        if between:
            between()
        self.g.call("game", {"action": "launch", "via": "exe"})
        test_save(self.g)

    def context(self, journey=None):
        t = e2e.Context(self.g, self.log, journey)
        t.after_load = self._cheats_again
        return t

    def journey(self, name, fresh=False):
        """Plays a journey of the suite as one line; its pictures come as `look`. `fresh`: the game was just started."""
        mod = self.load(name)
        t, why = self.context(mod), None
        t.version, t.fresh_launch = e2e.expected_version(), fresh
        try:
            mod.run(t)
        except e2e.Fail as e:
            why = str(e)
        held = [l for l in t.lines if l.startswith("ok")]
        want = "all of its checks (e2e %s)" % name[3:]
        if why is None:
            self.read(mod.NAME, want, "%d of %d" % (len(held), len(held)) if held else None, lambda v: True)
        else:
            self._line(FAIL, mod.NAME, want, "%d held, then: %s" % (len(held), short(why)))
        for path in t.shots:
            if path.exists():
                shutil.move(str(path), str(self.folder / path.name))
        return t

    def unwind(self):
        """Everything the step changed, back; returns what could not be."""
        left = []
        for lines in [("release all",)] + self._undo[::-1] + [("tab close",)]:
            try:
                for b in self.g.run(*lines, errors_ok=True):
                    if b.error and b.cmd not in ("release all", "tab close"):
                        left.append("%s: %s" % (b.cmd, b.error))
            except e2e.Fail as e:
                left.append("%s: %s" % ("; ".join(lines), short(e)))
            except e2e.Abort as e:   # the bridge is gone: each further line would only wait for it
                left.append("%s, and what came before it: %s" % ("; ".join(lines), short(e)))
                break
        self._undo, self._cheats = [], {}
        return left


# ---------------------------------------------------------------------------
# Text


def plain(value):
    """A value as the bridge's `set` takes it."""
    v = str(value)
    return v.lower() if v in ("True", "False") else e2e.quote(v) if v else '""'


def short(value, room=150):
    v = re.sub(r"\s+", " ", ("%.3f" % value).rstrip("0").rstrip(".") if isinstance(value, float) else str(value))
    return v if len(v) <= room else v[:room - 3] + "..."


def show(line):
    text = "%-8s %-4s %s" % (line["status"], line["id"], line["what"])
    if line["status"] == LOOK:
        return text + " | picture %s" % ", ".join(s[0] for s in line["shots"])
    if line["want"]:
        text += " | want %s" % line["want"]
    if line["read"]:
        text += " | read %s" % line["read"]
    return text


def verdicts(steps, kept, left={}):
    """A line per task: closed by what was seen, or what keeps it open. `kept`: {step id: its lines}; `left`: the round's LEFT."""
    tasks = {}
    for sid, what, ids, fn, alone in steps:
        for task in ids:
            tasks.setdefault(task, []).append((sid, alone))
    out = []
    for task, where in tasks.items():
        lines = [l for sid, _ in where for l in kept.get(sid, [])]
        missing = ["step %s not played%s" % (sid, " (--alone)" if alone else "") for sid, alone in where if not kept.get(sid)]
        bad = ["%s %s" % (l["id"], l["status"]) for l in lines if l["status"] in (FAIL, NOT_READ)]
        looks = [l["id"] for l in lines if l["status"] == LOOK]
        hand = [l["id"] for l in lines if l["status"] == BY_HAND and (not l.get("only") or task in l["only"])]
        if missing or bad or task in left:
            out.append("open     %s: %s" % (task, ", ".join(bad + missing + (["this round never shows " + left[task]] if task in left else []))))
        elif looks or hand:
            parts = (["the pictures of %s are right" % ", ".join(looks)] if looks else []) + \
                    (["%s is done by hand" % ", ".join(hand)] if hand else [])
            out.append("closes   %s if %s" % (task, " and ".join(parts)))
        else:
            out.append("closes   %s" % task)
    return out


# ---------------------------------------------------------------------------
# The pictures


def sheets(lines, folder):
    """The pictures of the `look` lines, cropped, named by their line, joined; the sheet files' names."""
    tiles = [(l["id"] + "  " + l["what"], name, crop) for l in lines for name, crop in l["shots"]]
    if not tiles:
        return []
    try:
        from PIL import Image, ImageDraw
    except ImportError:
        return []
    made = []
    for at in range(0, len(tiles), PER_SHEET):
        part, cells = tiles[at:at + PER_SHEET], []
        for label, name, crop in part:
            im = Image.open(folder / (name + ".png")).convert("RGB")
            if crop:
                w, h = im.size
                im = im.crop((int(crop[0] * w), int(crop[1] * h), int(crop[2] * w), int(crop[3] * h)))
            k = min(TILE[0] / im.width, TILE[1] / im.height)   # a small crop is shown larger too
            im = im.resize((max(1, int(im.width * k)), max(1, int(im.height * k))), Image.LANCZOS)
            cells.append((label, im))
        cols = min(3, len(cells))
        rows = (len(cells) + cols - 1) // cols
        sheet = Image.new("RGB", (cols * (TILE[0] + 8), rows * (TILE[1] + 24)), (30, 30, 30))
        draw = ImageDraw.Draw(sheet)
        for i, (label, im) in enumerate(cells):
            x, y = (i % cols) * (TILE[0] + 8), (i // cols) * (TILE[1] + 24)
            draw.text((x + 4, y + 5), label.encode("ascii", "replace").decode()[:100], fill=(255, 255, 255))
            sheet.paste(im, (x, y + 22))
        path = folder / ("sheet%d.jpg" % (at // PER_SHEET + 1))
        sheet.save(path, quality=88)
        made.append(path)
    return made


# ---------------------------------------------------------------------------
# What was played before, on the same plugin


def kept_file(number):
    return e2e.REPORTS / ("round%s.json" % number)


def build_id():
    """The plugin's sources as they are here: what was played on other code doesn't count, a commit of notes changes nothing."""
    paths = ["src", "practice", "ForestOverlay.csproj"]
    h = hashlib.sha1()
    for cmd in (["git", "ls-tree", "HEAD"] + paths, ["git", "diff", "HEAD", "--"] + paths,
                ["git", "ls-files", "-o", "--exclude-standard", "--"] + paths):
        h.update(subprocess.run(cmd, cwd=str(e2e.ROOT), capture_output=True).stdout)
    return "%s %s" % (e2e.expected_version(), h.hexdigest()[:12])


def installed():
    """The plugin files in the game's folder, as one hash."""
    h = hashlib.sha1()
    for p in sorted((e2e.GAME_ROOT / "BepInEx" / "plugins").glob("ForestOverlay*.dll")):
        h.update(p.name.encode() + p.read_bytes())
    return h.hexdigest()[:12]


def note_deploy():
    """Which sources the installed files were made from: a rebuild of the same sources gives other files."""
    e2e.REPORTS.mkdir(parents=True, exist_ok=True)
    (e2e.REPORTS / "deployed.json").write_text(json.dumps({"files": installed(), "build": build_id()}), encoding="utf-8")


def played_build():
    """What this run was played on: the sources deployed by a round, else the installed files themselves."""
    try:
        d = json.loads((e2e.REPORTS / "deployed.json").read_text(encoding="utf-8"))
        if d["files"] == installed():
            return d["build"]
    except (OSError, ValueError, KeyError):
        pass
    return "files " + installed()


def read_kept(number, build):
    try:
        data = json.loads(kept_file(number).read_text(encoding="utf-8"))
    except (OSError, ValueError):
        return {}
    return data.get("steps", {}) if data.get("build") == build else {}


# ---------------------------------------------------------------------------
# Start and end


def load_file(path, name):
    sys.modules["e2e"] = e2e
    spec = importlib.util.spec_from_file_location(name, path)
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod


def find_round(number):
    found = sorted(ROUNDS.glob("%02d_*.py" % number))
    if not found:
        have = ", ".join(str(int(p.name[:2])) for p in sorted(ROUNDS.glob("[0-9][0-9]_*.py"))) or "none"
        raise e2e.Abort("round %d has no script yet (there is: %s)" % (number, have))
    return load_file(found[0], "round_" + found[0].stem)


def deploy(files):
    """This checkout's Dev build into the game it drives, the game closed."""
    cmd = ["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", str(e2e.ROOT / "scripts" / "deploy.ps1"),
           "-GameRoot", str(e2e.GAME_ROOT)] + (["-NoPractice"] if files == "run" else [])
    try:
        r = subprocess.run(cmd, capture_output=True, text=True, encoding="utf-8", errors="replace", cwd=str(e2e.ROOT))
    except OSError as e:
        raise e2e.Abort("the deploy did not start: %s" % e)
    print(r.stdout + r.stderr, flush=True)
    if r.returncode != 0:
        raise e2e.Abort("the deploy failed: " + short((r.stderr or r.stdout).strip()[-300:], 300))
    for p in (e2e.GAME_ROOT / "BepInEx" / "plugins").glob("ForestOverlay*.dll.pending"):     # a download that waits would go over this build at the start
        print("an update that waited to be installed is deleted: %s" % p.name, flush=True)
        p.unlink()


def right_build(g, log, files):
    """The game runs this checkout's version, with the files the round asks for."""
    end = time.time() + 15   # the first lines reach the file late
    while True:
        m = re.search(r"ForestOverlay v(\S+) loading", log.since(0))
        if m or time.time() > end:
            break
        time.sleep(0.5)
    want = e2e.expected_version()
    if not m or m.group(1) != want:
        raise e2e.Abort("the game runs v%s, this checkout is v%s: close the game, then start this again (it deploys)"
                        % (m.group(1) if m else "?", want))
    both = g.get("static:ForestOverlay.Core.PracticePack", "Loaded").lower() == "true"
    if both != (files == "both"):
        raise e2e.Abort("the practice file is %s, this round needs %s: close the game, then start this again"
                        % ("in" if both else "not in", "it" if files == "both" else "the run file alone"))


def test_save(g):
    """At the title screen: the slot is the test save's, in the saves folder 0, never one of an account."""
    end = time.time() + 90
    while not re.search(r"#-?\d+", "\n".join(g.run("type TitleScreen")[0].lines)):
        if time.time() > end:
            raise e2e.Abort("no title screen after 90 s")
        time.sleep(1)
    lines = g.run("call static:TheForest.Utils.SaveSlotUtils GetLocalSlotPath")[0].lines
    m = re.search(r' returned "?([^"]*)"?$', lines[-1] if lines else "")
    parts = [p for p in re.split(r"[\\/]+", m.group(1)) if p] if m else []
    account = parts[parts.index("SinglePlayer") - 1] if "SinglePlayer" in parts[1:] else None
    if account != "0":
        raise e2e.Abort("the game reads the saves of %s, not the test save's folder 0: close it and Steam, then start this "
                        "again" % ("an account" if account else "a folder it did not name"))


def site_categories(r, site):
    """The round's categories, in the game before a step's `newrun` asks for one: it reads them when Runs opens."""
    mode = r.g.mod("runmode")
    r.g.run("tab Runs", "wait 0.5", errors_ok=True)
    end = time.time() + 40
    while True:
        n = int(r.g.get(e2e.PLUGIN, mode + "._categories.Count") or 0)
        if set(site) <= {r.g.get(e2e.PLUGIN, "%s._categories[%d].Id" % (mode, i)).strip('"') for i in range(n)}:
            break
        if time.time() > end:
            raise e2e.Fail("the local website's categories did not reach the game within 40 s")
        time.sleep(1)
    r.g.run("tab close", "wait 0.3", errors_ok=True)


def wait_for_own(L, name, by, end, say):
    """Another round under the same name counts as the holder's own lock, and would be joined: waits for it, then refuses."""
    told = False
    while True:
        info = L.lock_info(name)
        if not (info and info["holder"] == by and info.get("pid") not in (None, os.getpid()) and L.pid_alive(info["pid"])):
            return
        if time.time() >= end:
            raise L.LoopError("%s plays a round already (process %s)" % (by, info["pid"]), "one round at a time in one game", "--wait 1800")
        if not told:
            say("waiting: a round of %s is still played" % by)
            told = True
        time.sleep(5)


def begin(keep):
    """The suite's hygiene; what a stop half-way had done is undone, then the stop goes on."""
    try:
        keep.before()
    except (e2e.Fail, e2e.Abort):
        keep.put_slots_back()
        with contextlib.suppress(e2e.Fail, e2e.Abort):
            if hasattr(keep, "uploads"):
                keep.g.run("set %s %s._enabled.Value %s" % (e2e.PLUGIN, keep.g.mod("upload"), keep.uploads.lower()))
            if hasattr(keep, "asked"):
                keep.g.run("set %s %s._asked.Value %s" % (e2e.PLUGIN, keep.g.mod("upload"), keep.asked.lower()))
        raise


def answers(game):
    try:
        game.run("status", timeout=20)
        return True
    except (e2e.Fail, e2e.Abort):
        return False


def plays_in(name):
    """Whether something plays in the install with this game lock now: a killed round leaves its lock behind."""
    L = e2e.shared_locks()
    info = L.lock_info(name) if name in L.LOCK_MAX else None
    return bool(info) and not L.lock_stale(name, info)


def play_all(mod, steps, a, folder, say):
    """The steps in one or two starts of the game (PRACTICE), inside the round's own website when it has one."""
    apart = getattr(mod, "PRACTICE", ())
    parts = [(mod.FILES, [s for s in steps if s[0] not in apart]), ("both", [s for s in steps if s[0] in apart])]
    lines, played, problems, ready = [], set(), [], None
    e2e.ensure_cli()
    closed = "game: not running" in LoggedGame().call("status")
    if hasattr(mod, "SITE"):
        if not closed:
            raise e2e.Abort("this round starts the game on a config of its own: close the game first")
        if a.keep_open:
            raise e2e.Abort("this round puts the config back once the game is closed: not with --keep-open")
    settings = round_site.Settings(closed, say)
    size = unity_prefs.SavedWindow(closed, say, e2e.G.lock_name(str(e2e.GAME_ROOT)),
                                   plays_in)
    try:
        if hasattr(mod, "SITE"):
            say("starting the round's local website ...")
            ready = round_site.Prepared(mod, folder)
        for files, part in parts:
            if part:
                got = play(mod, part, a, folder, say, files, ready)
                lines += got[0]
                played |= got[1]
                problems += got[2]
    finally:
        shut = False
        try:
            try:
                if ready:
                    problems += ready.close()
            finally:
                with contextlib.suppress(e2e.Fail, e2e.Abort):
                    shut = "game: not running" in LoggedGame().call("status")
                problems += settings.back(shut)
        except BaseException:      # the report is not reached: said here
            for p in size.back(shut):
                say("PROBLEM  " + p)
            raise
        problems += size.back(shut)
    return lines, played, problems


def play(mod, steps, a, folder, say, files, ready):
    """The steps, with the game started before and put back after. Returns (lines, steps played, problems)."""
    game, log = LoggedGame(), e2e.Log()
    e2e.SLOT = a.slot or e2e.SLOT
    e2e.ensure_cli()
    launched = "game: not running" in game.call("status")
    if launched:
        if not a.no_deploy:
            say("deploying this checkout's Dev build (%s) ..." % ("both files" if files == "both" else "the run file alone"))
            deploy(files)
            note_deploy()
        title = getattr(mod, "START", "") == "title"
        say("starting the game%s ..." % ("" if title else ", loading slot %d" % e2e.SLOT))
        try:
            game.call("game", {"action": "launch", "via": "exe"})   # Steam would start it on an account's saves
        except (e2e.Fail, e2e.Abort):
            with contextlib.suppress(e2e.Fail, e2e.Abort):
                game.call("game", {"action": "close"})   # half started: never left running without the lock
            raise
    keep, r = e2e.Hygiene(game), Round(game, log, folder, say, a.number)
    r.site, r.launched = ready.site if ready else None, launched
    problems, begun, played = [], False, set()
    try:
        right_build(game, log, files)
        begin(keep)
        begun = True
        t = r.context()
        if e2e.in_game(game):
            e2e.to_title(t)
        test_save(game)
        if getattr(mod, "START", "") != "title":
            e2e.load_slot(t, e2e.SLOT)
        if ready and files == "run":   # with the practice file there is no Runs page and no `newrun`
            site_categories(r, mod.SITE)
        for sid, what, tasks, fn, alone in steps:
            r.step, r.alone, before = sid, alone, len(r.lines)
            print("\n#### step %s: %s" % (sid, what), flush=True)
            try:
                fn(r)
                if len(r.lines) == before:
                    r._line(NOT_READ, what, read="the step said nothing")
            except (NotRead, e2e.Fail) as e:
                r._line(NOT_READ, what, read="stopped: %s" % short(e, 300))
            except e2e.Abort as e:
                r._line(NOT_READ, what, read="stopped, the round ends here: %s" % short(e, 300))
                raise
            except Exception as e:   # a bug in the round's file: said, the next step goes on
                traceback.print_exc(file=sys.stdout)
                r._line(NOT_READ, what, read="stopped: %s: %s" % (type(e).__name__, short(e)))
            finally:
                played.add(sid)
                problems += ["step %s: %s" % (sid, p) for p in r.unwind()]
    except e2e.Abort as e:
        problems.append(short(e, 400))
    except e2e.Fail as e:
        problems.append("could not begin: " + short(e, 400))
    finally:
        if e2e.new_crashes():
            problems.append("the game crashed: %s" % ", ".join(d.name for d in e2e.new_crashes()))
            with contextlib.suppress(e2e.Fail, e2e.Abort):
                game.call("game", {"action": "close"})
        if begun:
            if launched and not answers(game):   # frozen: closed first, so the config file can be written back as found
                problems.append("the game no longer answered: closed")
                with contextlib.suppress(e2e.Fail, e2e.Abort):
                    game.call("game", {"action": "close"})
            try:
                keep.after([])
            except Exception as e:   # said, and the game below is closed all the same
                traceback.print_exc(file=sys.stdout)
                problems.append("the clean-up stopped: %s: %s" % (type(e).__name__, short(e, 300)))
            for p in keep.problems:
                if not p.startswith("the plugin's config changed"):
                    problems.append(p)
                elif not ready:   # play_all writes the file back; said, for the step that forgot it
                    say("note: " + p)
            print("\n".join("hygiene: " + l for l in keep.lines), flush=True)
        if launched and not a.keep_open:
            try:
                game.call("game", {"action": "close"})
            except (e2e.Fail, e2e.Abort) as e:
                problems.append("the game did not close: %s" % short(e))
    return r.lines, played, problems


def report(a, mod, lines, played, problems, folder, say):
    version = e2e.expected_version()
    build = played_build()
    kept = read_kept(a.number, build)
    for sid in played:
        kept[sid] = [l for l in lines if l["step"] == sid]
    e2e.REPORTS.mkdir(parents=True, exist_ok=True)
    kept_file(a.number).write_text(json.dumps({"build": build, "steps": kept}, indent=1), encoding="utf-8")
    pictures = sheets(lines, folder)
    count = {s: sum(1 for l in lines if l["status"] == s) for s in (PASS, FAIL, LOOK, NOT_READ, BY_HAND)}
    say("")
    say("round %s at v%s: %s" % (a.number, version, ", ".join("%d %s" % (n, s) for s, n in count.items() if n) or "nothing played"))
    for line in verdicts(mod.STEPS, kept, getattr(mod, "LEFT", {})):
        say(line)
    for p in problems:
        say("PROBLEM  " + p)
    if pictures:
        say("pictures: " + ", ".join(str(p) for p in pictures))
    elif count[LOOK]:
        say("pictures: no sheet (PIL is not installed), single ones in %s" % folder)
    say("all the rest: %s" % (folder / "log.txt"))
    waiting = [s[0] for s in mod.STEPS if s[4] and s[0] not in kept]
    if waiting:
        say("still to play, no other game open: python scripts/play-round.py %s --alone (%s)" % (a.number, ", ".join(waiting)))
    return 1 if problems or count[FAIL] or count[NOT_READ] else 0


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__.split("\n\n")[0])
    ap.add_argument("number", type=int, help="the round's number in the test plan")
    ap.add_argument("--alone", action="store_true", help="play the real-input and timed steps, not the others")
    ap.add_argument("--only", nargs="+", metavar="STEP", help="only these steps")
    ap.add_argument("--list", action="store_true")
    ap.add_argument("--no-deploy", action="store_true", help="start what is installed")
    ap.add_argument("--keep-open", action="store_true", help="leave a game this started open")
    ap.add_argument("--slot", type=int, help="the save slot (default: this checkout's, .forest-root, else 1)")
    ap.add_argument("--by", default="round", help="the holder of the game's lock, e.g. tester-2")
    ap.add_argument("--wait", type=float, default=0.0, help="seconds to wait for the locks")
    ap.add_argument("--main", action="store_true", help="play in the main install, not a test copy")
    a = ap.parse_args(argv)
    try:
        mod = find_round(a.number)
    except e2e.Abort as e:
        print("round: %s" % e)
        return 2
    if a.list:
        for sid, what, tasks, fn, alone in mod.STEPS:
            print("%-4s %-6s %-28s %s" % (sid, "alone" if alone else "", " ".join(tasks), what))
        return 0
    steps = [s for s in mod.STEPS if s[4] == a.alone and (not a.only or s[0] in a.only)]
    if not steps:
        print("round: no such step here (--list names them; the real-input ones need --alone)")
        return 2
    why = e2e.refusal(a.main)
    if why:
        print("round: cannot start - " + why)
        return 2

    L = e2e.shared_locks()
    names, took = (["alone"] if a.alone else []) + [e2e.G.lock_name(str(e2e.GAME_ROOT))], []
    folder = e2e.REPORTS / ("round%02d-%s" % (a.number, datetime.datetime.now().strftime("%Y%m%d-%H%M%S")))
    out = sys.stdout

    def say(text):
        print(text.encode(out.encoding or "utf-8", "replace").decode(out.encoding or "utf-8"), file=out, flush=True)
    try:
        end = time.time() + a.wait
        wait_for_own(L, names[-1], a.by, end, say)
        for name in names:
            if L.take(name, a.by, wait=max(0.0, end - time.time()), pid=None if name == "alone" else os.getpid(), say=say):
                took.append(name)
        folder.mkdir(parents=True, exist_ok=True)
        say("round %d, %s: %d step(s)" % (a.number, mod.NAME, len(steps)))
        with open(folder / "log.txt", "w", encoding="utf-8", buffering=1) as f, contextlib.redirect_stdout(f):
            lines, played, problems = play_all(mod, steps, a, folder, say)
        return report(a, mod, lines, played, problems, folder, say)
    except L.LoopError as e:
        say("round: cannot start - %s" % str(e).replace("\n", " / "))
        return 2
    except (e2e.Abort, e2e.Fail) as e:
        say("round: cannot start - %s" % e)
        return 2
    finally:
        for name in took[::-1]:
            L.release_lock(name, a.by)


if __name__ == "__main__":
    sys.exit(main())
