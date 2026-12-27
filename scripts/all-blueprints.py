"""Builds every blueprint of the game's list in one timed run, uses each once, and compares the run with its
replay from what is drawn (T-1586). On the PC, with the Dev build deployed and a test save:

    python scripts/all-blueprints.py --slot 1                 # everything, about 40 minutes, hands off
    python scripts/all-blueprints.py --slot 1 --only Wall Fire   # the kinds whose name contains one of these
    python scripts/all-blueprints.py --slot 1 --frames        # a base, and the frame times with the recorder on and off, about 6 minutes
    python scripts/all-blueprints.py --compare <folder>       # the report again from the files, no game needed

At each building everything drawn round it is written down five times in the run (before, blueprint, built,
used, and a second after) and again in the paused replay at the same moments: first with all of it still
standing, then after the save was loaded again without it, then a few after jumps back. Nothing is asked of
the recorder, so a kind nobody thought of shows up like any other.

The world it builds in is thrown away: slots, uploads, settings and its own spot and runs are put back as
scripts/e2e.py does. The folder it leaves (tests/e2e/reports/blueprints/<time>): report.md, results.json, the lists.
Tests: scripts/tests/test_all_blueprints.py.
"""
import argparse
import collections
import datetime
import json
import math
import os
import re
import sys
import time
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import e2e  # noqa: E402

PROBE = "static:ForestOverlay.Game.BuildProbe"
# A new one each time: the game keeps the runs of a spot it knows, and the replay shows the best of them.
SPOT = "e2e-blueprints-" + datetime.datetime.now().strftime("%H%M%S")
RECORDER = "practicerun"
STAGES = ("before", "blueprint", "built", "used", "after")
OUT = e2e.REPORTS / "blueprints"
SMALL, LARGE = 18.0, 50.0        # metres between two plots; LARGE for what is wider than SMALL_WIDTH
SMALL_WIDTH = 14.0
SEA = 43.0                       # the ground under this is wet
SLOPE = 5.0                      # the most a plot may fall across
NEAR_MOVE = 3.0                  # a thing this near with the same mesh is the same one, moved
PLACE, TURN, SIZE = 0.05, 3.0, 0.03   # metres, degrees, share: under this it is the same


# ---------------------------------------------------------------------------
# Where each goes


# For --frames: about 1900 meshes that stood still on the ground in every test (tasks/notes/pc-2026-12-23h-tester2).
# Nothing that floats, hangs on a tree, burns, springs or flies: a houseboat and a tree house hung the game there.
BASE = ("Tower", "Church", "LogCabin", "Gazeebo", "Cross", "FirePlace", "Wardrobe", "TimmyEffigySitting", "TimmyEffigy", "MomEffigy", "StickHolderLarge",
        "ArmorMannequin", "Signal", "LogCabinMed", "Couch", "LogHolderLarge", "Bed", "Shelter", "RockHolderLarge", "LeafShelter", "SkinRack", "Coffin",
        "WeaponRack", "Table", "Platform", "Wall")


def kinds_of(text):
    """Kinds' file -> [(name, prefab, meshes, width)], each name once."""
    seen, out = set(), []
    for line in text.splitlines():
        f = line.split("|")
        if len(f) == 4 and f[0] not in seen:
            seen.add(f[0])
            out.append((f[0], f[1], int(f[2]), float(f[3])))
    return out


def plots(heights, kinds, centre, step):
    """{kind: (x, z)}: the nearest dry and fairly level places, none within another's reach. The large ones first."""
    ground = {(x, z): y for x, z, y in heights}
    order = sorted(ground, key=lambda p: math.hypot(p[0] - centre[0], p[1] - centre[1]))
    taken, out = [], {}

    def fits(p, room):
        n = int(math.ceil(room / 2 / step))
        ys = [ground.get((round(p[0] + i * step, 2), round(p[1] + k * step, 2))) for i in range(-n, n + 1) for k in range(-n, n + 1)]
        if None in ys or min(ys) < SEA or max(ys) - min(ys) > SLOPE * max(1.0, room / SMALL):
            return False
        return all(max(abs(p[0] - q[0]), abs(p[1] - q[1])) >= (room + r) / 2 for q, r in taken)

    for name, _prefab, _meshes, width in sorted(kinds, key=lambda k: -k[3]):
        room = LARGE if width > SMALL_WIDTH else SMALL
        spot = next((p for p in order if fits(p, room)), None)
        if spot is not None:
            out[name] = spot
            taken.append((spot, room))
    return out


