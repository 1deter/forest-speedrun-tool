"""Round 99, a tester's own (T-2648): the lists of points a building saves keep their length through RESTART, WATCH, loads
and a slot. Played by scripts/play-round.py, --alone for the times. Steps gate, kept, slot, kinds."""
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
CLASSES = ("FloorArchitect", "RoofArchitect", "FoundationArchitect", "StairsArchitect", "StairsArchitect2", "DockArchitect",
           "WallChunkArchitect", "RaftArchitect", "CoasterArchitect")
PLOTS = {"Floor": (636, -711), "Roof": (654, -711), "Foundation": (618, -711), "Stairs": (600, -711),
         "Dock": (636, -731), "WallEx": (654, -731), "RaftEx": (612, -740), "Coaster": (586, -731)}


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
    to = e2e.CONFIG / "savestates" / "e2e-r99-taking.fosave"
    shutil.copyfile(str(KEPT), str(to))
    r.cheats(GodMode=True, NoEnemies=True)
    mark = r.mark()
    r.g.run("restore e2e-r99-taking", "wait 2", timeout=600)
    lines = pointlines(r.said(mark))
    r.read("the swollen state (%d bytes) loaded: %s" % (KEPT.stat().st_size, lines), "a line with '-> 2'", " ".join(lines) or None, lambda v: "-> 2" in v)
    r.read("the lists after it", "2 each", [v[0] for v in lengths(r, (G,)).values()] or None, lambda v: set(v) == {"2"})
    r.read("a new capture right after, bytes", "under 1000000", size(r, "kept"), lambda v: v < 1000000)


def pictures(r, tag, kinds):
    b = r.shared("buildings")
    for k in kinds:
        r.g.run(*b.look_at(*PLOTS[k], back=11))
        r.shot("%s-%s" % (tag, k))


def kinds(r):
    s, b, x, g = r.shared("side_by_side"), r.shared("buildings"), r.shared("replays"), r.g
    b.clean(r)
    bad = {}

    def before(r):
        for k, at in PLOTS.items():
            w = b.put(r, k, *at, back=11, reach=14)
            if w:
                bad[k] = w
        for c, k in (("FloorArchitect", "Floor"), ("RoofArchitect", "Roof")):
            for h, p in b.of(r, c, *PLOTS[k], 9)[:1]:
                cut = g.run("get %s %s._multiPointsPositions[0]" % (h, c), errors_ok=True)[0]
                y = (s.PLACE.search("\n".join(cut.lines)) or [0, 0, p[1], 0])
                y = float(y.group(2)) if hasattr(y, "group") else p[1]
                a = g.run("call %s %s.AddSquareHole %.2f,%.2f,%.2f 0 1.5,1.5" % (h, c, PLOTS[k][0], y, PLOTS[k][1]),
                          "call %s %s.OnHolePlaced" % (h, c), "wait 1.5", errors_ok=True)
                print("hole in the %s: %s" % (k, [(q.lines, q.error) for q in a]))
        print("NOT BUILT:", bad)
        f = x.first(r)
        return ["tp %.2f %.2f %.2f 270" % (f.X, f.Y + 0.2, f.Z), "wait 1"]
    s.film(r, KINDS_ID, [(1.5, ("wait 1",), None)], state={"hands": True, "prepare": before})
    good = [k for k in PLOTS if k not in bad]
    first = lengths(r, CLASSES)
    print("LENGTHS first:", first)
    r.read("built: %s; not built" % ", ".join(good), "none", str(bad or "none"), lambda v: v == "none")
    r.read("holes in the floor and the roof", "1 each", [[v[2] for k, v in first.items() if k.startswith(c + "@")] for c in ("FloorArchitect", "RoofArchitect")], lambda v: v == [["1"], ["1"]])
    pictures(r, "k0", good)
    look0 = {k: b.listed(r, "k0-" + k, *PLOTS[k], 9) for k in good}

    def same(tag, picture=True):
        now = lengths(r, CLASSES)
        points = lambda d: {k: (v[0], v[2]) for k, v in d.items()}
        off = {k: (points(first).get(k), points(now).get(k)) for k in set(first) | set(now) if points(first).get(k) != points(now).get(k)}
        print("LENGTHS %s: %s" % (tag, now))
        r.read("%s: lists whose length differs (before, now)" % tag, "none", str(off or "none"), lambda v: v == "none")
        looks = {}
        for k in good:
            g.run(*b.look_at(*PLOTS[k], back=11))
            t = b.listed(r, "%s-%s" % (tag, k), *PLOTS[k], 9)
            looks[k] = None if t is None or look0[k] is None else len([d for d in b.ALL.differences(look0[k], t) if d[0] in b.WRONG and b.MADE.search(d[1].root)])
            if picture:
                r.shot("%s-%s" % (tag, k))
        r.read("%s: things that look otherwise, per building" % tag, "0 each", str(looks), lambda v: not None in looks.values() and set(looks.values()) == {0})
        if picture:
            for i in range(0, len(good), 4):
                r.look("%s against the first: %s" % (tag, ", ".join(good[i:i + 4])), *[n for k in good[i:i + 4] for n in ("k0-" + k, "%s-%s" % (tag, k))])
    mark = r.mark()
    for i in range(3):
        g.run("restart " + KINDS_ID, "wait 1.5", timeout=300)
    if x.first(r).holding(g):
        x.first(r).move(g)
    same("restart3", False)
    for i in range(2):
        x.watch(r, KINDS_ID)
        g.run("wait 1.5")
        x.leave(r)
        g.run("wait 1")
    same("watch2", False)
    g.run("capture e2e-r99-full", "wait 0.5", timeout=300)
    m2 = r.mark()
    g.run("restore e2e-r99-full load", timeout=300)
    r.log.wait(r"Load \d+ finished", m2, 150, "the Full load")
    g.run("wait 3")
    r.cheats(GodMode=True, NoEnemies=True)
    same("full")
    slot_trip(r)
    same("slot")
    print("LINES KINDS\n" + "\n".join(pointlines(r.said(mark))))


STEPS = [("gate", "RESTART 1 to 10, WATCH 1 to 6 with a gate", ["T-2648"], gate, True),
         ("slot", "the gate turns, after a slot too", ["T-2648"], slot, True),
         ("kept", "a kept swollen state", ["T-2648"], kept, True),
         ("kinds", "one of each kind with lists", ["T-2648"], kinds, True)]
