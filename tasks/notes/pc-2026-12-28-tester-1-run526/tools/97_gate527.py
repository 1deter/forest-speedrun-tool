"""DRAFT, NEVER PLAYED: T-2146.md items 1 and 2 in one run. Copy to tests/rounds/, then play-round.py 97 --alone --main --by tester-1 (Steam closed)."""
import re
import shutil
import subprocess
import time

import e2e

NAME = "v0.24.527: dead birds, a broken rack, a dropped stick"
FILES = "both"
SID = "e2e-r97-birds"
WALL, RACK, FAR = (654.0, -711.0), (618.0, -711.0), (640.0, -750.0)
COUNT = "static:ForestOverlay.Game.ThrowWatch"


def birds(r):
    b, s, x, g = r.shared("buildings"), r.shared("side_by_side"), r.shared("replays"), r.g
    b.clean(r)

    def ready(r):
        b.must(r, "Wall", *WALL, back=8)
        b.must(r, "WeaponRack", *RACK, back=6)
        for i in (1, 2):
            g.run(b.ALL.probe("Use", RACK[0], RACK[1], 5, r.folder / ("rack-%d.log" % i)), "wait 1.5")
        f = x.first(r)
        return ["tp %.2f %.2f %.2f 270" % (f.X, f.Y + 0.2, f.Z), "wait 1"]

    def me():
        return tuple(float(v) for v in s.PLACE.search("\n".join(g.run("get player Transform.position")[0].lines)).groups())

    def kill(out, name):
        """The nearest live bird put 4 m north of him, killed there."""
        h = s.nearest(r, "lb_Bird", 250)[0][0]
        p = me()
        g.run("set %s Transform.position %.2f,%.2f,%.2f" % (h, p[0] + 0.5, p[1] + 0.5, p[2] + 4), "call %s lb_Bird.Hit 5" % h, errors_ok=True)
        out.setdefault("killed", {})[name] = h
        g.run("wait 1.5")
        s.moment(r, out, name)
        print("BODIES", name, g.run("find _RAGDOLL", errors_ok=True)[0].lines)     # then `inspect` one: a PickUp? an Animator?

    def wall(r, out):
        r.shared("29_used_heard").throw_bomb(r, out, "bomb", [(WALL[0], me()[1], WALL[1] - 8)])
        bomb = s.nearest(r, "Bomb", 80)
        at = b.of(r, "BuildingHealth", *WALL, 5)[0][1]
        g.run("set %s Transform.position %.2f,%.2f,%.2f" % (bomb[0][0], at[0], at[1] + 0.5, at[2] - 0.5), *b.look_at(*WALL, back=8))
        end = time.time() + 15
        while g.get(COUNT, "Breaks.Count") in (None, "0") and time.time() < end:
            pass
        out["broke"] = g.get(COUNT, "Breaks.Count")      # 0: the bomb broke nothing (b.smash is not a bomb, say so if used)
        kill(out, "bird-near")

    def far(r, out):
        g.run("wait 5", b.ALL.probe("Stand", *FAR, 0), "wait 1.5")
        kill(out, "bird-far")

    def rack(r, out):
        g.run(*b.look_at(*RACK, back=6))
        b.seen("rack", *RACK, 9)(r, out)
        out["rack"] = b.smash(r, *RACK, within=9)
        g.run("wait 5")
        b.seen("rack-gone", *RACK, 9)(r, out)

    def stick(r, out):
        g.run(b.ALL.probe("Stand", FAR[0], FAR[1], 0), s.add(s.STICK), s.equip(s.STICK), "wait 1.5", "press Drop", "wait 2.5", *s.tilt(40), "wait 0.5")
        s.moment(r, out, "stick")
    mark = r.mark()
    out = s.film(r, SID, [(1.5, wall, None), (0, far, None), (0, rack, None), (0, stick, None), (0, ("wait 0.5",), "end")], state={"hands": True, "prepare": ready})
    print("broke", out.get("broke"), "killed", out.get("killed"), "rack", out.get("rack"))
    r.read("the log: buildings broke", "1 or more", re.findall(r"Replay things: (\d+) building", r.said(mark)), lambda v: v != [] and int(v[0]) >= 1)
    run = x.files(r).runs(SID)[-1]
    kept = r.folder / run.name
    shutil.copy2(run, kept)
    if kept.suffix == ".fpk":
        subprocess.run(["dotnet", "run", "--project", str(e2e.ROOT / "tools" / "RunUnpack"), "--", str(kept)], capture_output=True)
        kept = kept.with_suffix("")
    lines = kept.read_text(encoding="utf-8-sig").splitlines()
    for l in lines:
        if l.startswith(("c|", "o|")):
            print("LINE", l[:120])
    r.read("the file: c| lines of birds, o| lines that end in _RAGDOLL", "2, 0",
           [sum(l.startswith("c|") and "lb_" in l or l.startswith("c|") and "crow" in l for l in lines), sum(l.startswith("o|") and l.split("|")[-1].endswith("_RAGDOLL") for l in lines)], lambda v: v == [2, 0])
    mark = s.show(r, SID)
    s.beside(r, out, ("bird-near", "bird-far", "rack", "rack-gone", "stick"), "one body for each bird, the rack's weapons and the stick where they lay", crop=None)
    s.over(r, mark)


STEPS = [("1", "birds, a rack, a stick", ["T-2641"], birds, True)]
