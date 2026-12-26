"""T-2519 steps 1, 4, 7, 8, 11 by numbers and pictures (the gate of v0.24.519)."""
import shutil
from pathlib import Path

import e2e

NAME = "the sun, the mannequin, the foam, an older run"
FILES = "both"
ATM = "static:TheForestAtmosphere"
SUN, MAN, OLD, OLDRUN = "e2e-r91-sun", "e2e-r91-man", "e2e-r91-raft", "e2e-r91-o518"
M = (654.0, -711.0)
SEA = (690.0, 44.0, -320.0)
OLDER = Path("C:/ForestCopies/t86/old518")


def tools(r):
    return r.shared("side_by_side"), r.shared("buildings"), r.g


def sun(r):
    s, b, g = tools(r)
    rows = {}

    def read(name):
        def act(r, out):
            q = g.run(s.elapsed(r), "get %s Instance.TimeOfDay" % ATM, "get %s Instance.DelayedTimeOfDay" % ATM, s.elapsed(r))
            rows[name] = [s.number(x) for x in q]
            print("SUN run", name, rows[name], flush=True)
        return act
    walk = lambda n: ("axis Vertical 1 %.1f" % n,)
    out = s.film(r, SUN, [(0.4, (b.probe("Stand", 640, -711, 180), "wait 0.3", "axis Vertical 1 30"), None), (4, read("4"), None), (15, read("15"), "at-15"), (28, read("28"), "at-28")], state={"hands": True})
    mark = s.show(r, SUN)
    s.view(r, "FirstPerson")
    diffs = []
    for again in ("jump", "back"):
        for name in (("4", "15", "28") if again == "jump" else ("28", "4", "15")):
            t = (rows[name][0] + rows[name][3]) / 2
            q = g.run(*s.stand(r, t), "get %s Instance.TimeOfDay" % ATM, "get %s Instance.DelayedTimeOfDay" % ATM)
            got = [s.number(q[-2]), s.number(q[-1])]
            diffs.append(round(got[1] - rows[name][2], 3))
            print("SUN replay", again, name, "t %.2f" % t, got, "run", rows[name][1:3], flush=True)
    r.read("the run's clock minus its sun at 4, 15, 28 s", "written down", [round(rows[n][1] - rows[n][2], 3) for n in ("4", "15", "28")], lambda v: True)
    r.read("the replay's sun minus the run's, by paused jumps 4 15 28, then 28 4 15", "within 0.1", diffs, lambda v: max(map(abs, v)) <= 0.1)
    s.beside(r, out, ["at-15", "at-28"], "the shadows lie alike")
    s.over(r, mark)


def man(r):
    s, b, g = tools(r)
    b.clean(r)

    at = [M[0], M[1]]

    def found():
        ps = [q.p for q in b.listed(r, "man-place", M[0], M[1], 9) or [] if "annequin" in q.root and e2e.dist((q.p[0], 0, q.p[2]), (M[0], 0, M[1] - 4)) < 2]
        at[:] = [sum(p[0] for p in ps) / len(ps), sum(p[2] for p in ps) / len(ps)]
        print("MAN stands at", at)

    def where():
        p = r.shared("replays").here(r)
        return e2e.dist((p[0], 0, p[2]), (at[0], 0, at[1]))

    def go(to):
        def act(r, out):
            for _ in range(60):
                d = where()
                if abs(d - to) < 0.35:
                    break
                g.run("axis Vertical %d %.2f" % (-1 if d < to else 1, 0.12 if abs(d - to) < 1.2 else 0.5), "wait %.2f" % (0.2 if abs(d - to) < 1.2 else 0.5))
            print("MAN at %.2f m, meant %.1f" % (where(), to), flush=True)
        return act
    see = lambda n: (lambda r, out: b.seen(n, at[0], at[1], 3)(r, out))
    stand = lambda d: (lambda r, out: g.run(b.probe("Stand", at[0], at[1] - d, 0), "wait 1.5"))
    before = lambda r: (b.must(r, "ArmorMannequin", *M, back=8), found(), r.shared("38_hit_broken").to_start(r))[2]
    acts = [(1.0, stand(5), None), (0, see("near-5"), None), (0, go(12), None), (0, ("wait 1.5",), None), (0, see("out-12"), None), (0, ("wait 1.5",), None),
            (0, go(25), None), (0, ("wait 1",), None), (0, see("far-25"), None), (0, go(12), None), (0, ("wait 1.5",), None), (0, see("in-12"), None), (0, ("wait 1.5",), None), (0, go(5), None), (0, stand(5), None), (0, see("near-again"), None)]
    out = s.film(r, MAN, acts, state={"hands": True, "prepare": before})
    names = ["near-5", "out-12", "far-25", "in-12", "near-again"]
    mark = s.show(r, MAN)
    own = lambda t: "annequin" in t.root or t.root == "ForestOverlay_Building"
    for n in names:
        print("MAN run draws at", n, sorted((t.mesh, t.verts) for t in b.of_run(r, n) or [] if own(t)))
    b.same(r, out, names, "a mannequin from before the run, by paused jumps", only=own)
    s.beside(r, out, names, "the mannequin, paused", crop=(0.3, 0.25, 0.7, 0.85))
    shots = []
    for n in ("out-12", "in-12"):
        s.played(r, out["at"][n]["t"], 3)
        shots += ["run-" + n, r.shot("played-" + n)]
    r.look("the mannequin, played up to the moment", *shots, crop=(0.3, 0.25, 0.7, 0.85))
    s.over(r, mark)


