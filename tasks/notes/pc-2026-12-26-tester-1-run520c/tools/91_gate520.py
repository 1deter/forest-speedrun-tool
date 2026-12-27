"""The gate of v0.24.520 (T-2129): T-2606.md 2, T-2600.md 2, T-2607.md 5. play-round.py 91 --only sticks bushes ; --only breaks"""
import math
import re

import e2e

NAME = "v0.24.520: sticks after a RESTART, bushes walked into, what falls from a break"
FILES = "both"
SAPLING = (448.7, 75.0, 109.6)
BEND = "touchBendingCollisionGS"
A, B, C = (636.0, -711.0), (654.0, -711.0), (618.0, -711.0)


def lib(r):
    return r.shared("replays")


def side(r):
    return r.shared("side_by_side")


def still(r):
    sticks(r, False)


def sticks(r, near=True):
    s, x, g = side(r), lib(r), r.g
    x.calm(r)
    g.run("tp %.2f %.2f %.2f 270" % (SAPLING[0], SAPLING[1] + 1, SAPLING[2]), "wait 4")
    found = s.nearest(r, "CutBush2", 40, "Sapling")
    if not found:
        r.stop("no sapling with a near view")
    h, at = found[0]
    g.run(*s.before_it(at), "wait 2")
    again = [f for f in s.nearest(r, "CutBush2", 12, "Sapling") if e2e.dist(f[1], at) < 0.5]
    r.shot("sapling-stands")
    g.run("call %s CutBush2.CutDown" % (again or found)[0][0], "wait 3", errors_ok=True)
    lie = lambda: len([f for f in s.nearest(r, "PickUp", 9, "Stick") if e2e.dist(f[1], at) < 4])
    r.read("sticks by the cut sapling", "2", lie(), lambda v: v == 2)
    def around(when):
        q = s.nearest(r, "PickUp", 300, "Stick", 600)
        print("STICKS", when, len(q), [e2e.fmt(p) for _, p in q[:14]])
    around("cut")
    me = x.here(r)
    x.clock(r).make_state(r, "e2e-r91-sticks%d" % near, (me[0], me[1], me[2]))
    r.read("sticks after the capture", "2", lie(), lambda v: v == 2)
    around("captured")
    pile = [f[1] for f in s.nearest(r, "PickUp", 9, "Stick") if e2e.dist(f[1], at) < 4]
    pile = pile[0] if pile else at
    close = lambda: g.run("axis Vertical 1 0.2", "wait 0.6", *s.before_it(pile, 1.6, 40), "wait 1")
    if near:   # he steps up to them after the capture
        close()
        print("PILE after the step up", [e2e.fmt(f[1]) for f in s.nearest(r, "PickUp", 9, "Stick")[:4]])
    r.shot("sticks-before")
    g.run("tp %.2f %.2f %.2f 270" % (me[0], me[1] + 1, me[2] + 60), "wait 80", timeout=120)
    g.run("tp %.2f %.2f %.2f 270" % (me[0], me[1] + 0.2, me[2]), "wait 3")
    r.read("80 s and 60 m off later, back: sticks (the game cleared them away)", "0", str(lie()), lambda v: v == "0")
    around("gone")
    r.shot("sticks-gone")
    mark = r.mark()
    g.run("select e2e-r91-sticks%d" % near, "restart e2e-r91-sticks%d" % near, "wait 3", timeout=300)
    seen = []
    for again in range(3):   # 1 of 2 plays had none at 3 s: how long, and does it stay so
        if again:
            g.run("select e2e-r91-sticks%d" % near, "restart e2e-r91-sticks%d" % near, "wait 3", timeout=300)
        for _ in range(3):
            seen.append(lie())
            g.run("wait 2")
    r.read("after each of three RESTARTs, at 3, 5 and 7 s: sticks", "2 each", seen, lambda v: set(v) == {2})
    print("KEEPERS", re.findall(r"(?:PickupKeeper|NatureKeeper|Savestate after)[^\r\n]*", r.said(mark)))
    said = re.findall(r"PickupKeeper: [^\r\n]*lie for a minute[^\r\n]*", r.said(mark))
    r.read("the log's line", "2 of them put back", said and said[-1], lambda v: "of them put back" in v)
    around("again")
    close()
    r.look("the sticks lie, are gone, lie again after RESTART", "sticks-before", "sticks-gone", r.shot("sticks-again"))


