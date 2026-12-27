"""T-2138's gate: the menu and a blueprint in a run, load times, what a Quick load puts back, own buildings after a replay. play-round.py 99 [--alone]"""
import re

import e2e

NAME = "gate of v0.24.523"
FILES = "both"
QUICK, FULL, RIDE, RAFTY = "e2e-r99-quick", "e2e-r99-full", "e2e-r99-ride", "e2e-r99-raft"
CHECK = "call static:ForestOverlay.Game.WakeNotes Check"
PLOT, SEA = (618.0, -711.0), (690.0, 44.0, -320.0)
GHOST = (630.0, -700.0)


def tools(r):
    return r.shared("replays"), r.shared("side_by_side"), r.shared("buildings"), r.g


def check(r, when):
    said = " ".join(r.g.run(CHECK, errors_ok=True)[0].lines)[:900]
    m = re.search(r"(\d+) of (\d+) same", said)
    r.read("WakeNotes, " + when, "all the same", said, lambda v: bool(m) and m.group(1) == m.group(2))


def lines(r, mark, *words):
    return [l.split("]", 1)[-1].strip() for l in r.said(mark).splitlines() if any(w in l for w in words)]


def times(r):
    x, s, b, g = tools(r)
    x.calm(r)
    f = x.first(r)
    y = x.calm(r)
    x.clock(r).make_state(r, QUICK + "-t", (f.X, y, f.Z), hands=True, start="manual")
    for i in range(3):
        m = r.mark()
        g.run("restart %s-t" % QUICK, "wait 2", timeout=300)
        print("TIME quick", i, [l[:170] for l in lines(r, m, "done in")])
    for i in range(3):
        m = r.mark()
        g.run("restore %s-t-src load" % QUICK, "wait 2", timeout=300)
        print("TIME full", i, [l[:170] for l in lines(r, m, "done in", "Load timing: game timer", "finished")])
    r.read("three quick and three full loads were timed (log.txt, TIME)", "done", "done", lambda v: True)


def menu_run(r, sid, load):
    x, s, b, g = tools(r)
    b.clean(r)

    def acts_ghost(r, out):
        out["ghost"] = b.put(r, "LeafShelter", *GHOST, back=4, finish=False)
        b.up_to(GHOST, b.COUNT, sid[8:] + "-count", backs=(4, 3.5, 3, 2.5, 2, 1.6, 1.2))(r, out)

    def menu(r, out):
        g.run("press Esc", "wait 1.2")
        out["menu"] = x.paused_menu(r)
        s.moment(r, out, sid[8:] + "-menu")
        g.run("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 1")
    out = s.film(r, sid, [(1.5, acts_ghost, None), (0, menu, None), (0, ("wait 0.5",), "end-" + sid[8:])], state={"hands": True, "load": load})
    if "menu" in out and (out["ghost"] or not out["menu"]):
        r.stop("the run has no blueprint or no menu: %s, %s" % (out["ghost"], out["menu"]))
    return out


def look(r, sid, out, tag):
    x, s, b, g = tools(r)
    mark = s.show(r, sid)
    s.beside(r, out, (sid[8:] + "-count", sid[8:] + "-menu"), "%s: the count over the blueprint and the menu as in the run" % tag, crop=None, tag=tag)
    check(r, "during the replay, " + tag)
    s.over(r, mark)
    for l in lines(r, mark, "Replay start:"):
        print("REPLAYSTART", tag, l)
    bad = lines(r, mark, "made as the replay begins", "xception", "Way-finding", "were not found")
    r.read("%s: lines of a late copy, an exception, way-finding" % tag, "none", bad[:4], lambda v: v == [])
    r.look("%s: the own game after it" % tag, r.shot("after-" + tag))


def menu(r):
    x, s, b, g = tools(r)
    out = menu_run(r, QUICK, False)
    look(r, QUICK, out, "quick")
    r.window(1920, 1080)
    look(r, QUICK, out, "quick-1080")


def menu_full(r):
    x, s, b, g = tools(r)
    out = menu_run(r, FULL, True)
    look(r, FULL, out, "full")
    t = r.shared("20_typed_line")
    mark = r.mark()
    x.ask(r, FULL)
    t.key(r, t.ESC, wait=0.1)
    g.run("wait 14")
    said = x.ending(r, mark)
    r.read("ESC while the Full load start loads: cancelled, no replay on", "True, False", [any("cancelled" in l for l in said), x.on(r)], lambda v: v == [True, False])
    look(r, FULL, out, "after-esc")
    check(r, "after a Full load")


def spot_of(r, kind, metres=60):
    s = r.shared("side_by_side")
    return {h: p for h, p in s.nearest(r, kind, metres)}