def raft(r):
    s, b, g = tools(r)
    foam = r.shared("38_hit_broken").foam
    b.clean(r)
    x, y, z = SEA

    def where():
        f = s.nearest(r, "RaftPush", 90)
        m = s.PLACE.search("\n".join(g.run("get %s RaftPush._raft.transform.position" % f[0][0], errors_ok=True)[0].lines)) if f else None
        return (f[0][0], tuple(float(v) for v in m.groups())) if m else (None, None)

    def make(r):
        g.run("tp %.0f %.0f %.0f 0" % SEA, "wait 1.2", b.probe("Make", "Raft"), "wait 0.5", b.probe("Place"), "wait 0.3", b.probe("Build", x, z, 24), "wait 2", errors_ok=True, timeout=60)
        if not where()[0]:
            r.stop("no raft floats")
        return r.shared("38_hit_broken").to_start(r)

    def see(name, radius=9):
        def act(r, out):
            h, at = where()
            if not h:
                r.stop("the raft is not found at " + name)
            out.setdefault("ways", {})[name] = at
            b.seen(name, at[0], at[2], radius)(r, out)
        return act

    def near(r, out):
        g.run("tp %.2f %.2f %.2f 0" % (x, y - 1, z - 9), "wait 2.5")

    def board(r, out):
        h, at = where()
        p = tuple(float(v) for v in s.PLACE.search("\n".join(g.run("get %s RaftPush._driverPos.position" % h)[0].lines)).groups())
        g.run("tp %.2f %.2f %.2f 0" % (p[0], p[1] + 1.6, p[2]), "wait 1.5", "call %s RaftPush.GrabEnter" % h, "press Take 3", "wait 1.5", "axis Horizontal 1 1.2", "hold Fire1 8", "wait 5", errors_ok=True, timeout=60)
    leave = (0, ("wait 3", "press Take 3", "wait 1.5"), None)
    out = s.film(r, OLD, [(1.0, near, None), (0, see("alone"), None), (0, board, None), (0, see("rowing"), None), leave, (0, see("left"), None)], state={"hands": True, "prepare": make})
    ways = out["ways"]
    r.read("the raft rowed, metres", "over 3", round(e2e.dist(ways["alone"], ways["left"]), 1), lambda v: v > 3)
    names = ["alone", "rowing", "left"]
    r.read("foam pieces the run drew at alone, rowing, left", "some each", [sum(foam(t) for t in b.of_run(r, n) or []) for n in names], lambda v: min(v) > 0)
    # the watcher's own raft floats where the run left it; he stands by it, so his own is drawn before and after
    at = ways["left"]
    g.run("tp %.2f %.2f %.2f 0" % (at[0], at[1] + 1, at[2] - 9), "wait 3")
    own0 = [t for t in b.drawn(r, "own-before", at[0], at[2], 12) or [] if foam(t)]
    r.shot("own-before")
    mark = s.show(r, OLD)
    b.same(r, out, names, "a raft from before the run: its foam alone", only=foam)
    b.same(r, out, names, "a raft from before the run: raft and foam", only=lambda t: t.sort != "skinned" and (foam(t) or "aft" in t.root) and "BillBoard" not in t.mesh + t.mats)
    # nothing left behind where the raft had been
    g.run(*s.stand(r, out["lists"]["left"]["t"]))
    a = ways["alone"]
    here = b.drawn(r, "replay-old-place", a[0], a[2], 12) or []
    near_new = lambda t: e2e.dist((t.p[0], 0, t.p[2]), (at[0], 0, at[2])) < 9
    r.read("foam in the replay at the raft's first place once it was rowed off", "0", len([t for t in here if foam(t) and not near_new(t)]), lambda v: v == 0)
    s.beside(r, out, names, "one raft, one foam", sight="FirstPerson")
    s.beside(r, out, names, "one raft, one foam", sight="ThirdPerson", tag="third")
    s.beside(r, out, ["rowing"], "one raft, one foam", sight="Free", tag="free")
    s.view(r, "ThirdPerson")
    s.played(r, out["at"]["rowing"]["t"], 3)
    r.look("rowed, played up to the moment, third person: white water goes along", "run-rowing", r.shot("played-rowing"))
    s.over(r, mark)
    g.run("wait 3")
    own1 = [t for t in b.drawn(r, "own-after", at[0], at[2], 12) or [] if foam(t)]
    r.read("the watcher's own raft's foam pieces before WATCH and after ESC", "the same, not 0", [len(own0), len(own1)], lambda v: v[0] == v[1] and v[0] > 0)
    r.look("the own raft before WATCH and after leaving", "own-before", r.shot("own-after"))


