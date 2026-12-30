"""Round 99, a tester's own (T-2648): the lists of points a building saves keep their length through RESTART, WATCH, loads
and a slot. Played by scripts/play-round.py, --alone for the times. Steps gate, kept, slot, kinds."""
import collections
import math
import re
import shutil
from pathlib import Path

import e2e

NAME = "the buildings' lists of points"
FILES = "both"
GATE, KINDS_ID = "e2e-r99-gate", "e2e-r99-kinds"
KEPT = Path("C:/ForestCopies/kept/e2e-show-taking-src.fosave")
G = "WallDefensiveGateArchitect"
ME = "static:TheForest.Utils.LocalPlayer"
SEA = (690.0, 44.0, -320.0)     # round 38's: a raft floats here
CLASSES = ("FloorArchitect", "RoofArchitect", "FoundationArchitect", "StairsArchitect", "StairsArchitect2", "DockArchitect",
           "WallChunkArchitect", "CoasterArchitect")
PLOTS = {"Floor": (636, -711), "Roof": (654, -711), "Foundation": (618, -711), "Stairs": (600, -711),
         "Dock": (636, -731), "WallEx": (654, -731), "Coaster": (586, -731)}


def six(r):
    return r.shared("36_building_run")


def pointlines(text):
    return [l.split("] ", 1)[-1].strip() for l in text.splitlines() if "Point lists:" in l or "Savestate growth:" in l]


def lengths(r, classes, metres=120):
    """{class@place: (points, noted, holes, noted)} of what stands."""
    s, out = r.shared("side_by_side"), {}
    for c in classes:
        for h, p in s.nearest(r, c, metres):
            b = r.g.run(*["get %s %s.%s" % (h, c, f) for f in ("_multiPointsPositions.Count", "_multiPointsPositionsCount", "_holes.Count", "_holesCount")], errors_ok=True)
            v = [(re.findall(r"= (-?\d+)", "\n".join(x.lines)) or ["-"])[0] if not x.error else "-" for x in b]
            out["%s@%.0f,%.0f" % (c, p[0], p[2])] = tuple(v)
    return out


def size(r, n):
    """The size of a state captured now, bytes of its file."""
    name = "e2e-r99-size%s" % n
    r.g.run("capture " + name, "wait 0.3", timeout=300)
    f = e2e.CONFIG / "savestates" / (name + ".fosave")
    v = f.stat().st_size if f.exists() else None
    e2e.remove([f])
    return v


def spread(v):
    return None if not v or None in v else round(100.0 * (max(v) - min(v)) / min(v), 2)


def startline(r):
    text = e2e.LOG.read_text("utf-8", "replace") if hasattr(e2e.LOG, "read_text") else open(str(e2e.LOG), encoding="utf-8", errors="replace").read()
    lines = [l for l in pointlines(text) if "kind(s)" in l]
    r.read("the start's line: %s" % (lines or "none"), "one, naming lists", len(lines), lambda v: v == 1)


