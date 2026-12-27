"""T-2611.md steps 6, 7 and 10: what loose stones cost, the file with and without them, the player's own three after a replay.
play-round.py 95 --alone --slot 5"""
import math
import os
import re
import shutil

import e2e

NAME = "loose stones: cost, size, the player's own"
FILES = "both"
PLAIN = (448.7, 75.0, 109.6)
LOOSE = "call static:ForestOverlay.Game.LooseWatch Spent"
YAWS = (90, 270, 90, 270, 90)   # to and fro on the surface: west alone runs into the sinkhole and a cave


def S(r):
    return r.shared("side_by_side")


def cost(r):
    s, x, g = S(r), r.shared("replays"), r.g
    r.cheats(InfiniteEnergy=True)
    size = {}
    for on in ("true", "false"):
        sid = "e2e-r95-" + on
        r.set("runtimer", "_recordStones", on)

        def act(r, out):
            g.run(LOOSE, s.SPIKES)
            way, legs = 0, []
            for yaw in YAWS:
                a = x.here(r)
                g.run("tp %.2f %.2f %.2f %d" % (a[0], a[1] + 0.05, a[2], yaw), "wait 0.2", "hold Run 11", "axis Vertical 1 11", "wait 11.3", timeout=60)
                b = x.here(r)
                way += x.flat(a, b)
                print("LEG", on, yaw, round(x.flat(a, b), 1), e2e.fmt(b), flush=True)
                if b[1] < 20:
                    r.stop("he fell off the surface: %s" % e2e.fmt(b))
                legs.append(" ".join(g.run(LOOSE)[0].lines))
                print("LEG SPENT", on, legs[-1], flush=True)
                s.moment(r, out, "%s-%d" % (on, len(out["at"])))
            got = [re.search(r"(\d+) readings, ([\d.]+) ms each, worst ([\d.]+) ms, (\d+) over", l).groups() for l in legs]
            n = sum(int(q[0]) for q in got)
            out["loose"] = "%d readings, %.4f ms each, worst %.3f ms, %d over 0.5 ms" % (
                n, sum(int(q[0]) * float(q[1]) for q in got) / max(1, n), max(float(q[2]) for q in got), sum(int(q[3]) for q in got))
            out["way"] = round(way)
            out["frame"] = s.longest(r)
        mark = r.mark()
        out = s.film(r, sid, [(1.0, act, None), (0, ("wait 0.5",), "end")], state={"hands": True}, at=PLAIN)
        print("SPENT", on, out["loose"], "way", out["way"], "longest frame", out["frame"], flush=True)
        said = re.findall(r"Replay (?:stones|buildings)[^\r\n]*", r.said(mark))
        print("SAID", on, said, flush=True)
        f = x.files(r).runs(sid)[-1]
        shutil.copy(str(f), str(r.folder / (on + ".run.fpk")))   # the clean-up takes the run away
        size[on] = (f.name, f.stat().st_size, out["at"]["end"]["t"], out["way"])
        print("FILE", on, size[on], flush=True)
        if on == "true":
            n = [int(m) for l in said for m in re.findall(r"stones: the run recorded (\d+)", l)]
            r.read("loose stones the run recorded", "over 20", n[-1] if n else None, lambda v: v > 20)
            m = re.search(r"([\d.]+) ms each, worst ([\d.]+) ms, (\d+) over", out["loose"])
            r.read("60 s of sprint: ms each, the worst, over 0.5 ms (%s; %d m)" % (out["loose"].strip(), out["way"]), "0.1 at the most, 0.5, 0",
                   [float(m.group(1)), float(m.group(2)), int(m.group(3))] if m else None, lambda v: v[0] <= 0.1 and v[2] == 0)
            r.look("where he ran", *["run-" + k for k in out["at"] if k != "end"])
    r.read("the run's file: with the stones, without (name, bytes, s, m)", "for eyes", [size["true"], size["false"]], lambda v: True)


