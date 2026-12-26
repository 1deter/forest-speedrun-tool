"""T-2519 step 10: what the recorder costs by a large base with a raft near, `SceneWatch.Spent`, the same places in both builds.
play-round.py 90 --only scout|cost --no-deploy ; the plots of the first scout are kept in cost-plots.json (COST_PLOTS)."""
import json
import os
import re

import e2e

NAME = "the recorder's cost by a base and a raft"
FILES = "both"
SEA = (720.0, 44.0, -385.0)
KEPT = os.environ["COST_PLOTS"]
SPENT = "call static:ForestOverlay.Game.SceneWatch Spent"


def scout(r):
    b = r.shared("buildings")
    r.g.run("tp %.0f %.0f %.0f 0" % SEA, "wait 3")
    f, k = r.folder / "heights.txt", r.folder / "kinds.txt"
    r.g.run(b.probe("Heights", 720, -462, 90, 6, f), b.probe("Kinds", k), timeout=120)
    A = b.ALL
    A.LARGE, A.SMALL = 20.0, 9.0
    h = [tuple(round(float(v), 2) for v in l.split("|")) for l in f.read_text().splitlines()]
    kinds = {q[0]: q for q in A.kinds_of(k.read_text(encoding="utf-8"))}
    got = A.plots(h, [kinds[n] for n in A.BASE if n in kinds], (720, -455), 6)
    json.dump({n: [p[0], p[1], kinds[n][3], kinds[n][2]] for n, p in got.items()}, open(KEPT, "w"))
    near = sorted(e2e.dist((p[0], 0, p[1]), (SEA[0], 0, SEA[2])) for p in got.values())
    print("plots", got)
    r.read("plots, metres from the raft's place", "26", [len(got)] + [round(n) for n in near], lambda v: v[0] >= 20)
    r.shot("sea")


def cost(r):
    b, s, g = r.shared("buildings"), r.shared("side_by_side"), r.g
    plots, bad = json.load(open(KEPT)), []
    for n, (x, z, w, _m) in plots.items():
        g.run(b.probe("Stand", x, z - 4, 0), "wait 0.8", b.probe("Make", n), "wait 0.6", b.probe("Aim", x, z, 4), "wait 0.2", b.probe("Place"),
              b.probe("Stand", x, z - w / 2 - 5, 0), "wait 0.8", b.probe("Build", x, z, max(9.0, w / 2 + 3)), "wait 0.8", b.probe("Away"), errors_ok=True, timeout=120)
    x, y, z = SEA
    g.run("tp %.0f %.0f %.0f 0" % SEA, "wait 1.2", b.probe("Make", "Raft"), "wait 0.5", b.probe("Place"), "wait 0.3", b.probe("Build", x, z, 24), "wait 2", errors_ok=True, timeout=60)
    found = s.nearest(r, "RaftPush", 60)
    if not found:
        r.stop("no raft floats")
    h = found[0][0]
    seat = lambda: tuple(float(v) for v in s.PLACE.search("\n".join(g.run("get %s RaftPush._driverPos.position" % h)[0].lines)).groups())
    mid = (sum(p[0] for p in plots.values()) / len(plots), sum(p[1] for p in plots.values()) / len(plots))
    said = {}

    def spent(name):
        t = b.said(g.run(SPENT)[0])
        if name:
            said.setdefault(name, []).append(t)
            print("SPENT %-22s %s" % (name, t), flush=True)
    pace = [q for _ in range(5) for q in ("axis Vertical 1 1.4", "wait 1.5", "axis Vertical -1 1.4", "wait 1.5")]

    def base(r, out):
        g.run(b.probe("Stand", mid[0], mid[1], 0), "wait 4")
        spent("to the base")
        g.run("wait 15"); spent("base, standing")
        g.run(*pace, timeout=60); spent("base, walking")
        r.shot("base-%d" % len(said["base, walking"]))

    def raft(r, out):
        p = seat()
        g.run("tp %.2f %.2f %.2f 0" % (p[0], p[1] + 1.6, p[2]), "wait 4")
        spent("to the raft")
        g.run("wait 15"); spent("raft, standing")
        g.run("call %s RaftPush.GrabEnter" % h, "press Take 3", "wait 1.5", errors_ok=True)
        spent("raft, taking the oar")
        g.run("axis Horizontal 1 1.2", "hold Fire1 12", "wait 13", errors_ok=True, timeout=60); spent("raft, rowing")
        r.shot("raft-%d" % len(said["raft, rowing"]))
        g.run("press Take 3", "wait 1.2")
    def rows(r, out):
        """The oar taken once, rowed and rested by turns: which moment costs."""
        p = seat()
        g.run("tp %.2f %.2f %.2f 0" % (p[0], p[1] + 1.6, p[2]), "wait 4")
        spent("to the raft")
        g.run("call %s RaftPush.GrabEnter" % h, "press Take 3", "wait 1.5", errors_ok=True)
        spent("taking the oar")
        for turn in (1, -1, 1, -1):
            g.run("axis Horizontal %d 1.2" % turn, "wait 1.3"); spent("steering")
            g.run("hold Fire1 5", "wait 5.2", timeout=30); spent("rowing")
            g.run("wait 3"); spent("resting")
        g.run("press Take 3", "wait 1.2"); spent("letting go")
    for i in (1, 2):
        s.film(r, "e2e-r90-%d" % i, [(1.0, rows, None)] if r.step == "rows" else [(1.0, base, None), (0, raft, None)])
    for n, v in said.items():
        r.read(n, "written down", v, lambda q: True)


STEPS = [("scout", "where a base and a raft fit", [], scout, True), ("cost", "SceneWatch.Spent", [], cost, True), ("rows", "the raft alone, rowed by turns", [], cost, True)]
LEFT = {}