def rides(r):
    x, s, b, g = tools(r)
    b.clean(r)
    b.must(r, "LogSled", *PLOT, back=8)
    check(r, "after a building was put up")
    f = x.first(r)
    kinds = ("activateSledPush", "PickUp", "Fish", "lb_Bird")
    x.clock(r).make_state(r, RIDE, (f.X, f.Y, f.Z), hands=True, start="manual")
    g.run("restart " + RIDE, "wait 2", timeout=300)
    near = lambda: b.of(r, "activateSledPush", *PLOT, 25)
    sticks = lambda: sorted(tuple(round(v, 1) for v in p) for _, p in s.nearest(r, "PickUp", 40))
    was, st = near()[0][1], sticks()
    h = near()[0][0]
    root = "get %s Transform.root.position" % h
    r0 = " ".join(g.run(root)[0].lines)
    g.run("tp %.1f %.1f %.1f" % (was[0], was[1] + 1, was[2] - 2), "call %s activateSledPush.enableSled" % h, "wait 2", "axis Vertical 1 3", "wait 3.5", "press Take", "wait 1.5", errors_ok=True)
    taken = s.nearest(r, "PickUp", 40)[:2]
    for k, _ in taken:
        g.run("destroy " + k, errors_ok=True)
    moved, st2 = near(), sticks()
    r.shot("sled-moved")
    g.run("restart " + RIDE, "wait 2", timeout=300)
    now, st3 = near(), sticks()
    r.read("a sled moved, then a Quick load: metres moved, metres from its place after", "over 2; under 0.3",
           [round(e2e.dist(was, moved[0][1]), 2) if moved else None, round(e2e.dist(was, now[0][1]), 2) if now else None], lambda v: v[0] is not None and v[0] > 2 and v[1] is not None and v[1] < 0.3)
    r.read("sticks near: at the capture, two destroyed, after the Quick load", "the first and last alike", [len(st), len(st2), len(st3), st == st3], lambda v: v[3])
    r.look("the sled back on its place", r.shot("sled-back"))
    stands = b.of(r, "BuildingHealth", *PLOT, 25)
    print("smashed", b.smash(r, *PLOT, within=25), stands[:1])
    g.run("wait 3")
    check(r, "after a building was broken")
    g.run("restart " + RIDE, "wait 2", timeout=300)
    r.read("the sled after it was broken and a Quick load", "one, at its place", [len(near()), round(e2e.dist(was, near()[0][1]), 2) if near() else None], lambda v: v[0] >= 1 and v[1] < 0.3)


def raft(r):
    x, s, b, g = tools(r)
    X, Y, Z = SEA
    r.cheats(GodMode=True, NoEnemies=True)
    g.run("tp %.0f %.0f %.0f 0" % SEA, "wait 1.2", b.ALL.probe("Make", "Raft"), "wait 0.5", b.ALL.probe("Place"), "wait 0.3", b.ALL.probe("Build", X, Z, 24), "wait 3", errors_ok=True, timeout=60)

    def where():
        found = s.nearest(r, "RaftPush", 80)
        m = s.PLACE.search("\n".join(g.run("get %s RaftPush._raft.transform.position" % found[0][0], errors_ok=True)[0].lines)) if found else None
        return (found[0][0], tuple(float(v) for v in m.groups())) if m else (None, None)
    h, _ = where()
    if not h:
        r.stop("no raft floats")
    g.run("capture %s-src" % RAFTY, "wait 1", timeout=240)
    was = where()[1]
    g.run("set %s RaftPush._raft.transform.position %.2f,%.2f,%.2f" % (h, was[0] + 9, was[1], was[2] + 6), "wait 1", errors_ok=True)
    moved = where()[1]
    g.run("restore %s-src" % RAFTY, "wait 0.5", timeout=240)
    now = where()[1]
    flat = lambda a, c: round(e2e.dist((a[0], 0, a[2]), (c[0], 0, c[2])), 2) if a and c else None
    r.read("a raft moved, then a Quick load: metres moved, metres from its place after", "over 5; under 1", [flat(was, moved), flat(was, now)], lambda v: None not in v and v[0] > 5 and v[1] < 1)
    r.look("the raft on its place", r.shot("raft-back"))


def cave(r):
    x, s, b, g = tools(r)
    d = r.shared("14_cave_doors")
    x.calm(r)
    d.walk_in(r)
    d.through(r)
    g.run("wait 3")
    check(r, "in a cave")