def own(r):
    s, b, x, g = S(r), r.shared("buildings"), r.shared("replays"), r.g
    f = x.first(r)
    sid, spot = "e2e-r95-own", "e2e-r95-go"
    s.named(r, s.ROCK)
    x.calm(r)
    out = s.film(r, sid, [(1.0, ("wait 20",), None), (0, ("wait 0.5",), "end")], state={"hands": True}, at=PLAIN)
    print("OWN run", out["said"])
    e2e.segments(r.context(), f.spot(spot, PLAIN[0], PLAIN[1] + 0.1, PLAIN[2], start="manual"))
    for way in os.environ.get("R95_WAYS", "ESC GO END").split():
        g.run("tab close", "select " + sid, "restart " + sid, "wait 1", timeout=300)
        if f.holding(g):
            f.move(g)
        g.run("wait 1")
        n = s.many(r, s.ROCK) or 0
        if n:
            g.run("call %s Inventory.RemoveItem %d %d false true" % (s.ME, s.ROCK, n), errors_ok=True)
        g.run(s.add(s.ROCK, 3), "wait 0.5")
        had = {h for h, _ in s.nearest(r, "PickUp", 12)}
        a = x.here(r)
        for i in range(3):   # the game's own drop out of the bag, each 0.8 m beside the last
            g.run("tp %.2f %.2f %.2f 270" % (a[0], a[1] + 0.05, a[2] + 0.8 * i), "wait 0.4", "call %s Inventory.FakeDrop %d null" % (s.ME, s.ROCK), "wait 0.3",
                  "call %s Inventory.RemoveItem %d 1 false true" % (s.ME, s.ROCK), "wait 0.5")
        g.run("wait 3")
        mine = [(h, p) for h, p in s.nearest(r, "PickUp", 12) if h not in had and x.flat(p, a) < 5]
        print("OWN", way, "bag", n, "->", s.many(r, s.ROCK), "mine", mine)
        if len(mine) < 3:
            r.stop("three stones could not be dropped: %s" % mine)
        me = x.here(r)
        mid = [sum(p[i] for _, p in mine) / len(mine) for i in range(3)]
        look = ("tp %.2f %.2f %.2f 270" % (mid[0] + 3.0, me[1] + 0.05, mid[2]),) + s.tilt(45) + ("wait 1",)

        def state(name):
            """Each own stone: there, on, meshes drawn within 0.4 m; and all that is drawn within 25 m, by mesh."""
            all_ = b.listed(r, name, mid[0], mid[2], 25) or []
            near = [p for _, p in s.nearest(r, "PickUp", 40)]   # by place: leaving a replay makes the pickups anew, with new handles
            each = [[min([round(e2e.dist(q, p), 2) for q in near] or [99]),
                     len([t for t in all_ if math.hypot(t.p[0] - p[0], t.p[2] - p[2]) < 0.8 and "RockHiglight" in t.mats])] for p in places]
            loose = len([t for t in all_ if re.search("RockHiglight|stick", str(t.mats) + t.root, re.I)])
            print("OWN", way, name, each, "rocks and sticks drawn within 25 m", loose, "pickups within 40 m", len(near), flush=True)
            return each, loose
        g.run(*look)
        g.run("wait 2")
        places = [p for h, p in s.nearest(r, "PickUp", 12) if h in [q for q, _ in mine]]   # where they lie now: he may have pushed one
        r.shot(way + "-before")
        before = state(way + "-1before")
        mark = s.show(r, sid)
        s.view(r, "FirstPerson")
        g.run(*s.stand(r, 5.0))
        r.shot(way + "-replay")
        print("OWN in the replay:", state(way + "-2replay"))
        g.run("call %s._clock.TogglePause" % s.runner(r), "wait 3")
        if way == "ESC":
            r.real("key", 0, "01", 0.08)
        elif way == "GO":
            g.run("select " + spot, "go " + spot, errors_ok=True)
        else:
            speed = "set %s._clock.SpeedIndex" % s.runner(r)
            r.until("the replay's end", lambda: x.get(r, "_clock.AtEnd") == "True", 90)
            g.run("wait 2")
            if x.on(r):
                r.shot(way + "-at-end")
                x.leave(r)
        g.run("wait 1.5")
        if x.on(r):
            r.stop("%s did not leave the replay" % way)
        print("OWN", way, "left:", x.ending(r, mark))
        g.run(*look)
        after = state(way + "-3after")
        r.shot(way + "-after")
        r.read("%s: each own stone [m from its place, meshes drawn]; rocks and sticks drawn within 25 m" % way, "as before %s" % (before,), after,
               lambda v: len(v[0]) == 3 and all(q[0] < 0.1 and q[1] >= 1 for q in v[0]) and v[1] >= before[1])
        def left():
            return [(h, p) for h, p in s.nearest(r, "PickUp", 20, "Rock_Dynamic")]   # dropped ones only; his feet may push one a few metres
        for _ in range(5):
            now = left()
            if not now:
                break
            h, p = now[0]
            g.run(*s.before_it(p, 1, 60), "wait 1.2", "call %s PickUp.GrabEnter" % h, "wait 0.3", "hold Take 1.2", "wait 1.6", errors_ok=True)
            print("OWN", way, "took at", e2e.fmt(p), "bag", s.many(r, s.ROCK), flush=True)
        r.read("%s: picked up: stones in the bag, own ones left" % way, "3, 0", [s.many(r, s.ROCK), len(left())], lambda v: v == [3, 0])
        r.look("%s: before WATCH, in the replay, after" % way, way + "-before", way + "-replay", way + "-after")


STEPS = [("cost", "the cost and the file's size", ["T-2611"], cost, True), ("own", "three own stones after ESC, GO and the end", ["T-2612"], own, True)]
LEFT = {}
