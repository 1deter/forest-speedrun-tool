"""Round 39 of the test plan (final-test-plan.md): fish, birds, rides and the watcher's own water and breath. Played by
scripts/play-round.py. T-2331.md 1 to 4 and 10 and T-2150.md 3, 4 and 6 have passed; a raft that is rowed is round 38's."""
import re
import time

import e2e

NAME = "water, birds and rides"
FILES = "both"

ME = "static:TheForest.Utils.LocalPlayer"
POND, SHARK, GEESE = (722.8, 57.9, 401.9), (1092.0, 37.0, 1400.0), (671.9, 62.2, 402.8)
FISH, SEA, BIRDS, SLED, GLIDE, DRY, WET = ("e2e-r39-" + n for n in ("fish", "shark", "birds", "sled", "glider", "dry", "rain"))
DIVE = ("tp 330 33 1405 0", "hold Crouch 2", "wait 1.6")
WEATHER = "static:TheForest.Utils.Scene WeatherSystem"
PLOT = (618.0, -711.0)      # the sled is pushed north from it: not through the spots' end box at (638, -693)
WINGS = (("birds", r"lb_|bird|crow|sparrow|gull"), ("geese", r"goose|geese"))


def lib(r):
    return r.shared("replays")


def side(r):
    return r.shared("side_by_side")


def built(r):
    return r.shared("buildings")


def place(r, block):
    m = side(r).PLACE.search("\n".join(block.lines))
    return tuple(float(v) for v in m.groups()) if m else None


def copies(r):
    """The kinds of the replay's animals that are switched on, with how many of each."""
    out = {}
    for l in r.g.run("find ForestOverlay_Actor_animal", errors_ok=True)[0].lines:
        m = re.search(r"ForestOverlay_Actor_animal:([\w ]+)", l)
        if m and "[inactive]" not in l:
            out[m.group(1)] = out.get(m.group(1), 0) + 1
    return out


# --- step 1, 2: fish, sharks, birds ------------------------------------------------------------------------------


def at_place(at, name, looks=3, gap=9, pitch=25):
    """There for half a minute, with a picture every `gap` seconds."""
    def act(r, out):
        r.g.run("tp %.1f %.1f %.1f 0" % at, *side(r).tilt(pitch), "wait 1")
        for i in range(looks):
            r.g.run("wait %d" % gap)
            side(r).moment(r, out, "%s-%d" % (name, i + 1))
    return act


def animals(r, sid, acts, kinds, what):
    """A film among animals: `kinds` = (their name, the word one of the copies must hold), each looked for by itself."""
    s = side(r)
    out = s.film(r, sid, [(1.5 if i == 0 else 0, a, None) for i, a in enumerate(acts)] + [(0, ("wait 0.5",), "end")], state={"hands": True})
    actors = s.recorded(out, "actors")
    r.read("%s: the run's record, actors" % what, "1 or more", actors[:1], lambda v: v != [] and v[0] >= 1)
    mark = s.show(r, sid)
    s.view(r, "FirstPerson")
    names, seen = [n for n in sorted(out["at"], key=lambda n: out["at"][n]["t"]) if n != "end"], {}
    for n in names:
        r.g.run(*s.stand(r, out["at"][n]["t"]))
        for k, many in copies(r).items():
            seen[k] = max(seen.get(k, 0), many)
    print("copies in the replay:", seen)
    for name, word in kinds:
        if any(re.search(word, k, re.I) for k in seen):
            r.read("%s: the replay's copies by kind, %s" % (what, name), "one or more", {k: n for k, n in seen.items() if re.search(word, k, re.I)}, lambda v: sum(v.values()) >= 1)
            continue
        r.by_hand("%s: no copy of %s in the replay; was one within 40 m in the run's pictures? If yes it is a fault, else play the step again at another time of day" % (what, name))
    s.beside(r, out, names, "%s: each where it was in the run, of the same size and kind; none of the watcher's own" % what, crop=None)
    s.over(r, mark)


def fish(r):
    animals(r, FISH, [at_place((POND[0], POND[1] + 1.5, POND[2]), "pond", pitch=40)], (("fish", "fish"),), "30 s at the pond")


