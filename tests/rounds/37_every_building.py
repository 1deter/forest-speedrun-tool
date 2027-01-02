"""Round 37 of the test plan (final-test-plan.md): every kind of building. Played by scripts/play-round.py. The whole test of
every blueprint (scripts/all-blueprints.py) has passed; here are the kinds it could not build, what else T-1588.md still
wants (8, 11, 14, 16, 22 is round 33's), and with --alone the frames beside a base."""
import argparse
import re

import e2e

NAME = "every kind of building"
FILES = "both"

BIG = "e2e-r37-big"
KINDS = ("LeafShelter", "Tower", "Church", "Fire")
PLOTS = ((636.0, -712.0), (660.0, -712.0), (612.0, -712.0), (636.0, -735.0))
UNBUILT = ("DryingRack", "FloorHole", "PlatformBridge", "WallDefensiveReinforcement")
BESIDE, SWEEP = (618, -705), 50     # where the reading is taken; how far the recorder looks (Game/SceneWatch.cs)
SPENT = "call static:ForestOverlay.Game.SceneWatch Spent"
PC = "static:ForestOverlay.Game.BuildProbe"


def lib(r):
    return r.shared("replays")


def side(r):
    return r.shared("side_by_side")


def built(r):
    return r.shared("buildings")


def whole_test(r, **how):
    """scripts/all-blueprints.py's own test, in this play's game."""
    b = built(r)
    to = r.folder / "blueprints"
    to.mkdir(parents=True, exist_ok=True)
    t = b.ALL.Test(r.context(), to, argparse.Namespace(**dict({"slot": e2e.SLOT, "only": None, "frames": False, "at": None, "reach": 240}, **how)))
    try:
        t.everything()
    except e2e.Fail as e:
        r.stop("the test of the blueprints: %s" % e)
        return None, to
    return t, to


def unbuilt(r):
    t, to = whole_test(r, only=list(UNBUILT))
    if t is None:
        return
    got = {k: ("built" if not v.get("fail") else v["fail"]) for k, v in t.data["kinds"].items() if k in UNBUILT}
    print("the kinds never built so far:", got)
    if (to / "results.json").exists():
        print(built(r).ALL.report(to))
    stand = [k for k, v in got.items() if v == "built"]
    rest = [k for k in UNBUILT if k not in stand]
    if stand:
        _, found = built(r).ALL.compare(to)
        r.read("%s, run against replay: looks that differ" % ", ".join(stand), "0 (log.txt has the report)",
               sum(1 for k in stand for stages in found.get(k, {}).values() for d in stages.values() if d) if all(found.get(k) for k in stand) else None, lambda v: v == 0)
    if rest:
        r.by_hand("the test could not build %s: each once by hand in a run where the game offers it (a hole in a floor, a bridge between two platforms, sticks on a defensive wall), WATCH: there from its moment, once" % ", ".join(rest))


# --- step 2: a fire, the file, WATCH with and without it ---------------------------------------------------------