# --- bushes ---------------------------------------------------------------------------------------------------


def bounce(timer, lasts=5.0):
    """The game's sway by its time with somebody inside, the model of BushWalkTests.cs."""
    if timer >= lasts:
        return 1.0
    k = math.sqrt(max(timer, 0) / lasts)
    return math.sin(timer * 10 / lasts) / (timer + 1.25) * 8 * (1 - k) + k


def lies(r, at):
    """(degrees off upright, the way it leans in degrees, strength, timer) of the bush at that place."""
    s, g = side(r), r.g
    f = [q for q in s.nearest(r, BEND, 30) if e2e.dist(q[1], at) < 0.5]
    if not f:
        return None
    b = g.run(*["get %s %s.%s" % (f[0][0], BEND, n) for n in ("intialTouchForce", "stiffness", "duration", "timer", "axis.x", "axis.z")], errors_ok=True)
    v = [s.number(q) for q in b]
    if None in v:
        print("bush not read", [q.lines or q.error for q in b])
        return None
    return [round(v[0] * v[1] * bounce(v[3], v[2] or 5.0), 1), round(math.degrees(math.atan2(v[4], v[5]))), round(v[0], 3), round(v[3], 2)]


def alike(one):
    """As the run: within 4 degrees or a quarter of the lean, to the same side when it leans enough to have one."""
    def ok(v):
        near = abs(v[0] - one[0]) <= max(4, one[0] / 4.0)
        turn = abs((v[1] - one[1] + 180) % 360 - 180)
        return near and (one[0] < 3 or v[0] < 3 or turn <= 25)
    return ok


def pick(r):
    """A bush by itself with level open ground 6 m east of it, and the ground's height there."""
    s, x = side(r), lib(r)
    y, f = x.calm(r), x.first(r)
    all_ = s.nearest(r, BEND, 60, "ush")
    print("bushes:", len(all_), [e2e.fmt(q[1]) for q in all_[:12]])
    for h, p in all_:
        if len([q for q in all_ if e2e.dist(q[1], p) < 5]) > 1:
            continue
        try:
            y = f.ground(r.g, p[0] + 6, p[2], p[1] + 2.4)
            low = f.ground(r.g, p[0] + 2.5, p[2], y)
        except e2e.Fail as e:
            print(e)
            continue
        print('ground', y, low)
        if abs(y - low) < 1.2:
            return p, (p[0] + 6, y, p[2])
    r.stop("no bush by itself with level ground beside it")


def speed(r, start):
    """Metres in one second of W."""
    x, g = lib(r), r.g
    g.run("tp %.2f %.2f %.2f 90" % (start[0], start[1] + 0.2, start[2]), "wait 1.5")
    a = x.here(r)
    g.run("axis Vertical 1 1", "wait 1.6")
    return x.flat(a, x.here(r))


def walk(r, metres, pace):
    if metres > 0.05:
        r.g.run("axis Vertical 1 %.2f" % (metres / pace), "wait %.2f" % (metres / pace + 0.3))