def shark(r):
    animals(r, SEA, [at_place(SHARK, "sea", pitch=5)], (("sharks", "shark"),), "30 s in the sharks' water")
    r.by_hand("swim through a shark's copy in a replay (FREE CAM out of it, your own body there): no harm")


def reading(r):
    m = re.findall(r"Replay actors: reading birds:(\w+) geese:(\w+)", r.said(0))
    return list(m[-1]) if m else None


def birds(r):
    acts = [at_place((640.0, 95.1, -660.0), "birds", pitch=-10), at_place(GEESE, "geese", pitch=0)]
    animals(r, BIRDS, acts, WINGS, "30 s among birds and 30 s at the lake with geese")
    r.read("the log: reading birds, geese", "True, True", reading(r), lambda v: v == ["True", "True"])
    animals(r, BIRDS + "-2", acts, WINGS, "the same once more in this launch")
    r.by_hand("motion blur on in the game's options, own birds near, WATCH: no smear or hole where one of your own is hidden (T-2331.md 5)")


# --- step 3: the sled and the glider ---------------------------------------------------------------------------


def rides(r):
    """The game's own grab of each; it moves with him, then stays where he left it."""
    s, b, g = side(r), built(r), r.g
    b.clean(r)

    def before(kind):
        def go(r):
            b.must(r, kind, *PLOT, back=8)
            f = lib(r).first(r)
            return ["tp %.2f %.2f %.2f 270" % (f.X, f.Y + 0.2, f.Z), "wait 1"]
        return go

    def sled(r, out):
        found = b.of(r, "activateSledPush", *PLOT, 9)
        if not found:
            return
        at = found[0][1]
        g.run(b.ALL.probe("Stand", at[0], at[2] - 1.5, 0), "wait 1", "call %s activateSledPush.enableSled" % found[0][0], "wait 2", errors_ok=True)
        s.moment(r, out, "sled-held")
        was = s.nearest(r, "activateSledPush", 12)
        g.run("axis Vertical 1 4", "wait 2")
        s.moment(r, out, "sled-pushed")
        g.run("wait 2.5")
        now = s.nearest(r, "activateSledPush", 12)
        out["went"] = e2e.dist(was[0][1], now[0][1]) if was and now else 0
        g.run("press Take", "wait 1.5")
        s.moment(r, out, "sled-left")
        g.run("axis Vertical -1 2", "wait 2.5")
        s.moment(r, out, "sled-behind")

    def glider(r, out):
        out["glider"] = b.call(r, "activateHangGlider", *PLOT, "SendPickupGlider", within=9)
        g.run("wait 1.5")
        s.moment(r, out, "glider-held")
        y = lib(r).first(r).Y
        g.run("tp 660 %.1f -730 270" % (y + 45), "wait 1.6")
        s.moment(r, out, "flies-1")
        g.run("wait 1.5")
        s.moment(r, out, "flies-2")
        g.run("wait 1.5", "press Drop", "wait 2.5")
        s.moment(r, out, "glider-down")
    out = s.film(r, SLED, [(1.5, sled, None), (0, ("wait 0.5",), "end")], state={"hands": True, "prepare": before("LogSled")})
    if out.get("went", 0) < 1:
        r.by_hand("the sled did not move by a call (%.1f m): push one 20 m by hand in a run and leave it, WATCH: it goes with the runner and stays where they left it" % out.get("went", 0))
    mark = s.show(r, SLED)
    names = [n for n in ("sled-held", "sled-pushed", "sled-left", "sled-behind") if n in out["at"]]
    for sight in ("FirstPerson", "ThirdPerson"):
        if names:
            s.beside(r, out, names, "one sled, before the runner while pushed, left where they let go", sight=sight, tag=sight, crop=None)
    s.over(r, mark)
    b.clean(r)
    out = s.film(r, GLIDE, [(1.5, glider, None), (0, ("wait 0.5",), "end")], state={"hands": True, "prepare": before("HangGlider")})
    if not out["glider"]:
        r.by_hand("the glider could not be taken by a call: fly one in a run and land, WATCH: it is over the runner in the air, lies where it was dropped")
    mark = s.show(r, GLIDE)
    names = ("glider-held", "flies-1", "flies-2", "glider-down")
    s.beside(r, out, names, "the glider in the hands, in the air, dropped: as in the run")
    s.beside(r, out, names, "the same from behind: one glider, over the runner in the air", sight="ThirdPerson", tag="third", crop=None)
    s.over(r, mark)


