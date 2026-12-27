"""T-2609.md steps 5 and 6: two starts round one sapling, then the same after the game was started again.
play-round.py 93 --slot 5"""
import re

import e2e

NAME = "two starts round one sapling"
FILES = "both"
SAPLING = (448.7, 75.0, 109.6)
A, B = "e2e-r93-a", "e2e-r93-b"
STICK = 57


def side(r):
    return r.shared("side_by_side")


def sap(r, only_take=False):
    s, x, g = side(r), r.shared("replays"), r.g
    x.calm(r)
    print("item", g.run("call %s.Ctx.Inventory.NameForId %d" % (s.runner(r), STICK), errors_ok=True)[0].lines)
    g.run("tp %.2f %.2f %.2f 270" % (SAPLING[0], SAPLING[1] + 1, SAPLING[2]), "wait 4")
    found = s.nearest(r, "CutBush2", 40, "Sapling")
    if not found:
        r.stop("no sapling with a near view")
    at = found[0][1]
    print("SAPLING", found[0])
    g.run(*s.before_it(at), "wait 2")
    me = x.here(r)
    first = []

    def sapling():
        return [f for f in s.nearest(r, "CutBush2", 12, "Sapling") if e2e.dist(f[1], at) < 0.5]

    def lie():
        return [f for f in s.nearest(r, "PickUp", 12, "Stick") if e2e.dist(f[1], at) < 4]

    def cut():
        h = sapling()
        if not h:
            r.stop("the sapling does not stand")
        g.run("call %s CutBush2.CutDown" % h[0][0], "wait 3", errors_ok=True)

    def off(now):
        """How far each stick lies from the captured ones, both ways; [] = none."""
        return [round(min(e2e.dist(p, q) for q in first), 3) for _, p in now] if first else []

    def told(what, now):
        print("STICKS", what, [(h, e2e.fmt(p)) for h, p in now], "off", off(now), "bag", s.many(r, STICK), "sapling stands", bool(sapling()), flush=True)
        return now

    def restart(sid, mark):
        g.run("select " + sid, "restart " + sid, "wait 0.7", timeout=300)
        print("KEEPER", sid, re.findall(r"(?:PickupKeeper|NatureKeeper)[^\r\n]*", r.said(mark)), flush=True)

    def right(what, shot, bag=True):
        """RESTART B, at once and 5 s later: two sticks, each at a captured place, the bag as at the capture."""
        restart(B, r.mark())
        got = []
        for wait in (0, 2, 5):
            if wait:
                g.run("wait %d" % wait)
            now = told("%s, RESTART B, +%d s" % (what, wait), lie())
            near = [min([e2e.dist(p, q) for _, p in now] or [99]) for q in first]
            got.append([len(now), round(max(near), 3), s.many(r, STICK)])
        r.read(what + ", RESTART B; at once, 2 and 7 s later: sticks, the farthest from its captured place (m), sticks in the bag",
               "2, 0.05 at the most, %s" % had, got, lambda v: all(n == 2 and d <= 0.05 and b == had for n, d, b in v))
        all_ = r.shared("buildings").listed(r, shot + "-drawn", first[0][0], first[0][2], 4) or []
        r.read(what + ": stick meshes drawn within 0.6 m of each captured place", "1 or more each",
               [len([t for t in all_ if "stickpickup" in t.mats.lower() and e2e.dist(t.p, q) < 0.6]) for q in first], lambda v: min(v) >= 1)
        q = first[0]
        g.run("tp %.2f %.2f %.2f 270" % (q[0] + 0.7, me[1] + 0.1, q[2]), *s.tilt(70), "wait 1")
        r.look(what + ": a stick at his feet", r.shot(shot))
        g.run("tp %.2f %.2f %.2f 270" % (me[0], me[1] + 0.1, me[2]), "wait 0.5")

    def push(what):
        now = lie()
        if not now:
            r.stop("no stick to push")
        h, p = now[0]
        g.run(*s.before_it(p, 1.3, 40), "wait 1", "axis Vertical 1 1.0", "wait 1.6")
        moved = lambda: max(off(told(what + ", walked through", lie())) or [0])
        if moved() < 0.1:
            g.run("set %s Rigidbody.velocity -2.5,1.5,0" % h, "wait 1.5", errors_ok=True)
            print("walking did not move it: thrown", moved())
        r.read(what + ": the farthest a stick was moved, m", "over 0.1, else the step says nothing", moved(), lambda v: v > 0.1)
        r.shot("pushed-" + re.sub(r"\W+", "-", what)[:20])

    def away(what):
        g.run("tp %.2f %.2f %.2f 270" % (me[0], me[1] + 1, me[2] + 60), "wait 80", timeout=130)
        g.run("tp %.2f %.2f %.2f 270" % (me[0], me[1] + 0.2, me[2]), "wait 3")
        now = told(what + ", 80 s and 60 m off, back", lie())
        r.read(what + ", after 80 s 60 m off: sticks (the game cleared them away)", "0", str(len(now)), lambda v: v == "0")

    def restart_a(what):
        restart(A, r.mark())
        now = told(what + ", RESTART A", lie())
        r.read(what + ", RESTART A: the sapling stands, sticks", "True, 0", [bool(sapling()), len(now)], lambda v: v == [True, 0])

    if (s.many(r, STICK) or 0) > 8:   # a full bag takes none
        g.run("call %s Inventory.RemoveItem %d %d false true" % (s.ME, STICK, s.many(r, STICK) - 5), "wait 0.5", errors_ok=True)
    print("BAG", s.many(r, STICK))
    clock = x.clock(r)
    clock.make_state(r, A, me, start="manual")
    r.shot("a-stands")
    cut()
    told("cut", lie())
    clock.make_state(r, B, me, start="manual")
    now = told("captured", lie())
    first[:] = [p for _, p in now]
    had = s.many(r, STICK)
    r.read("sticks at capture B, in the bag", "2", [len(first), had], lambda v: v[0] == 2)
    g.run(*s.tilt(40), "wait 0.3")
    r.shot("captured")
    if len(first) != 2:
        r.stop("not two sticks to begin with")

    if not only_take:
        restart_a("1 first")
        r.shot("restart-a")
        right("1 A, B", "b1")
        push("2 pushed")
        away("2 pushed")
        right("2 pushed, cleared away", "b2")
        away("3 both hidden")
        restart_a("3 both hidden")
        right("3 both hidden, A, B", "b3")
        restart_a("4")
        cut()
        push("4 cut anew, pushed")
        right("4 cut anew, one pushed", "b4")
    restart_a("5")
    cut()
    for _ in range(2):
        for h, p in s.nearest(r, "PickUp", 14, "_Cut(Clone)/Stick")[:1]:
            g.run(*s.before_it(p, 1, 60), "wait 1.5", "call %s PickUp.GrabEnter" % h, "wait 0.3", "hold Take 1.2", "wait 1.6", errors_ok=True)
    now = told("5 both picked up", s.nearest(r, "PickUp", 14, "_Cut(Clone)/Stick"))
    r.read("5 both picked up: sticks left, in the bag", "0, %s" % (had + 2), [len(now), s.many(r, STICK)], lambda v: v == [0, had + 2])
    right("5 cut anew, both picked up", "b5")
    if only_take:
        return right("5 once more", "b6")

    # step 6
    print("CUTTING HERE: the game is started again", flush=True)
    r.restart_game()
    e2e.load_slot(r.context(), e2e.SLOT)
    x.calm(r)
    right("6 the game started again", "c1")
    push("6 pushed")
    away("6 pushed")
    right("6 pushed, cleared away", "c2")
    restart_a("6 after")
    right("6 A, B once more", "c3")


def take(r):
    sap(r, True)


STEPS = [("sap", "T-2609.md 5 and 6", ["T-2609"], sap, False), ("take", "T-2609.md 5, both sticks picked up, room in the bag", ["T-2609"], take, False)]
LEFT = {}