def gate(r):
    s, b, x, g = r.shared("side_by_side"), r.shared("buildings"), r.shared("replays"), r.g
    startline(r)
    b.clean(r)
    none = r.mark()   # the test save has a gate of its own at (674, -697): "no line without a gate" can't be read in it
    at = six(r).PLOTS[0]

    def before(r):
        b.must(r, "WallDefensiveGate", *at, back=9)
        f = x.first(r)
        return ["tp %.2f %.2f %.2f 270" % (f.X, f.Y + 0.2, f.Z), "wait 1"]
    s.film(r, GATE, [(1.5, ("wait 1",), None)], state={"hands": True, "prepare": before})
    count = lambda: [v[0] for v in lengths(r, (G,)).values()]
    r.read("the gate's list after the run", "2 each, the save's own gate too", count(), lambda v: v == ["2", "2"])
    sizes, lists, mark = [size(r, 0)], [], r.mark()
    for i in range(10):
        g.run("restart " + GATE, "wait 1.5", timeout=300)
        lists.append(count())
        if x.first(r).holding(g):
            x.first(r).move(g)
        if i in (0, 4, 9):
            sizes.append(size(r, i))
    r.read("RESTART 1 to 10: the gate's list", "2, 2 ten times", lists, lambda v: v == [["2", "2"]] * 10)
    said = pointlines(r.said(mark))
    print("LINES RESTART\n" + "\n".join(said))
    ms = [float(re.search(r"([\d.]+) ms", l).group(1)) for l in said if "list(s) cut" in l and re.search(r"([\d.]+) ms", l)]
    r.read("RESTART: ms of the cut lines", "under 10 each, one a load", ms or None, lambda v: len(v) >= 10 and max(v) < 10)
    mark, during, after = r.mark(), [], []
    for i in range(6):
        x.watch(r, GATE)
        g.run("wait 1.5")
        during.append(count())
        if i == 0:
            r.shot("watch-gate")
        x.leave(r)
        g.run("wait 1")
        after.append(count())
        sizes.append(size(r, 20 + i))
    text = r.said(mark)
    print("LINES WATCH\n" + "\n".join(pointlines(text)))
    print("\n".join(l for l in text.splitlines() if "captured in memory" in l or "Replay start:" in l))
    r.read("WATCH 1 to 6: the list while it plays", "2, 2 six times", during, lambda v: v == [["2", "2"]] * 6)
    r.read("WATCH 1 to 6: the list after leaving", "2, 2 six times", after, lambda v: v == [["2", "2"]] * 6)
    r.read("the states' sizes, bytes: %s; spread in %%" % sizes, "2 at the most", spread(sizes), lambda v: v <= 2)
    r.read("Savestate growth lines", "0", (r.said(none)).count("Savestate growth:"), lambda v: v == 0)
    r.look("the gate in WATCH", "watch-gate")


def turns(r, tag):
    b, at, out = r.shared("buildings"), six(r).PLOTS[0], {"lists": {}, "at": {}}
    g = r.g
    found = b.of(r, "WallDefensiveGate", *at, 9)
    if not found:
        r.stop("no gate leaf found %s" % tag)
        return
    h = found[0][0]
    g.run(*b.look_at(*at, back=9))
    lists = {}
    for name, shut in (("built", None), ("turned", True), ("back", False)):   # it is built in the place Openning leaves it in
        if shut is not None:
            g.run("call %s WallDefensiveGate.ToggleDoorStatusAction %s" % (h, str(shut).lower()), "set %s WallDefensiveGate._alpha 0" % h,
                  "set %s WallDefensiveGate._currentAction %s" % (h, "Closing" if shut else "Openning"), "set %s WallDefensiveGate.enabled true" % h, "wait 2.5", errors_ok=True)
        lists[name] = b.listed(r, "%s-%s" % (tag, name), *at, 9)
        r.shot("%s-%s" % (tag, name))
    diff = lambda a, c: len([d for d in b.ALL.differences(lists[a], lists[c]) if d[0] in b.WRONG and b.MADE.search(d[1].root)]) if lists[a] and lists[c] else None
    r.read("%s: things of the gate that differ, as built to turned, as built to turned back" % tag, "some, 0", [diff("built", "turned"), diff("built", "back")], lambda v: v[0] > 0 and v[1] == 0)
    r.look("%s: as built, turned, back" % tag, "%s-built" % tag, "%s-turned" % tag, "%s-back" % tag)


def slot_trip(r):
    """The game's own save into the test slot, then that slot from the title screen."""
    g = r.g
    m = re.search(r"#-?\d+", "\n".join(g.run("type SaveSlotSelectionScreen 5000 all")[0].lines))
    if not m:
        r.stop("the game's save screen was not found")
    newest = lambda: max((p.stat().st_mtime for d in e2e.slot_dirs() for p in d.rglob("*") if p.is_file()), default=0)
    old = newest()
    g.run("call %s Stats.JustSave" % ME, "wait 1.5", "call %s SaveSlotSelectionScreen.OnSlotSelection Slot%d" % (m.group(0), e2e.SLOT),
          "call %s SaveSlotSelectionScreen.OnSlotConfirmed" % m.group(0), "wait 3")
    if newest() <= old:
        r.stop("the game did not write the save")
    e2e.to_title(r.context())
    e2e.load_slot(r.context(), e2e.SLOT)
    g.run("wait 3")
    r.cheats(GodMode=True, NoEnemies=True)