def crate(r):
    x, s, b, g = tools(r)
    x.calm(r)
    found = s.nearest(r, "BreakCrate", 3000)
    if not found:
        r.stop("no crate on land")
    at = found[0][1]
    g.run(*s.before_it(at, 3, 10), "wait 2")
    g.run("capture e2e-r99-crate-src", "wait 1", timeout=240)
    look_ = lambda n: b.listed(r, n, at[0], at[2], 4)
    n = lambda: len(s.nearest(r, "BreakCrate", 6))
    one, pic = n(), r.shot("crate-1")
    h = s.nearest(r, "BreakCrate", 6)[0][0]
    g.run("call %s BreakCrate.ExplosionReal" % h, "wait 3", errors_ok=True)
    two, pic2 = n(), r.shot("crate-2")
    g.run("restore e2e-r99-crate-src", "wait 2", timeout=240)
    r.read("crates near: at the capture, one broken, after the Quick load", "n, fewer, n", [one, two, n()], lambda v: v[0] == v[2] > v[1])
    r.look("the crate whole, broken, whole again", pic, pic2, r.shot("crate-3"))


def stalag(r):
    """In the cave of the round's door: one stalagmite of the game's pool broken, then a Quick load."""
    x, s, b, g = tools(r)
    d = r.shared("14_cave_doors")
    x.calm(r)
    d.walk_in(r)
    d.through(r)
    g.run("wait 3")
    seen = lambda: [p for _, p in s.nearest(r, "BreakCrate", 80, "stalagmite")]
    if not seen():
        r.stop("no stalagmite near the door")
    g.run("capture e2e-r99-stal-src", "wait 1", timeout=240)
    one = sorted(seen())
    h = s.nearest(r, "BreakCrate", 80, "stalagmite")[0][0]
    g.run("call %s BreakCrate.ExplosionReal" % h, "wait 1", errors_ok=True)
    two = sorted(seen())
    g.run("restore e2e-r99-stal-src", "wait 3", timeout=240)
    three = sorted(seen())
    r.read("stalagmites near: at the capture, one broken, after the Quick load; all at the same places", "n, n-1, n, True", [len(one), len(two), len(three), one == three], lambda v: v[1] == v[0] - 1 and v[2] == v[0] and v[3])


def own(r):
    x, s, b, g = tools(r)
    x.run_of(r, QUICK + "-o")
    b.clean(r)
    for kind, at in (("LeafShelter", PLOT), ("LogCabin", (650.0, -716.0))):
        w = b.put(r, kind, *at, back=9, reach=10)
        print("own", kind, w or "built")
    g.run(*b.look_at(*PLOT, back=9))
    before, p1 = b.listed(r, "own-before", *PLOT, 8), r.shot("own-before")
    mark = r.mark()
    x.watch(r, QUICK + "-o")
    g.run("wait 1")
    hid = b.listed(r, "own-hidden", *PLOT, 8)
    x.leave(r)
    g.run(*b.look_at(*PLOT, back=9))
    after, p2 = b.listed(r, "own-after", *PLOT, 8), r.shot("own-after")
    made = lambda l: len([t for t in l or [] if b.MADE.search(t.root)])
    r.read("the parts drawn of the own shelter: before, in the replay, after it", "many, 0 or fewer, as before", [made(before), made(hid), made(after)], lambda v: v[0] > 0 and v[2] == v[0] and v[1] < v[0])
    r.look("the own shelter before the replay and after it", p1, p2)
    d = r.shared("35_fights")
    d.awake(r)
    g.run(b.ALL.probe("Stand", PLOT[0] + 5, PLOT[1] + 7, 180), "wait 1")
    r.shared("run_report").spawn(r, "male", 5)
    for _ in range(12):
        g.run("wait 1.5")
        got = d.bodies(r)
        if got:
            break
    if not got:
        r.stop("no cannibal came")
    h, way = got[0][0], []
    g.run(b.ALL.probe("Stand", PLOT[0], PLOT[1] - 9, 0), "wait 0.2")
    d.angry(r)
    for i in range(24):
        q = s.PLACE.search(" ".join(g.run("wait 0.4", "get %s Transform.position" % h, errors_ok=True)[1].lines))
        if q:
            way.append(tuple(round(float(v), 1) for v in q.groups()))
        if i in (3, 8, 14):
            r.shot("walk-%d" % i)
    print("WAY plot", PLOT, way)
    r.look("a cannibal comes from behind the shelter: its way is in log.txt (WAY)", "walk-3", "walk-8", "walk-14")
    bad = lines(r, mark, "Way-finding", "xception")
    r.read("way-finding warnings and exceptions since WATCH", "none", bad[:4], lambda v: v == [])


STEPS = [("t", "load times", ["T-2616"], times, False), ("m", "menu and blueprint, Quick start, two sizes", ["T-2616"], menu, False), ("r", "sled, sticks", ["T-2616"], rides, False),
         ("w", "raft", ["T-2616"], raft, False), ("k", "crate", ["T-2616"], crate, False), ("s", "stalagmite", ["T-2616"], stalag, False), ("c", "cave", ["T-2616"], cave, False), ("o", "own buildings, a cannibal", ["T-2617"], own, False),
         ("f", "menu and blueprint, Full start, ESC", ["T-2616"], menu_full, True)]
LEFT = {}