# ---------------------------------------------------------------------------
# Two lists of what is drawn


Thing = collections.namedtuple("Thing", "sort mesh verts mats p q s layer shadow root")


def things(text):
    out = []
    for line in text.splitlines():
        f = line.split("|")
        if len(f) != 17:
            continue
        v = [float(x) for x in f[4:14]]
        # a replay's particles are copies of the game's own (SceneStage.MakeFoam): the same thing under a copy's name
        out.append(Thing(f[0], f[1].replace("(Clone)", "") if f[0] == "particles" else f[1], int(f[2]), f[3], tuple(v[:3]), tuple(v[3:7]), tuple(v[7:10]), int(f[14]), f[15], f[16]))
    return out


def angle(a, b):
    dot = abs(sum(x * y for x, y in zip(a, b)))
    return math.degrees(2 * math.acos(min(1.0, dot)))


def shape(q, s):
    """Turn times size, as three columns: mirrored and turned half round is the same shape."""
    x, y, z, w = q
    m = ((1 - 2 * (y * y + z * z), 2 * (x * y + z * w), 2 * (x * z - y * w)),
         (2 * (x * y - z * w), 1 - 2 * (x * x + z * z), 2 * (y * z + x * w)),
         (2 * (x * z + y * w), 2 * (y * z - x * w), 1 - 2 * (x * x + y * y)))
    return [tuple(c * k for c in col) for col, k in zip(m, s)]


def turned(a, b):
    """Degrees between two things of the same size, whichever way their mirrored sides are written down."""
    if all(abs(abs(x) - abs(y)) <= SIZE * max(abs(x), 0.05) for x, y in zip(a.s, b.s)) and (min(a.s) < 0 or min(b.s) < 0):
        worst = 0.0
        for p, q in zip(shape(a.q, a.s), shape(b.q, b.s)):
            length = math.sqrt(sum(c * c for c in p)) * math.sqrt(sum(c * c for c in q))
            if length > 0:
                worst = max(worst, math.degrees(math.acos(max(-1.0, min(1.0, sum(c * d for c, d in zip(p, q)) / length)))))
        return worst
    return angle(a.q, b.q)


def differences(run, replay):
    """[(what, thing, detail)]: each thing of the run paired with the nearest like it in the replay."""
    out = []
    by = collections.defaultdict(list)
    for i, t in enumerate(replay):
        by[(t.sort, t.mesh, t.verts)].append(i)
    pairs = []
    for i, t in enumerate(run):
        for k in by[(t.sort, t.mesh, t.verts)]:
            o = replay[k]
            d = e2e.dist(t.p, o.p)
            if d <= NEAR_MOVE:
                # Of two at one place the one that looks the same.
                pairs.append((round(d, 3), t.mats != o.mats, t.layer != o.layer, turned(t, o), i, k))
    mine, theirs = set(), set()
    for d, _m, _l, turn, i, k in sorted(pairs):
        if i in mine or k in theirs:
            continue
        mine.add(i)
        theirs.add(k)
        t, o = run[i], replay[k]
        if d > PLACE:
            out.append(("moved", t, "%.2f m off" % d))
        elif t.sort == "mesh" and turn > TURN:
            out.append(("turned", t, "%.0f degrees off" % turn))
        elif t.sort == "mesh" and any(abs(abs(a) - abs(b)) > SIZE * max(abs(a), 0.05) for a, b in zip(t.s, o.s)):
            out.append(("size", t, "%s, replay %s" % (e2e.fmt(t.s), e2e.fmt(o.s))))
        if t.mats != o.mats:
            out.append(("material", t, "%s, replay %s" % (t.mats, o.mats)))
        if t.layer != o.layer:
            out.append(("layer", t, "%d, replay %d" % (t.layer, o.layer)))
        if t.shadow != o.shadow:
            out.append(("shadow", t, ""))
    out += [("missing", t, "") for i, t in enumerate(run) if i not in mine]
    out += [("too much", t, "") for k, t in enumerate(replay) if k not in theirs]
    return out