def slot(r):
    r.g.run("restart " + GATE, "wait 2", timeout=300)
    f = r.shared("replays").first(r)
    if f.holding(r.g):
        f.move(r.g)
    turns(r, "restarted")
    mark = r.mark()
    slot_trip(r)
    r.read("the slot loaded from the title: the gate's list", "2, 2", [v[0] for v in lengths(r, (G,)).values()], lambda v: v == ["2", "2"])
    turns(r, "from-slot")
    print("LINES SLOT\n" + "\n".join(pointlines(r.said(mark))))


def kept(r):
    if not KEPT.exists():
        r.stop("no kept state")
        return
    to = e2e.CONFIG / "savestates" / "e2e-r99-taking.fosave"
    shutil.copyfile(str(KEPT), str(to))
    r.cheats(GodMode=True, NoEnemies=True)
    mark = r.mark()
    r.g.run("restore e2e-r99-taking", "wait 2", timeout=600)
    lines = pointlines(r.said(mark))
    r.read("the swollen state (%d bytes) loaded: %s" % (KEPT.stat().st_size, lines), "a line with '-> 2'", " ".join(lines) or None, lambda v: "-> 2" in v)
    r.read("the lists after it", "2 each", [v[0] for v in lengths(r, (G,)).values()] or None, lambda v: set(v) == {"2"})
    r.read("a new capture right after, bytes", "under 1000000", size(r, "kept"), lambda v: v < 1000000)


def at_plot(key, kind, plot):
    """Is this key of lengths() the class at that plot (the save has floors of its own elsewhere)?"""
    c, at = key.split("@")
    x, z = (float(v) for v in at.split(","))
    return c == kind and math.hypot(x - PLOTS[plot][0], z - PLOTS[plot][1]) <= 9


def pictures(r, tag, kinds):
    b = r.shared("buildings")
    for k in kinds:
        r.g.run(*b.look_at(*PLOTS[k], back=11))
        r.shot("%s-%s" % (tag, k))


# --- the raft, on the water -----------------------------------------------------------------------------


def raft_built(r):
    """The large raft put on the sea and finished, as round 38 does the small one. "" or what went wrong."""
    b, p = r.shared("buildings"), r.shared("buildings").probe
    a = r.g.run("tp %.0f %.0f %.0f 0" % SEA, "wait 1.2", p("Make", "RaftEx"), "wait 0.5", p("Place"), "wait 0.5", p("Build", SEA[0], SEA[2], 30), "wait 2", errors_ok=True, timeout=120)
    bad = [x.error or b.said(x) for x in a if x.cmd.startswith("call ") and (x.error or b.said(x).startswith("FAIL"))]
    return "; ".join(bad)


def raft_now(r, tag):
    """(lengths of its lists, how many parts of it are drawn). It drifts, so its place says nothing. None when no raft with lists floats there."""
    b = r.shared("buildings")
    r.g.run("tp %.0f %.0f %.0f 0" % SEA, "wait 2")
    lists = [(v[0], v[2]) for v in lengths(r, ("RaftArchitect",), 60).values()]
    drawn = b.listed(r, tag + "-Raft", SEA[0], SEA[2], 40) or []
    parts = len([t for t in drawn if t.sort == "mesh" and "Raft" in t.root and "uilt" in t.root])
    r.shot(tag + "-Raft")
    return (lists, parts) if lists and parts else None


# --- what of a building looks otherwise -----------------------------------------------------------------


ROLL, OFF = 6.0, 0.25    # degrees, metres


def rolled(all_blueprints, t, o):
    """Is `o` the thing `t` lying a little otherwise: at its place, as large, turned about one of its own axes or not at all? The game lays a
    building's logs anew, each with a turn of its own, when it builds it at a load (seen in v0.24.529's gate; by the tester's reading)."""
    if (t.sort, t.mesh, t.verts, t.root) != (o.sort, o.mesh, o.verts, o.root) or e2e.dist(t.p, o.p) > OFF:
        return False
    if any(abs(abs(a) - abs(b)) > 0.03 * max(abs(a), 0.05) for a, b in zip(t.s, o.s)):
        return False
    one = (1.0, 1.0, 1.0)
    dots = [abs(sum(x * y for x, y in zip(p, q))) for p, q in zip(all_blueprints.shape(t.q, one), all_blueprints.shape(o.q, one))]
    return max(dots) >= math.cos(math.radians(ROLL))