def big(r):
    s, b, g, x = side(r), built(r), r.g, lib(r)
    b.clean(r)

    def fires(r, out):
        out["wrong"] = {k: w for k, w in ((k, b.put(r, k, *at, back=10, reach=10)) for k, at in zip(KINDS, PLOTS)) if w}
        stands = b.of(r, "Fire2", *PLOTS[3], within=10)     # it may stand some metres off its plot
        at = (stands[0][1][0], stands[0][1][2]) if stands else PLOTS[3]
        g.run(*b.look_at(*at, back=5))
        b.seen("unlit", *at, 6)(r, out)
        out["lit"] = b.light(r, *at)
        g.run("wait 2")
        b.seen("lit", *at, 6)(r, out)
    out = s.film(r, BIG, [(1.5, fires, None), (0, ("wait 0.5",), "end")], state={"hands": True})
    print("not put up:", out["wrong"])
    if "Fire" in out["wrong"] or not out["lit"] or not b.did(r, "unlit", "lit", "light a fire built in a run, WATCH: flames and light on it, its logs once"):
        r.stop("the fire was not put up and lit: %s" % (out["wrong"].get("Fire") or "lit %s" % out["lit"]))
    files = sorted(x.files(r).runs(BIG), key=lambda p: p.stat().st_size)
    if not files:
        return r.stop("the run's file is not on disk")
    to = r.folder / "sizes.txt"
    g.run('call %s Sizes "%s" "%s"' % (PC, files[-1], to))
    print("the run's file: %.0f KB; what it is made of:\n%s" % (files[-1].stat().st_size / 1024, to.read_text(encoding="utf-8") if to.exists() else "not said"))
    r.read("the parts of the file%s are told, by BuildProbe Sizes (log.txt has the table; the whole test's file was 1287 KB)" % "".join(" (without the %s)" % k for k in out["wrong"]), "3 lines or more",
           len(to.read_text(encoding="utf-8").splitlines()) if to.exists() else None, lambda v: v >= 3)
    took = {}
    for on in ("false", "true"):
        r.set("practicerun", "_replayBuildingsCfg.Value", on)
        g.run("wait 1", s.SPIKES)
        mark = r.log.mark()
        x.watch(r, BIG)
        g.run("wait 2.5")
        took[on] = s.longest(r)
        print("buildings %s: %s" % (on, "; ".join(l.split("]", 1)[-1].strip() for l in r.said(mark).splitlines() if "Replay start:" in l) or "no 'Replay start:' line"))   # T-2614
        x.leave(r)
        g.run("wait 2")
    large = [k for k in KINDS[:3] if k not in out["wrong"]]      # a fire alone says nothing about a large base
    r.read("WATCH's longest frame, ms, with %s and the fire: buildings off, on" % (", ".join(large) or "no large building"), "each under 300 (round 32)", [took["false"], took["true"]] if large and None not in took.values() else None, lambda v: max(v) < 300)
    mark = s.show(r, BIG)
    b.same(r, out, ("unlit", "lit"), "a fire built and lit in the run")
    s.beside(r, out, ("unlit", "lit"), "the flames and the light stand on the fire, its logs once")
    s.over(r, mark)


def bones(r):
    """T-1588.md 16: five loose stones of the watcher's own through a whole WATCH."""
    s, g, x = side(r), r.g, lib(r)
    if not s.known(r, BIG):
        return r.stop("step 2 has made no run in this play: play both together")
    x.watch(r, BIG)   # its start state once, so that he stands where the replay begins
    x.leave(r)
    s.named(r, s.ROCK)
    g.run(s.add(s.ROCK, 5))
    had = {h for h, _ in s.nearest(r, "PickUp", 12)}
    for _ in range(5):
        g.run("call %s Inventory.FakeDrop %d null" % (s.ME, s.ROCK), "wait 0.6", errors_ok=True)
    g.run("wait 1")
    mine = [at for h, at in s.nearest(r, "PickUp", 12) if h not in had]     # by place: after a replay they are made again
    if len(mine) < 5:
        r.by_hand("five stones could not be dropped by a call: drop five, stay within 10 m of them through a whole WATCH and after it: all five are still there")
        return
    mark = s.show(r, BIG)
    speed = "set %s._clock.SpeedIndex" % s.runner(r)
    r.undo(speed + " 3")
    g.run(speed + " 4", "call %s._clock.TogglePause" % s.runner(r))
    r.until("the replay's end, at twice the speed", lambda: x.get(r, "_clock.AtEnd") == "True", 200)
    g.run(speed + " 3")
    s.over(r, mark)
    g.run("wait 1")
    left = [at for _, at in s.nearest(r, "PickUp", 20)]
    r.read("the five loose stones, after the replay", "5", sum(any(e2e.dist(a, b) < 0.6 for b in left) for a in mine), lambda v: v >= 5)