# --- step 4: breath and rain ------------------------------------------------------------------------------------


def breath(r):
    """T-1367: a run without a start state watched from under water for a minute."""
    s, x, g = side(r), lib(r), r.g
    s.film(r, DRY, [(70, ("wait 0.5",), "end")])
    lungs = lambda: s.number(g.run("get player PlayerStats.AirBreathing.CurrentLungAirTimer.Elapsed.TotalSeconds")[0])
    health = lambda: s.number(g.run("get player PlayerStats.Health")[0])
    r.cheats(GodMode=False, NoEnemies=True)
    r.undo("set static:Cheats GodMode true", "release all", "tp 640 95.2 -693 270")
    g.run(*DIVE, "wait 3")
    if not lungs():
        return r.stop("he uses no breath: is he under water at (330, 33, 1405)?")
    r.look("before it: the watcher under water, the breath's ring on", r.shot("under-before"))
    was, clock = [lungs(), health()], time.time()
    mark = r.mark()
    x.watch(r, DRY)
    outside = time.time() - clock
    g.run("wait 60", timeout=100)
    r.shot("under-replay")
    here, clock = r.said(mark), time.time()
    x.leave(r)
    now = [lungs(), health()]
    outside += time.time() - clock
    r.look("right after it: the same breath, no red, no drowning", "under-before", r.shot("under-after"))
    g.run("tp 640 95.2 -693 270", "wait 1")
    r.read("60 s of a replay from under water: seconds of breath used before and after it, health before and after", "%.0f s more at the most (the way in and out), the same health" % outside,
           [was[0], now[0], was[1], now[1]] if "Replay camera: on" in here and None not in was + now else None, lambda v: v[1] > 0 and v[1] - v[0] <= outside + 1 and v[3] >= v[2] - 1)