def bushes(r):
    s, x, g = side(r), lib(r), r.g
    at, start = pick(r)
    pace = speed(r, start)
    print("bush", at, "start", start, "pace", pace)
    g.run("tp %.2f %.2f %.2f 270" % (start[0], start[1] + 0.2, start[2]), "wait 3")
    f = [q for q in s.nearest(r, BEND, 30) if e2e.dist(q[1], at) < 0.5]
    rad = s.number(g.run("get %s SphereCollider.radius" % f[0][0], errors_ok=True)[0]) if f else None
    big = s.number(g.run("get %s Transform.lossyScale.x" % f[0][0], errors_ok=True)[0]) if f else None
    edge = (rad or 1.0) * (big or 1.0) + 0.66
    print("trigger", rad, big, "edge at", edge)
    gap = lambda: x.flat(x.here(r), at)

    def told(name):
        def act(r, out):
            s.moment(r, out, name)
            out.setdefault("lies", {})[name] = lies(r, at)
            out.setdefault("told", {})[name] = s.number(g.run(s.elapsed(r))[0])
        return act

    def edge_in(r, out):
        walk(r, gap() - edge + 1.0, pace)
        out["in"] = s.number(g.run(s.elapsed(r))[0])
        g.run("wait 4")

    def stop_short(r, out):
        walk(r, gap() - edge - 1.0, pace)
        g.run("wait 5")
        walk(r, gap() - edge + 1.0, pace)
        g.run("wait 3")

    def inside(r, out):
        walk(r, gap() - edge + 0.8, pace)
        g.run("wait 1")
        walk(r, 1.0, pace)
        g.run("wait 3")

    def through(r, out):
        walk(r, gap() + edge + 3.0, pace)
        p = x.here(r)
        g.run("tp %.2f %.2f %.2f 90" % (p[0], p[1] + 0.05, p[2]), "wait 0.6")     # turned round where he stands
        walk(r, gap() - edge + 1.0, pace)
        g.run("wait 7")
    for name, act, what in (("edge", edge_in, "from 5 m off about 1 m into the bush's edge, stand"), ("short", stop_short, "stop 1 m short, wait 5 s, step in"),
                            ("inside", inside, "in, stop 1 s, 1 m on inside"), ("back", through, "through it, turned 3 m past it, back in, stand 8 s")):
        sid = "e2e-r91-" + name
        out = s.film(r, sid, [(1.0, act, None), (0, told(name), None), (0, ("wait 0.8",), None)], state={"hands": True}, at=start)
        run, t = out["lies"][name], out["told"][name]
        print(name, "the run:", run, "at", t)
        if not run or run[0] < 0.5:
            r._line("NOT READ", what, "the bush lies in the run", str(run))
            continue
        mark = s.show(r, sid)
        s.view(r, "FirstPerson")
        s.played(r, t, 1.5)
        r.read("%s; jump to 1.5 s before, played: degrees, side, strength, timer" % what, str(run), lies(r, at), alike(run))
        r.look(what, "run-" + name, r.shot("bush-" + name))
        if name == "edge":
            came = out["in"]
            for k, lead in enumerate((1.6, 1.2, 0.9, 0.6, 0.4)):
                # paused just before he reaches it, played on; then the same just after he came in
                g.run(*s.stand(r, 0.2))
                stop = max(0.3, came - lead)
                s.played(r, stop, 1.0)
                g.run("wait 1")
                s_t = "call %s._clock.TogglePause" % s.runner(r)
                g.run(s_t, "wait %.2f" % (t - stop), s_t, "wait 0.3", timeout=60)
                r.read("paused at %.1f s (%.1f s before he stands in it), played on" % (stop, lead), str(run), lies(r, at), alike(run))
            g.run(*s.stand(r, 0.2))
            g.run(*s.stand(r, came + 0.1), "wait 3")
            s_t = "call %s._clock.TogglePause" % s.runner(r)
            g.run(s_t, "wait %.2f" % (t - came), s_t, "wait 0.3", timeout=60)
            r.read("a paused jump to just after he came in, 3 s, played on", str(run), lies(r, at), alike(run))
        said = r.said(mark)
        r.read("log: bushes stay upright / not as expected", "0", str(len(re.findall(r"bushes stay upright|not as expected", said))) if "Replay camera: on" in said else None, lambda v: v == "0")
        s.over(r, mark)


# --- the open parts of T-2600.md 2: always walked in -----------------------------------------------------------------