def otherwise(b, was, now, roots, loaded):
    """(faults, logs lying otherwise, other levels of detail) of a building's own parts, `roots` being the names it stands under. After a load
    that built it anew (`loaded`) a log may lie rolled. A thing gone with another of the same building at its place is its near or far look."""
    was, now = [t for t in was if t.root in roots], [t for t in now if t.root in roots]
    d = [x for x in b.ALL.differences(was, now) if x[0] in b.WRONG]
    levels, rolls, left = 0, 0, []
    came = [x for x in d if x[0] == "too much"]
    for x in d:
        if x[0] != "missing":
            continue
        twin = next((c for c in came if c[1].root == x[1].root and c[1].sort == x[1].sort and (c[1].mesh, c[1].verts) != (x[1].mesh, x[1].verts) and e2e.dist(c[1].p, x[1].p) <= 0.05), None)
        if twin is None:
            left.append(x)
        else:
            came.remove(twin)
            levels += 1
    left += came
    free = list(now)
    for x in [x for x in d if x[0] not in ("missing", "too much")]:
        twin = next((o for o in free if rolled(b.ALL, x[1], o)), None) if loaded and x[0] in ("moved", "turned") else None
        if twin is None:
            left.append(x)
        else:
            free.remove(twin)
            rolls += 1
    return left, rolls, levels


def full_load(r, name):
    """The world as it is now, captured and loaded with a scene load: the game builds every building anew."""
    g = r.g
    g.run("capture " + name, "wait 0.5", timeout=300)
    mark = r.mark()
    g.run("restore %s load" % name, timeout=300)
    r.log.wait(r"Load \d+ finished", mark, 150, "the Full load")
    g.run("wait 3")
    r.cheats(GodMode=True, NoEnemies=True)