def rain(r):
    """T-2150.md 7 and what was left of 5: rain of his own, then a dry run watched; RESTART out of a wet one."""
    s, b, x, g = side(r), built(r), lib(r), r.g
    b.clean(r)
    s.film(r, DRY, [(70, ("wait 0.5",), "end")])
    r.undo("call %s.AllOff" % WEATHER, "set %s.Raining false" % WEATHER)
    b.must(r, "WaterCollector", *PLOT, back=5)

    def water():
        found = s.nearest(r, "RainCollector", 60)
        if not found:
            return None
        v = [s.number(q) for q in g.run("get %s RainCollector._source._amount" % found[0][0], "get %s RainCollector._lastUpdateTime" % found[0][0], errors_ok=True)]
        return None if None in v else [round(n, 3) for n in v]

    def pours():
        g.run("call %s.TurnOn Heavy" % WEATHER)
    dry = water()
    if dry is None:
        return r.stop("no rain collector stands at the plot, or its water is not told")
    pours()
    r.until("the collector fills in his own rain", lambda: (water() or dry)[0] > dry[0], 90)
    x.watch(r, DRY)
    a = water()
    g.run("wait 65", timeout=100)
    z = water()
    r.shot("dry-run")
    x.leave(r)
    r.read("his own rain, a dry run watched for 65 s: the collector's water and its clock, at its start and end", "the same", [a, z] if a and z else None, lambda v: v[0] == v[1])
    pours()
    more = lambda: (water() or z or dry)[0]
    r.until("it fills on after the replay", lambda: more() > (z or dry)[0], 90)
    g.run("call %s.AllOff" % WEATHER, "set %s.Raining false" % WEATHER, "wait 1")
    out = s.film(r, WET, [(1.5, lambda r, out: pours(), None), (40, None, "rains"), (70, ("wait 0.5",), "end")])
    g.run("call %s.AllOff" % WEATHER, "set %s.Raining false" % WEATHER, "wait 2")
    day = lambda: s.number(g.run("get static:TheForest.Utils.Scene Clock.ElapsedGameTime", errors_ok=True)[0])
    first = day()
    g.run("wait 20")
    begun, began = day(), time.time()
    a_second = (begun - first) / 20 if None not in (first, begun) else None
    mark = r.mark()
    x.watch(r, WET)
    a, watched = water(), time.time()
    g.run("wait 62", timeout=100)
    z = water()
    on = "Replay camera: on" in r.said(mark)
    s.hold(r)
    s.beside(r, out, ("rains",), "the run's rain falls in the replay as it did", tag="wet", crop=None)
    watched = time.time() - watched
    g.run("restart " + WET, "wait 2", timeout=200)
    r.until("RESTART leaves the replay", lambda: not x.on(r), 15)
    after, end = water(), day()
    outside = time.time() - began - watched
    r.read("a wet run watched for 62 s: the collector's water and its clock, at its start and end", "the same", [a, z] if on and a and z else None, lambda v: v[0] == v[1])
    # The collector dries by the game's own clock, stamped once a minute: that clock must not have run on with the replay.
    most = a_second * (outside + 5) if a_second else None
    r.read("RESTART while it rains there: days the watcher's own clock went on since before WATCH (%.0f s of it outside the replay)" % outside, "%.4f at the most" % most if most else "what passed outside",
           round(end - begun, 4) if most and end is not None else None, lambda v: 0 <= v <= most)
    found = s.nearest(r, "RainCollector", 60)
    dries = s.number(g.run("get %s RainCollector._waterDryOutPerDay" % found[0][0], errors_ok=True)[0]) if found else None
    # It dries by that much a day from its own last stamp on, and nothing rained outside the replay.
    least = a[0] - dries * max(0, end - a[1]) if a and None not in (dries, end) else None
    r.read("its water before, after; its clock, the game's", "no more water, %s at the least by its drying; its clock not put back and not past the game's" % ("%.3f" % least if least is not None else "not told"),
           [a[0], after[0], after[1], end] if after and least is not None else None, lambda v: least - 0.002 <= v[1] <= v[0] and a[1] - 0.001 <= v[2] <= v[3] + 0.001)
    if not after:
        return r.stop("no collector's water is told after RESTART: is it still there?")
    g.run("release all", "tab close")
    if x.first(r).holding(g):       # RESTART waits for the first move with the game's time stopped: nothing would rain into it
        g.run("axis Vertical 1 0.3", "wait 0.5")
    full = False
    for _ in range(3):
        pours()
        for _ in range(12):
            g.run("wait 5")
            filled = water()
            full = filled is not None and filled[0] > after[0]
            if full:
                break
        if full:
            break
        print("not filling: water", water(), "raining", g.get(WEATHER.split(" ")[0], WEATHER.split(" ")[1] + ".Raining"), "held", g.get("static:ForestOverlay.Game.HeldSteps", "Held"))
    raining = g.get(WEATHER.split(" ")[0], WEATHER.split(" ")[1] + ".Raining")
    r.read("in his own rain after that: does it fill again, does it rain, is it held as under a replay", "True, True, False", [str(full), raining, g.get("static:ForestOverlay.Game.HeldSteps", "Held")] if raining == "True" and filled else None,
           lambda v: v == ["True", "True", "False"])


STEPS = [
    ("1", "fish at the pond", ["T-1255"], fish, False),
    ("1s", "sharks", ["T-1255"], shark, False),
    ("2", "birds and geese, twice", ["T-1258", "T-2331"], birds, False),
    ("3", "the sled and the glider", ["T-1214"], rides, False),
    ("4", "a replay from under water", ["T-1367"], breath, False),
    ("4r", "own rain and a run's rain at a collector", ["T-2150"], rain, False),
]
LEFT = {"T-1214": "the raft: round 38's step 3", "T-2331": "motion blur: by hand"}