def edge_of(r, at):
    s, g = side(r), r.g
    f = [q for q in s.nearest(r, BEND, 30) if e2e.dist(q[1], at) < 0.5]
    v = [s.number(q) for q in g.run("get %s SphereCollider.radius" % f[0][0], "get %s Transform.lossyScale.x" % f[0][0], errors_ok=True)] if f else [None, None]
    return (v[0] or 1.0) * (v[1] or 1.0) + 0.66


def one_bush(r):
    """(bush, start 6 m east of it, pace, edge), kept for the steps of one play."""
    if not hasattr(one_bush, "is"):
        at, start = pick(r)
        for away in (12, 11, 10, 9):    # the trigger reaches over 4 m, so 6 m off is no walk up to it
            try:
                y = lib(r).first(r).ground(r.g, at[0] + away, at[2], start[1] + 2.4)
            except e2e.Fail as e:
                print(e)
                continue
            if abs(y - start[1]) < 1.5:
                start = (at[0] + away, y, at[2])
                break
        pace = speed(r, start)
        r.g.run("tp %.2f %.2f %.2f 270" % (start[0], start[1] + 0.2, start[2]), "wait 3")
        setattr(one_bush, "is", (at, start, pace, edge_of(r, at)))
        print("BUSH at %s start %s pace %.2f edge %.2f" % getattr(one_bush, "is"))
    return getattr(one_bush, "is")


def now(r):
    return side(r).number(r.g.run(side(r).elapsed(r))[0])


def play_on(r, seconds):
    t = "call %s._clock.TogglePause" % side(r).runner(r)
    r.g.run(t, "wait %.2f" % seconds, t, "wait 0.3", timeout=90)


def told_as(name, at, out, r):
    s = side(r)
    s.moment(r, out, name)
    out["lies"], out["t"] = lies(r, at), now(r)


def short(r):
    """Run up, stop 1 m short, wait 5 s, step in, 2.2 m."""
    s, x, g = side(r), lib(r), r.g
    at, start, pace, edge = one_bush(r)

    def act(r, out):
        walk(r, x.flat(x.here(r), at) - edge - 1.0, pace)
        print("SHORT stands %.2f m before the edge" % (x.flat(x.here(r), at) - edge))
        g.run("wait 5")
        walk(r, 2.2, pace)
        g.run("wait 2")
        print("SHORT stands %.2f m inside" % (edge - x.flat(x.here(r), at)))
        told_as("short", at, out, r)
    out = s.film(r, "e2e-r91-short2", [(1.0, act, None), (0, ("wait 0.8",), None)], state={"hands": True}, at=start)
    mark = s.show(r, "e2e-r91-short2")
    s.view(r, "FirstPerson")
    s.played(r, out["t"], 1.5)
    r.read("stop 1 m short, 5 s, step in; jump to 1.5 s before, played", str(out["lies"]), lies(r, at), alike(out["lies"]))
    r.look("stop short, step in", "run-short", r.shot("bush-short"))
    g.run(*s.stand(r, 0.5))
    s.played(r, out["t"], 5.5)
    r.read("the same, a jump into the 5 s he waits before it, played", str(out["lies"]), lies(r, at), alike(out["lies"]))
    s.over(r, mark)