def ten_fires(r):
    """T-1890 step 32 (T-1588.md): what the recorder's reading costs as it first meets a base with ten fires, unlit, then lit."""
    s, b, g = side(r), built(r), r.g
    spots = [(600.0 + 9 * (i % 5), -712.0 - 9 * (i // 5)) for i in range(10)]
    shelters = [(x, z) for z in (-745.0, -665.0) for x in (594.0, 618.0, 642.0)]
    far = max(((x - BESIDE[0]) ** 2 + (z - BESIDE[1]) ** 2) ** 0.5 for x, z in spots + shelters)
    if far > SWEEP:
        return r.stop("a building stands %.0f m from the reading place, the recorder reads %d m" % (far, SWEEP))
    worst = {}
    for lit in (False, True):
        b.clean(r)
        for at in spots:
            b.must(r, "Fire", *at)
        for at in shelters:
            b.must(r, "LeafShelter", *at, back=9)
        g.run(b.ALL.probe("Stand", *BESIDE, 180), "wait 1.5")     # the fires are looked for within 60 m of him
        if lit and not all([b.light(r, *at) for at in spots]):
            return r.stop("a fire has nothing to light")

        def met(r, out):
            g.run(b.ALL.probe("Stand", *BESIDE, 180), "wait 8")
            out["spent"] = b.said(g.run(SPENT)[0])
            out["burn"] = [b.lit(r, *at) for at in spots].count("True")
        g.run(SPENT)     # it starts to count anew here; some of the base is met at the run's start already, so the whole run is read
        out = s.film(r, "e2e-r37-fires-" + ("lit" if lit else "out"), [(1.5, met, None)])
        if out["burn"] != (10 if lit else 0):
            return r.stop("%d of the ten fires burnt at the reading" % out["burn"])
        m = re.search(r"(\d+) buildings.* worst ([\d.]+) ms", out["spent"])
        print("lit" if lit else "unlit", out["spent"])
        worst[lit] = float(m.group(2)) if m and int(m.group(1)) >= 16 else None
    r.read("the recorder's worst reading as it meets six shelters and ten fires, ms: unlit, lit", "0.5 more at the most with them lit", [worst[False], worst[True]] if None not in worst.values() else None, lambda v: v[1] - v[0] <= 0.5)


def base(r):
    built(r).clean(r)     # step 4's start state, taken before the whole test covers the ground it stands on
    t, _ = whole_test(r, frames=True)
    if t is None:
        return
    f = t.data.get("frames")
    ms = {k: 1000 * sum(1 / v[0] for v in f[k]) / len(f[k]) for k in ("on", "off")} if f and f.get("on") and f.get("off") else None
    r.read("beside the base: the mean frame with the recorder, ms, more than without it", "about 0.1", round(ms["on"] - ms["off"], 3) if ms else None, lambda v: round(v, 1) <= 0.1)
    r.by_hand("T-1588.md 4 on water: a large raft and a houseboat that float in the lake, a run beside them, `%s` before and after 60 s: as little a reading as on land" % SPENT)
    r.read("frames of 20 ms or more in the same walks: with the recorder, without", "no more with it", [sum(v[1] for v in f[k]) for k in ("on", "off")] if ms else None, lambda v: v[0] <= v[1])


STEPS = [
    ("1", "the kinds nobody could build", ["T-1586"], unbuilt, False),
    ("2", "a lit fire, the run's file", ["T-1588"], big, False),
    ("2b", "five loose stones", ["T-1588"], bones, False),
    ("3", "frames beside a base", ["T-1588"], base, True),
    ("4", "ten lit fires met by the recorder", ["T-1890"], ten_fires, True),
]
LEFT = {"T-1588": "8 beside round 33's; 22 is round 33's step 1p; 4 on water: by hand", "T-1890": "32 against the build 624ae72d1: not done, lit is measured against unlit"}