def key(d):
    """A fault, wherever it is seen again (the place to half a metre)."""
    return (d[0],) + place_of(d[1])


def news(before, now):
    """What of `now` was not wrong before the blueprint came: trees, animals and the like cancel out."""
    old = collections.Counter(key(d) for d in before)
    out = []
    for d in now:
        if old[key(d)] > 0:
            old[key(d)] -= 1
        else:
            out.append(d)
    return out


def place_of(t):
    return t.sort, t.mesh, tuple(round(c * 2) for c in t.p)


def too_early(base, before, later):
    """Of the differences at `before`, those that are the building itself: the replay shows it before it was built."""
    was = {place_of(t) for t in before}
    own = {place_of(t) for ts in later for t in ts} - was
    return [d for d in base if d[0] == "too much" and place_of(d[1]) in own]


def stands(before, now):
    """Something of a building came: a thing under a root that was not there, the blueprint itself apart."""
    roots = {t.root for t in before}
    return any(t.root not in roots and "Ghost" not in t.root for t in now)


def cleared(d):
    """A loose stone or bone of the player's own world that went: the game's own `destroyAfter` takes them, a minute old and
    20 m from the player. Never an excuse for a replay: that timer takes nothing under one (T-2606)."""
    return d[0] == "missing" and re.search(r"(_Dynamic|_PickUp)\(Clone\)", d[1].root) is not None


def changed(a, b):
    """How many things came, went or look otherwise from one list to the next."""
    return len(differences(a, b))


# ---------------------------------------------------------------------------
# The report


def compare(folder):
    """results.json's kinds with their lists -> {kind: {pass: {stage: [difference]}}}"""
    data = json.loads((folder / "results.json").read_text(encoding="utf-8"))
    out = {}
    for name, k in data["kinds"].items():
        lists = {}
        for path in folder.glob("%s.*.txt" % name):
            _n, who, stage, _e = path.name.rsplit(".", 3)
            lists[who, stage] = things(path.read_text(encoding="utf-8"))
        found = {}
        for who in ("now", "fresh", "back"):
            if (who, "before") not in lists or ("run", "before") not in lists:
                continue
            base = differences(lists["run", "before"], lists[who, "before"])
            early = too_early(base, lists["run", "before"], [lists["run", s] for s in STAGES[1:] if ("run", s) in lists])
            known = [d for d in base if d not in early]
            found[who] = {s: news(known, differences(lists["run", s], lists[who, s]))
                          for s in STAGES[1:] if ("run", s) in lists and (who, s) in lists}
            found[who]["before"] = early
        if ("own", "before") in lists and ("own", "after") in lists:
            left = differences(lists["own", "before"], lists["own", "after"])
            k["left"] = line_of([d for d in left if not cleared(d)])
            k["cleared"] = sum(1 for d in left if cleared(d))
        k["did"] = {s: changed(lists["run", a], lists["run", s]) for a, s in zip(STAGES, STAGES[1:])
                    if ("run", a) in lists and ("run", s) in lists}
        out[name] = found
    return data, out


def line_of(ds):
    """8 missing (log ×6, rope ×2), 1 material (...)"""
    by = collections.defaultdict(collections.Counter)
    for what, t, _d in ds:
        by[what][t.mesh] += 1
    parts = []
    for what in sorted(by, key=lambda w: -sum(by[w].values())):
        names = ["%s%s" % (m, " x%d" % n if n > 1 else "") for m, n in by[what].most_common(3)]
        parts.append("%d %s (%s%s)" % (sum(by[what].values()), what, ", ".join(names), ", ..." if len(by[what]) > 3 else ""))
    return "; ".join(parts)


WHO = {"now": "all still standing", "fresh": "save loaded again", "back": "after a jump back"}


def sizes(folder):
    """What the run's file is made of, from BuildProbe Sizes."""
    path = folder / "sizes.txt"
    if not path.exists():
        return []
    rows = sorted((l.split("|") for l in path.read_text(encoding="utf-8").splitlines() if l.count("|") == 3), key=lambda f: -int(f[3]))
    return ["| Line | How many | KB as text | KB packed by itself |", "|---|---|---|---|"] + [
        "| %s | %s | %.0f | %.1f |" % (f[0] or "(none)", f[1], int(f[2]) / 1024, int(f[3]) / 1024) for f in rows[:14]] + [""]