def make(r):
    """On the older build: a run with a mannequin, kept for `old` on the new one."""
    s, b, g = tools(r)
    b.clean(r)
    before = lambda r: (b.must(r, "ArmorMannequin", *M, back=8), r.shared("38_hit_broken").to_start(r))[1]
    s.film(r, OLDRUN, [(1.0, (b.probe("Stand", M[0], M[1] - 10, 0), "wait 1.5"), "a"), (0, ("axis Vertical -1 3", "wait 3.5"), "b"), (0, ("axis Vertical 1 2", "wait 3"), "c")], state={"hands": True, "prepare": before})
    e2e.remove([OLDER])
    for d in ("runs/" + OLDRUN, "segments", "savestates/segments"):
        shutil.copytree(e2e.CONFIG / d, OLDER / d, ignore=lambda f, names: [n for n in names if d.startswith("savestates") and not n.startswith(OLDRUN)])
    for n in ("a", "b", "c"):
        shutil.copyfile(r.folder / ("run-%s.png" % n), OLDER / ("run-%s.png" % n))
    shutil.copyfile(r.folder / (OLDRUN + ".json"), OLDER / "run.json")
    r.read("the older run kept", "a run file", len(list((OLDER / "runs" / OLDRUN).glob("*.run*"))), lambda v: v > 0)


def older(r):
    s, b, g = tools(r)
    c = e2e.CONFIG
    sids = [OLDRUN]
    text = (OLDER / "segments" / "e2e.txt").read_text(encoding="utf-8-sig")
    parts = [p for p in text.replace("\r\n", "\n").split("[segment]") if any("id = " + i == " ".join(l.split()) for i in sids for l in p.splitlines())]
    if len(parts) != len(sids):
        r.stop("the older spots are not in the file: %d" % len(parts))
    for i in sids:
        if not (c / "runs" / i).exists():
            shutil.copytree(OLDER / "runs" / i, c / "runs" / i)
        f = OLDER / "savestates" / "segments" / (i + ".fosave")
        if f.exists():
            shutil.copyfile(f, c / "savestates" / "segments" / f.name)
    e2e.segments(r.context(), "\n".join("[segment]" + p.rstrip() + "\n" for p in parts))
    for i in sids:
        mark = r.mark()
        r.shared("replays").watch(r, i)
        g.run("wait 3")
        r.shot("older-playing")
        s.hold(r)
        import json
        for n in ("a", "b", "c"):
            shutil.copyfile(OLDER / ("run-%s.png" % n), r.folder / ("run-%s.png" % n))
        s.beside(r, json.loads((OLDER / "run.json").read_text(encoding="utf-8")), ["a", "b", "c"], "the older run opens, as it was")
        r.look("the older run plays", "older-playing")
        s.over(r, mark)


STEPS = [("sun", "the sun, by numbers", ["T-2519"], sun, False), ("man", "a mannequin at its border", ["T-2519"], man, False), ("raft", "a raft from before the run, his own there", ["T-2519"], raft, False),
         ("make", "a run made on the older build", [], make, False), ("old", "older runs open", ["T-2519"], older, False)]
LEFT = {}
