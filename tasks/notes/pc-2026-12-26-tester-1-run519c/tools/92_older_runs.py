"""Runs from before v0.24.518 (25 December, v0.24.514 and v0.24.516, kept in C:/ForestCopies/gate514-spots) opened on this build.
`own`: this install's run. `other`: a run made on the game copy, whose runner id is another: refused, and opened once
that id is this install's (in the game's memory; the round puts the config back)."""
import re
import shutil
import subprocess
from pathlib import Path

import e2e

NAME = "runs from before v0.24.518"
FILES = "both"
KEPT = Path("C:/ForestCopies/gate514-spots")
OWN, OTHER = "e2e-g-ld2", "e2e-g-st"
ID = "._localRunnerId.Value"


def put(r, sid):
    c = e2e.CONFIG
    text = (KEPT / "segments" / "e2e.txt").read_text(encoding="utf-8-sig").replace("\r\n", "\n")
    part = [p for p in text.split("[segment]") if re.search(r"(?m)^id\s*= %s$" % re.escape(sid), p)]
    if len(part) != 1:
        r.stop("the spot is there %d times" % len(part))
    if not (c / "runs" / sid).exists():
        shutil.copytree(KEPT / "runs" / sid, c / "runs" / sid)
    shutil.copyfile(KEPT / "savestates" / "segments" / (sid + ".fosave"), c / "savestates" / "segments" / (sid + ".fosave"))
    e2e.segments(r.context(), "[segment]" + part[0].rstrip() + "\n")


def seen(r, sid):
    x, s = r.shared("replays"), r.shared("side_by_side")
    mark = r.mark()
    x.watch(r, sid)
    r.g.run("wait 1")
    s.hold(r)
    r.shot(sid + "-open")
    length = x.get(r, "_clock.T")
    r.read(sid + ": the replay is on, its time runs", "over 0", length, lambda v: float(v) > 0)
    x.leave(r)
    said = r.said(mark)
    r.read(sid + ": warnings of the replay", "none", [l[:200] for l in said.splitlines() if "[Warning" in l or "[Error" in l], lambda v: not v)
    r.look(sid + ": the older run plays", sid + "-open")


def own(r):
    put(r, OWN)
    seen(r, OWN)


def other(r):
    x = r.shared("replays")
    put(r, OTHER)
    mark = r.mark()
    x.ask(r, OTHER)
    r.g.run("wait 2")
    r.shot(OTHER + "-refused")
    r.read("a run of another runner id is refused", "not on", x.on(r), lambda v: v is False)
    print("SAID", [l for l in r.said(mark).splitlines() if "finished run" in l])
    timer = r.g.mod("runtimer")
    before = r.g.get(e2e.PLUGIN, timer + ID)
    f = next((KEPT / "runs" / OTHER).glob("*.fpk"))
    one = r.folder / "one.txt"
    one.write_text(str(f), encoding="utf-8")
    theirs = subprocess.run(["dotnet", "C:/ForestCopies/t87/rd/bin/Debug/net8.0/rd.dll", "--id", str(one)], capture_output=True, text=True).stdout.strip()
    r.read("the run's runner id is this install's", "no", bool(theirs) and theirs == before, lambda v: v is False)
    if not theirs:
        r.stop("the run's id was not read")
    r.undo("set %s %s%s %s" % (e2e.PLUGIN, timer, ID, before))
    r.g.run("set %s %s%s %s" % (e2e.PLUGIN, timer, ID, theirs), "wait 0.3")
    seen(r, OTHER)


SEA, OLD = (690.0, 44.0, -320.0), "e2e-r92-raft"


def tools(r):
    return r.shared("side_by_side"), r.shared("buildings"), r.g


def raft(r):
    s, b, g = tools(r)
    foam = lambda t: t.sort == "particles" and "Foam" in t.mesh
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
    got = []
    s.view(r, "FirstPerson")
    for n in names:
        g.run(*s.stand(r, out["lists"][n]["t"]))
        p = ways[n]
        l = [t for t in b.drawn(r, "replay-" + n, p[0], p[2], 9) or [] if foam(t)]
        got.append([len(l), len([t for t in l if "RaftBuilt" in t.root])])
    r.read("foam in the replay at alone, rowing, left (all, of it the own raft's)", "none but the own raft's", got, lambda v: all(q[0] == q[1] for q in v))
    s.beside(r, out, names, "one raft", sight="ThirdPerson", tag="third")
    s.over(r, mark)
    g.run("wait 3")
    own1 = [t for t in b.drawn(r, "own-after", at[0], at[2], 12) or [] if foam(t)]
    r.read("the watcher's own raft's foam pieces before WATCH and after ESC", "the same, not 0", [len(own0), len(own1)], lambda v: v[0] == v[1] and v[0] > 0)
    r.look("the own raft before WATCH and after leaving", "own-before", r.shot("own-after"))


STEPS = [("raft", "the own raft before WATCH and after ESC", [], raft, False), ("own", "this install's run of 25 December", [], own, False), ("other", "a run of another runner id", [], other, False)]
LEFT = {}