def report(folder):
    data, found = compare(folder)
    lines, same, odd = [], [], []
    for name in sorted(found):
        k = data["kinds"][name]
        if k.get("fail"):
            odd.append("| %s | %s |" % (name, k["fail"].replace("|", "/")))
            continue
        rows = {}
        for who, stages in found[name].items():
            for s, ds in stages.items():
                if ds:
                    rows.setdefault(line_of(ds), []).append("%s: %s" % (WHO[who], s))
        if not rows:
            (same if found[name] else odd).append(name if found[name] else "| %s | not looked at in a replay |" % name)
        for text, where in rows.items():
            lines.append("| %s | %s | %s |" % (name, "<br>".join(where), text))
    left = ["| %s | %s |" % (n, k["left"]) for n, k in sorted(data["kinds"].items()) if k.get("left")]
    unused = sorted(n for n, k in data["kinds"].items() if not k.get("fail") and not k.get("did", {}).get("used"))
    out = ["# Every blueprint, run against replay", "",
           "%s, %s. %d kinds, %d the same in every look, %d differ, %d not built." % (
               data["when"], data["version"], len(found), len(same), len({x.split("|")[1] for x in lines}),
               sum(1 for n in found if data["kinds"][n].get("fail"))),
           "", "Run of %s s, file %s. Reading every building's meshes: %s" % (data.get("length", "?"), data.get("size", "?"), data.get("cost", "not measured")), "",
           "The recorder in the run: %s" % data.get("recorder", "not measured"), ""] + sizes(folder) + [
           "| Blueprint | Seen | Differences |", "|---|---|---|"] + lines
    if odd:
        out += ["", "| Not built or not looked at | Why |", "|---|---|"] + odd
    gone = ["%s %d" % (n, k["cleared"]) for n, k in sorted(data["kinds"].items()) if k.get("cleared")]
    if gone:
        out += ["", "Loose stones and bones gone since, as the game itself clears them: " + ", ".join(gone) + "."]
    if left:
        out += ["", "| The replay left it otherwise | |", "|---|---|"] + left
    out += ["", "The same: " + (", ".join(same) or "none") + ".",
            "", "Nothing on it changed when it was used (try by hand): " + (", ".join(unused) or "none") + "."]
    wrong = ["| %s | %s |" % (n, k["use"].replace("|", "/")) for n, k in sorted(data["kinds"].items())
             if " FAIL " in k.get("use", "") or "(no " in k.get("use", "")]
    if wrong:
        out += ["", "| Using it went wrong | |", "|---|---|"] + wrong
    text = "\n".join(out) + "\n"
    (folder / "report.md").write_text(text, encoding="utf-8")
    return text


# ---------------------------------------------------------------------------
# In the game


def probe(method, *args):
    return "call %s %s%s" % (PROBE, method, "".join(" " + e2e.quote(str(a).replace("\\", "/")) for a in args))


def said(block):
    """`... returned "text"` -> text"""
    m = re.search(r' returned "?(.*?)"?$', block.lines[-1] if block.lines else "")
    return m.group(1) if m else "\n".join(block.lines)