def far(r):
    """40 m off for 5 s, back to 6 m off, walked in; the paused jump from there to 0.3 s after he came in."""
    s, x, g = side(r), lib(r), r.g
    at, start, pace, edge = one_bush(r)

    def act(r, out):
        g.run("tp %.2f %.2f %.2f 270" % (start[0] + 40, start[1] + 6, start[2]), "wait 4")
        out["off"] = now(r)
        print("FAR %.1f m off at %s" % (x.flat(x.here(r), at), out["off"]))
        g.run("tp %.2f %.2f %.2f 270" % (start[0], start[1] + 0.2, start[2]), "wait 4")
        gap = x.flat(x.here(r), at) - edge
        out["came"] = now(r) + gap / pace
        walk(r, gap + 2.6, pace)
        g.run("wait 4")
        told_as("far", at, out, r)
    out = s.film(r, "e2e-r91-far", [(1.0, act, None), (0, ("wait 0.8",), None)], state={"hands": True}, at=start)
    print("FAR came in at %.2f, read at %.2f" % (out["came"], out["t"]))
    mark = s.show(r, "e2e-r91-far")
    s.view(r, "FirstPerson")
    s.played(r, out["t"], 1.5)
    r.read("the same walk, a common jump to 1.5 s before, played", str(out["lies"]), lies(r, at), alike(out["lies"]))
    g.run(*s.stand(r, 0.5))
    s.played(r, out["t"], out["t"] - out["came"] + 1.0)
    r.read("the same walk, a jump to 1 s before he comes in, played", str(out["lies"]), lies(r, at), alike(out["lies"]))
    for k in range(2):
        g.run(*s.stand(r, out["off"]))
        g.run("wait 1.5", *s.stand(r, out["came"] + 0.3))
        g.run("wait 3")
        paused = lies(r, at)
        play_on(r, out["t"] - out["came"] - 0.3)
        r.read("paused jump from 40 m off to 0.3 s after he came in, 3 s (then: %s), played on" % paused, str(out["lies"]), lies(r, at), alike(out["lies"]))
    r.look("the far jump", "run-far", r.shot("bush-far"))
    s.over(r, mark)