def kinds(r):
    s, b, x, g = r.shared("side_by_side"), r.shared("buildings"), r.shared("replays"), r.g
    b.clean(r)
    bad, own = {}, {}

    def before(r):
        for k, at in PLOTS.items():
            w = b.put(r, k, *at, back=11, reach=14)
            if w:
                bad[k] = w
                continue
            # Its own parts stand under the names that came with it.
            had, has = [collections.Counter(t.root for t in b.ALL.things((r.folder / (n + ".txt")).read_text(encoding="utf-8"))) for n in ("plot-before", "plot-after")]
            own[k] = {n for n in has if has[n] > had[n] and b.MADE.search(n) and n.startswith("Ex_")}   # a rack of the save close by comes nearer, no part of it
        for c, k in (("FloorArchitect", "Floor"), ("RoofArchitect", "Roof")):
            g.run(*b.look_at(*PLOTS[k], back=11))     # from the last plot the roof is over 60 m off, too far for b.of: no hole came (v0.24.529's gate)
            found = b.of(r, c, *PLOTS[k], 9)[:1]
            if not found:
                print("no %s at the %s's plot" % (c, k))
            for h, p in found:
                m = s.PLACE.search("\n".join(g.run("get %s %s._multiPointsPositions[0]" % (h, c), errors_ok=True)[0].lines))
                a = g.run("call %s %s.AddSquareHole %.2f,%.2f,%.2f 0 1.5,1.5" % (h, c, PLOTS[k][0], float(m.group(2)) if m else p[1], PLOTS[k][1]),
                          "call %s %s.OnHolePlaced" % (h, c), "wait 1.5", errors_ok=True)
                print("hole in the %s: %s" % (k, [(q.lines, q.error) for q in a]))
        w = raft_built(r)
        if w:
            bad["RaftEx"] = w
        print("NOT BUILT:", bad, "stand under:", own)
        # A hole added so is drawn only once the game builds the floor anew: the start has to show it already.
        full_load(r, "e2e-r99-holes")
        f = x.first(r)
        return ["tp %.2f %.2f %.2f 270" % (f.X, f.Y + 0.2, f.Z), "wait 1"]
    s.film(r, KINDS_ID, [(1.5, ("wait 1",), None)], state={"hands": True, "prepare": before})
    if not own:
        r.stop("nothing was built in this play (a run kept from an earlier one): remove %s and play it again" % KINDS_ID)
    good = [k for k in PLOTS if k not in bad]
    raft0 = raft_now(r, "k0")
    g.run(*b.look_at(*PLOTS["Floor"], back=11))
    first = lengths(r, CLASSES)
    print("LENGTHS first:", first, "the raft:", raft0)
    r.read("built: %s; not built" % ", ".join(good), "none", str(bad or "none"), lambda v: v == "none")
    r.read("holes in the floor and the roof", "1 each", [[v[2] for k, v in first.items() if at_plot(k, c, p)] for c, p in (("FloorArchitect", "Floor"), ("RoofArchitect", "Roof"))] if first else None,
           lambda v: all("1" in one for one in v))
    pictures(r, "k0", good)
    look0 = {k: b.listed(r, "k0-" + k, *PLOTS[k], 9) for k in good}
    r.look("the holes in the floor and the roof are open, the raft floats", "k0-Floor", "k0-Roof", "k0-Raft")
    if raft0 is None:
        r.by_hand("no raft with lists floats at (%.0f, %.0f, %.0f): build a large raft by hand and cut a hole in it, RESTART and WATCH beside it, then read `_multiPointsPositions` and `_holes` of its RaftArchitect: the same lengths" % SEA)

    def same(tag, loaded, picture=True):
        raft = raft_now(r, tag) if raft0 else None
        g.run(*b.look_at(*PLOTS["Floor"], back=11))
        now = lengths(r, CLASSES)
        points = lambda d: {k: (v[0], v[2]) for k, v in d.items()}
        off = {k: (points(first).get(k), points(now).get(k)) for k in set(first) | set(now) if points(first).get(k) != points(now).get(k)}
        print("LENGTHS %s: %s, the raft: %s" % (tag, now, raft))
        r.read("%s: lists whose length differs (before, now)" % tag, "none", str(off or "none") if first and now else None, lambda v: v == "none")
        if raft0:
            r.read("%s: the raft's lists and how many parts of it are drawn (before, now)" % tag, "the same", (raft0, raft) if raft else None, lambda v: v[0] == v[1])
        faults = {}
        for k in good:
            g.run(*b.look_at(*PLOTS[k], back=11))
            t = b.listed(r, "%s-%s" % (tag, k), *PLOTS[k], 9)
            mine = [u for u in look0[k] or [] if u.root in own[k]]
            if not t or not mine:
                faults[k] = None
            else:
                left, rolls, levels = otherwise(b, look0[k], t, own[k], loaded)
                faults[k] = len(left)
                print("%s, %s: %d parts, %d otherwise (%s), %d logs rolled or shifted a little, %d in another level of detail" % (tag, k, len(mine), len(left), b.ALL.line_of(left) if left else "-", rolls, levels))
            if picture:
                r.shot("%s-%s" % (tag, k))
        r.read("%s: parts of each building that look otherwise%s: %s" % (tag, ", a log rolled where it lies aside" if loaded else "", faults), "0 each",
               list(faults.values()) if faults and None not in faults.values() else None, lambda v: set(v) == {0})
        if picture:
            for i in range(0, len(good), 4):
                r.look("%s against the first: %s" % (tag, ", ".join(good[i:i + 4])), *[n for k in good[i:i + 4] for n in ("k0-" + k, "%s-%s" % (tag, k))])
            if raft0:
                r.look("%s against the first: the raft" % tag, "k0-Raft", tag + "-Raft")
    mark = r.mark()
    for i in range(3):
        g.run("restart " + KINDS_ID, "wait 1.5", timeout=300)
    if x.first(r).holding(g):
        x.first(r).move(g)
    same("restart3", False, False)
    for i in range(2):
        x.watch(r, KINDS_ID)
        g.run("wait 1.5")
        x.leave(r)
        g.run("wait 1")
    same("watch2", False, False)
    full_load(r, "e2e-r99-full")
    same("full", True)
    slot_trip(r)
    same("slot", True)
    print("LINES KINDS\n" + "\n".join(pointlines(r.said(mark))))


STEPS = [("gate", "RESTART 1 to 10, WATCH 1 to 6 with a gate", ["T-2648"], gate, True),
         ("slot", "the gate turns, after a slot too", ["T-2648"], slot, True),
         ("kept", "a kept swollen state", ["T-2648"], kept, True),
         ("kinds", "one of each kind with lists", ["T-2648"], kinds, True)]