class Test:
    def __init__(self, t, folder, a):
        self.t, self.g, self.folder, self.a = t, t.game, folder, a
        self.run_module = self.g.mod(RECORDER)
        self.data = {"when": datetime.datetime.now().strftime("%Y-%m-%d %H:%M"), "version": e2e.expected_version(), "kinds": {}}

    def save(self):
        (self.folder / "results.json").write_text(json.dumps(self.data, indent=1), encoding="utf-8")

    def ask(self, method, *args):
        return said(self.g.run(probe(method, *args))[0])

    def file(self, name, who, stage):
        return self.folder / ("%s.%s.%s.txt" % (name, who, stage))

    def spread(self):
        """Every kind's place; the player's own is the middle unless --at says another."""
        f = self.folder / "kinds.txt"
        print("  " + self.ask("Kinds", f), flush=True)
        if not f.exists():
            raise e2e.Fail("the game gave no list of blueprints")
        kinds = kinds_of(f.read_text(encoding="utf-8"))
        if self.a.frames:
            kinds = [k for k in kinds if k[0] in BASE]
        elif self.a.only:
            kinds = [k for k in kinds if any(o.lower() in k[0].lower() for o in self.a.only)]
        x, _y, z = self.g.pos()
        self.centre = tuple(round(c) for c in (self.a.at or (x, z)))
        f = self.folder / "heights.txt"
        self.ask("Heights", self.centre[0], self.centre[1], self.a.reach, 6, f)
        heights = [tuple(round(float(v), 2) for v in l.split("|")) for l in f.read_text(encoding="utf-8").splitlines()]
        self.plots = plots(heights, kinds, self.centre, 6)
        self.width = {k[0]: k[3] for k in kinds}
        for k in kinds:
            self.data["kinds"][k[0]] = {} if k[0] in self.plots else {"fail": "no dry, level place left within %d m" % self.a.reach}
        # Nearest first: the runner walks on through land that is there.
        self.order = sorted(self.plots, key=lambda n: (round(self.plots[n][1] / LARGE), self.plots[n][0]))
        # The start zone and the end lie outside every plot.
        self.gate = (self.centre[0], self.centre[1])
        print("  %d kinds, %d with a place" % (len(kinds), len(self.plots)), flush=True)

    def spot(self):
        x, z = self.gate
        lines = self.g.run(probe("Stand", x, z, 0), "wait 1.5", "status")
        at = e2e.parse_vec([l for l in lines[-1].lines if l.startswith("player ")][0])
        # Up in the air, where no building and no way between two passes.
        self.start, self.end = (at[0], at[1] + 60, at[2]), (at[0], at[1] + 90, at[2])
        e2e.segments(self.t, """
[segment]
id       = %s
name     = e2e every blueprint
category = e2e
spawn    = %.2f %.2f %.2f 0.00 0.00
start    = zone %.2f %.2f %.2f 3.00
end      = zone %.2f %.2f %.2f 3.00
split    = Finish
""" % ((SPOT,) + at + self.start + self.end))

    def clock(self):
        return "get %s %s._timer.Run.Recorder.Elapsed" % (e2e.PLUGIN, self.run_module)

    def look(self, name, who, stage):
        x, z = self.plots[name]
        return probe("Drawn", x, z, max(9.0, self.width[name] / 2 + 3), self.file(name, who, stage))

    def one(self, name):
        x, z = self.plots[name]
        back = max(8.0, self.width[name] / 2 + 5)
        beside = self.width[name] / 2 + 1     # a holder is read only while the runner is within 3 m of it
        within = max(9.0, self.width[name] / 2 + 3)
        r = self.g.run(probe("Stand", x, z - back, 0), "wait 1", self.look(name, "run", "before"), self.clock(),
                       probe("Stand", x, z - 4, 0), probe("Make", name), "wait 0.5", probe("Aim", x, z, 4), "wait 0.2", probe("Place"),
                       probe("Stand", x, z - back, 0), "wait 1.1", self.look(name, "run", "blueprint"), self.clock(),
                       probe("Build", x, z, within), "wait 1.5", self.look(name, "run", "built"), self.clock(),
                       probe("Stand", x, z - beside, 0), "wait 1", probe("Use", x, z, within, self.folder / ("%s.use.log" % name)), "wait 1.2", self.look(name, "run", "used"), self.clock(), "wait 1",
                       self.look(name, "run", "after"), self.clock(), probe("Away"), errors_ok=True, timeout=120)
        k = self.data["kinds"][name]
        k["t"] = {}
        clocks = [b for b in r if b.cmd.startswith("get ")]
        for stage, b in zip(STAGES, clocks):
            if b.error or not b.lines:
                raise e2e.Fail("no run time: %s" % b)
            k["t"][stage] = float(e2e.parse_value(b.lines[0]).split()[0])
        used = self.folder / ("%s.use.log" % name)
        k["use"] = used.read_text(encoding="utf-8") if used.exists() else said([b for b in r if " Use " in b.cmd][0])
        bad = [b.error or said(b) for b in r if b.cmd.startswith("call ") and (b.error or said(b).startswith("FAIL"))]
        run = {s: things(self.file(name, "run", s).read_text(encoding="utf-8")) for s in ("before", "built")}
        if not bad and not stands(run["before"], run["built"]):
            bad = ["nothing stands there: " + "; ".join(said(b) for b in r if re.search(r" (Aim|Place|Build)( |$)", b.cmd))]
        if bad:
            k["fail"] = "; ".join(bad)
        print("  %-28s %s" % (name, k.get("fail") or k["use"]), flush=True)

    def run(self):
        g, t = self.g, self.t
        mark = t.log.mark()
        g.run("tab close", "select " + SPOT, "go " + SPOT, "wait 2")
        t.log.wait(r"Run '%s': armed after" % SPOT, mark, 15, "the arming")
        g.run("tp %.2f %.2f %.2f 0" % self.start, "wait 0.3")
        status = g.get(e2e.PLUGIN, self.run_module + "._timer.Status")
        if status != "running":
            raise e2e.Fail("the clock did not start: %s" % status)
        try:
            for name in self.order:
                self.one(name)
                self.save()
        finally:
            x, z = self.centre
            f = self.folder / "cost.txt"
            said_of = self.ask("Cost", x, z, self.a.reach * 1.5, 50, f)
            self.data["cost"] = f.read_text(encoding="utf-8").strip() if f.exists() else said_of
            self.data["recorder"] = said(g.run("call static:ForestOverlay.Game.SceneWatch Spent", errors_ok=True)[0])
            self.save()
        g.run("tp %.2f %.2f %.2f 0" % self.end, "wait 0.5")
        m = t.log.wait(r"Run '%s': finished in (\S+)" % SPOT, mark, 20, "the finish")
        self.data["length"] = m.group(1)
        g.run(probe("Stand", self.centre[0], self.centre[1], 0), "wait 3")
        files = sorted((e2e.CONFIG / "runs").glob("*%s*/*" % SPOT), key=lambda p: p.stat().st_size)
        files = [p for p in files if p.is_file()]
        if files:
            self.data["size"] = "%.0f KB (%s)" % (files[-1].stat().st_size / 1024, files[-1].name)
            print("  " + self.ask("Sizes", files[-1], self.folder / "sizes.txt"), flush=True)
        self.save()

    def frames(self):
        """A base put up at the pace of one(), then the same walk past it with the recorder on and off by turns."""
        g = self.g
        for name in self.order:
            x, z = self.plots[name]
            back = max(8.0, self.width[name] / 2 + 5)
            r = g.run(probe("Stand", x, z - back, 0), "wait 1", probe("Stand", x, z - 4, 0), probe("Make", name), "wait 0.5", probe("Aim", x, z, 4), "wait 0.2",
                      probe("Place"), probe("Stand", x, z - back, 0), "wait 1.1", probe("Build", x, z, max(9.0, self.width[name] / 2 + 3)), "wait 1.5", probe("Away"),
                      errors_ok=True, timeout=60)
            bad = [b.error or said(b) for b in r if b.cmd.startswith("call ") and (b.error or said(b).startswith("FAIL"))]
            print("  %-28s %s" % (name, "; ".join(bad) or "stands"), flush=True)
        g.run("tab close", "select " + SPOT, "go " + SPOT, "wait 2", "tp %.2f %.2f %.2f 0" % self.start, "wait 0.5")
        status = g.get(e2e.PLUGIN, self.run_module + "._timer.Status")
        if status != "running":
            raise e2e.Fail("the clock did not start: %s" % status)
        timer, now = "static:ForestOverlay.Game.FrameTimer", "static:UnityEngine.Time"
        spent = "call static:ForestOverlay.Game.SceneWatch Spent"
        x, z = self.centre
        was = g.get(timer, "SpikeMs")

        def record(on):
            return "set %s %s._timer._recordBuildings %s" % (e2e.PLUGIN, self.run_module, "true" if on else "false")
        out = {True: [], False: []}
        try:
            g.run(record(True), probe("Stand", x - 25, z - 5, 60), "wait 8", spent, "set %s SpikeMs 20" % timer)
            for k in range(8):
                on = k % 4 in (0, 3)       # on off off on: what drifts falls on both alike
                r = g.run(record(on), probe("Stand", x - 25, z - 5, 60), "wait 1.5", "call %s Spikes" % timer, "get %s frameCount" % now, "get %s realtimeSinceStartup" % now,
                          "axis Vertical 1 6", "wait 6", "get %s frameCount" % now, "get %s realtimeSinceStartup" % now, "call %s Spikes" % timer, "release all", timeout=40)
                v = [float(e2e.parse_value(b.lines[0]).split()[0].replace(",", "")) for b in r if b.cmd.startswith("get ")]
                long = said([b for b in r if b.cmd.endswith(" Spikes")][-1])
                out[on].append(((v[2] - v[0]) / (v[3] - v[1]), int(re.match(r"\d+", long).group(0)), max([0] + [int(m) for m in re.findall(r"(\d+) ms \(frame", long)])))
                print("  recorder %s: %.1f fps, %d frame(s) of 20 ms or more, longest %d ms" % (("on" if on else "off",) + out[on][-1]), flush=True)
            self.data["recorder"] = said(g.run(record(True), spent)[-1])
        finally:
            g.run(record(True), "set %s SpikeMs %s" % (timer, was), "release all", errors_ok=True)
        self.data["frames"] = {("on" if on else "off"): out[on] for on in out}
        ms = {on: 1000 * sum(1 / f[0] for f in out[on]) / len(out[on]) for on in out}
        print("  %d buildings; mean frame %.3f ms with the recorder, %.3f ms without: %+.3f ms. %s" %
              (len(self.order), ms[True], ms[False], ms[True] - ms[False], self.data["recorder"]), flush=True)

    def watch(self, who, names):
        """The replay, paused at each moment of the run."""
        g = self.g
        if g.get(e2e.PLUGIN, self.run_module + "._camOn") != "True":
            mark = self.t.log.mark()
            # Selected too: only then are the run's buildings drawn.
            g.run("tab close", "select " + SPOT, "go " + SPOT, "wait 2", "call %s %s.ToggleReplayCamera" % (e2e.PLUGIN, self.run_module), "wait 2")
            self.t.log.wait(r"Replay camera: on", mark, 30, "the replay")
            last = max(k["t"]["after"] for k in self.data["kinds"].values() if "t" in k)
            length = float(g.get(e2e.PLUGIN, self.run_module + "._clock.Duration"))
            if not last <= length <= last + 60:
                raise e2e.Fail("the replay is of another run: %.1f s long, the last look was at %.1f s" % (length, last))
            g.run("set %s %s._clock.T %.3f" % (e2e.PLUGIN, self.run_module, last), "wait 1")
            if g.get(e2e.PLUGIN, self.run_module + "._buildings._shown") != "True":
                raise e2e.Fail("the replay draws no buildings (Views > REPLAY: is the run's buildings row on?)")
        clock = self.run_module + "._clock"
        for name in names:
            k = self.data["kinds"][name]
            if "t" not in k or k.get("fail"):
                continue
            lines = ["set %s %s.Paused true" % (e2e.PLUGIN, clock), "set %s %s._camSnap true" % (e2e.PLUGIN, self.run_module)]
            for i, stage in enumerate(STAGES):
                # The first at a new place: what stands there is looked for a few times a second.
                lines += ["set %s %s.T %.3f" % (e2e.PLUGIN, clock, k["t"][stage]), "wait %s" % ("0.9" if i == 0 else "0.5"), self.look(name, who, stage)]
            g.run(*lines, timeout=60)
        print("  %s: %d looked at" % (WHO[who], len(names)), flush=True)

    def own(self, stage, names):
        """The world itself, before a replay and once it is over: nothing may be left changed."""
        self.g.run(probe("Stand", self.centre[0], self.centre[1], 0), "wait 3")
        for name in names:
            self.g.run(self.look(name, "own", stage), timeout=60)

    def stop(self):
        if self.g.get(e2e.PLUGIN, self.run_module + "._camOn") == "True":
            self.g.run("call %s %s.ToggleReplayCamera" % (e2e.PLUGIN, self.run_module), "wait 1")

    def everything(self):
        g, t = self.g, self.t
        if e2e.in_game(g):
            e2e.to_title(t)      # the save as it is, not a world somebody played in
        e2e.load_slot(t, self.a.slot)
        old = {c: g.get("static:Cheats", c) for c in ("NoEnemies", "Creative")}
        compare = self.run_module + "._timer._compareCfg.Value"   # the replay is the one of Compare to
        was = g.get(e2e.PLUGIN, compare)
        g.run("set static:Cheats GodMode true", "set static:Cheats InfiniteEnergy true", "set static:Cheats NoEnemies true", "set static:Cheats Creative true")
        try:
            g.run("call %s %s._timer.SelectComparison Best" % (e2e.PLUGIN, self.run_module))
            self.spread()
            self.spot()
            if self.a.frames:
                self.frames()
                return
            self.run()
            good = [n for n in self.order if not self.data["kinds"][n].get("fail")]
            self.own("before", good)
            self.watch("now", good)
            self.watch("back", list(reversed(good[::10])))
            self.stop()
            self.own("after", good)
            e2e.to_title(t)
            e2e.load_slot(t, self.a.slot)
            g.run("set static:Cheats GodMode true", "set static:Cheats NoEnemies true", probe("Stand", self.centre[0], self.centre[1], 0), "wait 3")
            self.watch("fresh", good)
            self.stop()
        finally:
            self.save()
            for c, v in old.items():
                g.run("set static:Cheats %s %s" % (c, v.lower()), errors_ok=True)
            g.run("set %s %s %s" % (e2e.PLUGIN, compare, e2e.quote(was)), errors_ok=True)


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__.split("\n\n")[0])
    ap.add_argument("--slot", type=int, default=e2e.SLOT, help="the save it loads and builds in")
    ap.add_argument("--only", nargs="*", help="the kinds whose name contains one of these")
    ap.add_argument("--frames", action="store_true", help="only a base and the frame times by it")
    ap.add_argument("--at", nargs=2, type=float, metavar=("X", "Z"), help="the middle of the field (default: where the save stands)")
    ap.add_argument("--reach", type=int, default=240, help="how far from the middle, metres")
    ap.add_argument("--compare", metavar="FOLDER", help="only the report, from an earlier run's folder")
    ap.add_argument("--by", default="all-blueprints", help="the game lock's holder")
    ap.add_argument("--main", action="store_true", help="play in the main install, not a test copy")
    a = ap.parse_args(argv)
    if a.compare:
        print(report(Path(a.compare)))
        return 0
    why = e2e.refusal(a.main)
    if why:
        print("all-blueprints: cannot start - " + why)
        return 2
    locks = e2e.shared_locks()
    lock = e2e.G.lock_name(str(e2e.GAME_ROOT))
    try:
        took = locks.take(lock, a.by, wait=0.0, pid=os.getpid(), say=print)
    except locks.LoopError as e:
        print("all-blueprints: cannot start - %s" % e)
        return 2
    e2e.SLOT = a.slot     # the slot the clean-up keeps and puts back
    folder = OUT / datetime.datetime.now().strftime("%Y%m%d-%H%M%S")
    game, hygiene, why = e2e.Game(), None, ""
    started = time.time()
    try:
        try:
            folder.mkdir(parents=True)
            e2e.ensure_cli()
            if "game: not running" in game.call("status"):
                game.call("game", {"action": "launch"})
            keeper = e2e.Hygiene(game)
            keeper.before()
            hygiene = keeper      # only then is there something to put back
            Test(e2e.Context(game, e2e.Log(), None), folder, a).everything()
        except (e2e.Fail, e2e.Abort) as e:
            why = str(e)
        finally:
            if hygiene is not None:
                hygiene.after([])
                for p in hygiene.problems:
                    print("hygiene: PROBLEM " + p)
    finally:
        if took:
            locks.release_lock(lock, a.by)
    if (folder / "results.json").exists() and not a.frames:
        print(report(folder))
    print("all-blueprints: %s after %.0f min - %s" % ("STOPPED: " + why if why else "done", (time.time() - started) / 60, folder))
    if hygiene is not None and hygiene.problems:
        print("all-blueprints: not everything could be put back, see above")
        return 1
    return 1 if why else 0


if __name__ == "__main__":
    sys.exit(main())