def thicket(r):
    """Several bushes: in, stand, read each; on out of it, 6 s, read each. Then the replay."""
    s, x, g = side(r), lib(r), r.g
    y, f = x.calm(r), x.first(r)
    g.run("tp 594 87 -661 270", "wait 4")     # the only three bushes of this save this close together (LOD_Bush, 900 m round)
    seen = [q for q in s.nearest(r, BEND, 30, "ush", 400)]
    best = None
    for h, p in seen:
        group = [q[1] for q in seen if x.flat(q[1], p) < 4.5]
        if len(group) < 3 or (best and len(group) <= len(best[1])):
            continue
        try:
            top = max(q[0] for q in group) + 7
            y = f.ground(g, top, p[2], p[1] + 2.4)
            away = f.ground(g, min(q[0] for q in group) - 7, p[2], p[1] + 2.4)
        except e2e.Fail as e:
            print(e)
            continue
        print("ground before and behind", y, away, "bush", p)
        if abs(y - 2.35 - p[1]) < 4 and abs(away - 2.35 - p[1]) < 4:
            p = sorted(group)[len(group) // 2]
            best = (p, group, (top, y, p[2]))
    if not best:
        r.stop("no thicket with level ground on both sides among %d bushes" % len(seen))
    mid, group, start = best
    print("THICKET", len(group), "bushes round", e2e.fmt(mid), [e2e.fmt(q) for q in group], "start", e2e.fmt(start))
    pace = speed(r, start)

    def all_(r):
        return [lies(r, q) for q in group]

    def act(r, out):
        walk(r, start[0] - mid[0] - 3.2, pace)       # downhill he goes 3 m further than that
        g.run("wait 3")
        out["mid"] = x.flat(x.here(r), mid)
        s.moment(r, out, "thick-in")
        out["in"], out["t1"] = all_(r), now(r)
        walk(r, x.here(r)[0] - min(q[0] for q in group) + 7.0, pace)
        p = x.here(r)
        g.run("tp %.2f %.2f %.2f 90" % (p[0], p[1] + 0.05, p[2]))      # turned round on the spot, for the picture
        g.run("wait 6")
        s.moment(r, out, "thick-out")
        out["out"], out["t2"] = all_(r), now(r)
    out = s.film(r, "e2e-r91-thicket", [(1.0, act, None), (0, ("wait 0.8",), None)], state={"hands": True}, at=start)
    print("THICKET stood %.1f m from its middle, in %s; out %s" % (out["mid"], out["in"], out["out"]))
    down = [i for i, v in enumerate(out["in"]) if v and v[0] >= 3]
    mark = s.show(r, "e2e-r91-thicket")
    s.view(r, "FirstPerson")
    fine = lambda v: bool(down) and all(v[i] and v[i][0] >= out["in"][i][0] / 2.0 for i in down)
    for lead in (1.5, 4.0):
        s.played(r, out["t1"], lead)
        r.read("thicket, in it, jump to %.1f s before, played: each bush" % lead, str(out["in"]), all_(r), fine)
        if lead < 2:
            r.look("in the thicket", "run-thick-in", r.shot("thick-in"))
    play_on(r, out["t2"] - out["t1"])
    r.read("walked on out of it: each bush, strength and timer", str(out["out"]), all_(r), lambda v: all(a and b and abs(a[2] - b[2]) <= 0.25 for a, b in zip(v, out["out"])))
    r.look("out of the thicket", "run-thick-out", r.shot("thick-out"))
    s.over(r, mark)


def measured(r):
    """T-2600.md 3: round 30's step 3 with the bush's own numbers read in the run and in the replay."""
    s, g, x = side(r), r.g, lib(r)
    x.calm(r)
    F = ("axis", "stiffness", "touched", "intialTouchForce", "timer", "easing", "left", "Player_Speed", "Player_Direction")
    at = {}

    def told(who):
        for h, p in [q for q in s.nearest(r, BEND, 30) if e2e.dist(q[1], at["p"]) < 0.5]:
            b = g.run(*["get %s %s.%s" % (h, BEND, n) for n in F], errors_ok=True)
            print("BUSH", who, h, [(n, s.value(q) or q.error) for n, q in zip(F, b)])
        for h, p in s.nearest(r, "touchBendingPlayerListener", 30)[:3]:
            b = g.run(*["get %s touchBendingPlayerListener.%s" % (h, n) for n in ("Player_Speed", "Player_Direction", "gameObject.name")], errors_ok=True)
            print("LISTENER", who, h, e2e.fmt(p), [s.value(q) or q.error for q in b])
        return lies(r, at["p"])

    def into(r, out):
        found = s.nearest(r, "BushDamage", 60)
        if not found:
            r.stop("no bush")
        p = found[0][1]
        g.run(*s.before_it(p, 2.5, 10), "wait 1.5")
        q = s.nearest(r, BEND, 30)
        at["p"] = min(q, key=lambda v: e2e.dist(v[1], p))[1]
        out["before"] = told("run, before the walk")
        g.run("axis Vertical 1 0.6", "wait 3")
        s.moment(r, out, "bush-in")
        out["lies"] = told("run, in it")
        g.run("wait 1")
    out = s.film(r, "e2e-r91-measured", [(1.5, into, None), (0, ("wait 0.5",), "end")], state={"hands": True})
    run, t = out["lies"], out["at"]["bush-in"]["t"]
    print("before", out["before"], "run", run)
    mark = s.show(r, "e2e-r91-measured")
    s.view(r, "FirstPerson")
    s.played(r, t)
    r.read("round 30's bush: degrees, side, strength, timer; played 1.5 s up to it", str(run), told("replay"), alike(run))
    r.shot("bend")
    g.run(*s.stand(r, 0.5))
    s.played(r, t, 0.8)
    r.read("back to 0.5 s, then 0.8 s up to it", str(run), told("replay again"), alike(run))
    g.run(*s.stand(r, 0.5))
    s.played(r, t, t - 0.6)
    r.read("played from the run's start on, no jump", str(run), told("replay whole"), alike(run))
    r.look("the run, the replay after a jump, played whole", "run-bush-in", "bend", r.shot("bend-whole"))
    s.over(r, mark)


# --- breaks --------------------------------------------------------------------------------------------------------


def breaks(r):
    b, s, g = r.shared("buildings"), side(r), r.g
    b.clean(r)

    def ready(r):
        b.must(r, "LogCabin", *A, back=9)
        b.must(r, "Foundation", *B, back=9)
        b.must(r, "WeaponRack", *C, back=6)
        for i in (1, 2):
            print("rack", b.said(g.run(b.ALL.probe("Use", C[0], C[1], 5, r.folder / ("rack-%d.log" % i)), "wait 1.5")[0]))
        f = lib(r).first(r)
        return ["tp %.2f %.2f %.2f 270" % (f.X, f.Y + 0.2, f.Z), "wait 1"]

    def one(name, at, kinds):
        def act(r, out):
            g.run(*b.look_at(*at, back=8))
            b.seen(name, *at, 9)(r, out)
            out.setdefault("broke", {})[name] = next((k for k in kinds if b.smash(r, *at, kind=k, within=9)), None)
            g.run("wait 6")
            b.seen(name + "-gone", *at, 9)(r, out)
        return act
    mark = r.mark()
    out = s.film(r, "e2e-r91-breaks", [(1.5, one("cabin", A, ("BuildingHealth",)), None), (0, one("foundation", B, ("FoundationHealth", "BuildingHealth")), None),
                                       (0, one("rack", C, ("BuildingHealth",)), None), (0, ("wait 0.5",), "end")], state={"hands": True, "prepare": ready})
    print("broke:", out["broke"])
    lines = re.findall(r"Replay things: \d+ building\(s\) broke[^\r\n]*", r.said(mark))
    r.read("broken by", "all three", out["broke"], lambda v: all(v.values()))
    r.read("what looking for what fell took, ms", "3 lines, under 0.5 each", lines, lambda v: len(v) >= 3 and all(float(re.search(r"took ([\d.]+) ms", l).group(1)) < 0.5 for l in v))
    mark = s.show(r, "e2e-r91-breaks")
    for n in ("cabin", "foundation", "rack"):
        b.same(r, out, (n, n + "-gone"), n + " whole, broken")
    s.beside(r, out, [n + e for n in ("cabin", "foundation", "rack") for e in ("", "-gone")], "whole, then broken: what is left lies once, as in the run")
    s.over(r, mark)


def again(r):
    """The cost alone, another order, no replay: is a slow first look the building's or the first of the session's?"""
    b, s, g = r.shared("buildings"), side(r), r.g
    b.clean(r)

    def ready(r):
        b.must(r, "Foundation", *B, back=9)
        b.must(r, "LogCabin", *A, back=9)
        f = lib(r).first(r)
        return ["tp %.2f %.2f %.2f 270" % (f.X, f.Y + 0.2, f.Z), "wait 1"]

    def one(at, kinds):
        def act(r, out):
            g.run(*b.look_at(*at, back=8))
            print("BROKE", next((k for k in kinds if b.smash(r, *at, kind=k, within=9)), None))
            g.run("wait 6")
        return act
    mark = r.mark()
    s.film(r, "e2e-r91-again", [(1.5, one(B, ("FoundationHealth", "BuildingHealth")), None), (0, one(A, ("BuildingHealth",)), None), (0, ("wait 0.5",), "end")], state={"hands": True, "prepare": ready})
    lines = re.findall(r"Replay things: \d+ building\(s\) broke[^\r\n]*", r.said(mark))
    r.read("foundation, then cabin, ms", "2 lines, under 0.5 each", lines, lambda v: len(v) >= 2 and all(float(re.search(r"took ([\d.]+) ms", l).group(1)) < 0.5 for l in v))


STEPS = [("short", "T-2600.md 2, stops short", [], short, False), ("far", "T-2600.md 2, the far jump", [], far, False), ("thicket", "T-2600.md 2, a thicket", [], thicket, False), ("still", "T-2606.md 2, nobody steps up to them after the capture", [], still, False), ("sticks", "T-2606.md 2", [], sticks, False), ("bushes", "T-2600.md 2", [], bushes, False), ("measured", "T-2600.md 3", [], measured, False), ("again", "T-2607.md 5, cost, another order", [], again, False), ("again2", "the same once more", [], again, False), ("breaks", "T-2607.md 5", [], breaks, False)]
LEFT = {}
