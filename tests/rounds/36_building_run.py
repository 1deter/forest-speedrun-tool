"""Round 36 of the test plan (final-test-plan.md): what a run builds, in its replay. Played by scripts/play-round.py. The
Dev build's BuildProbe puts the buildings up; what is drawn round each is listed in the run and in the replay and compared
(buildings.py). What T-1520, T-1584 and T-1587 passed with is seen here once more beside the rest."""
NAME = "building in a run"
FILES = "both"

ME = "static:TheForest.Utils.LocalPlayer"
BUILT, STANDING, GATES, RACKS, COUNTS, HOUSE = ("e2e-r36-" + n for n in ("built", "standing", "gates", "racks", "counts", "house"))
PLOTS = ((636.0, -711.0), (654.0, -711.0), (618.0, -711.0), (636.0, -729.0), (654.0, -729.0))


def lib(r):
    return r.shared("replays")


def side(r):
    return r.shared("side_by_side")


def built(r):
    return r.shared("buildings")


# --- step 1: put up in the run ------------------------------------------------------------------------------


KINDS = ("LeafShelter", "WallDoorway", "Stairs", "Dock", "RabbitTrap")


def up(kind, at, finish=True):
    """The empty plot, then the building on it, both listed."""
    def act(r, out):
        b = built(r)
        r.g.run(*b.look_at(*at, back=9))
        b.seen(kind + "-empty", *at, 9, picture=False)(r, out)
        out.setdefault("wrong", {})[kind] = b.put(r, kind, *at, back=9, finish=finish)
        r.g.run("wait 1.5")
        b.seen(kind, *at, 9)(r, out)
    return act


def pairs(r, out, kinds, what, tag="replay"):
    """Each plot empty until its building was put up, and the building then as in the run."""
    b = built(r)
    for kind in kinds:
        if out["wrong"].get(kind):
            r.by_hand("%s could not be put up here (%s): build one in a run by hand, WATCH: not there before, right after" % (kind, out["wrong"][kind]))
            continue
        b.same(r, out, (kind + "-empty",), "%s, before the %s was put up" % (what, kind), tag=tag)
        b.same(r, out, (kind,), "%s, the %s" % (what, kind), base=kind + "-empty", tag=tag)


def in_run(r):
    s, b = side(r), built(r)
    b.clean(r)
    out = s.film(r, BUILT, [(1.5 if i == 0 else 0, up(k, at), None) for i, (k, at) in enumerate(zip(KINDS, PLOTS))] + [(0, ("wait 0.5",), "end")], state={"hands": True})
    mark = s.show(r, BUILT)
    pairs(r, out, KINDS, "the save as before the run")
    s.beside(r, out, [k for k in KINDS if k in out["at"]], "the built models, not boxes; no blueprint left under the stairs or the dock", crop=None)
    s.over(r, mark)


def standing(r):
    """The same watched while all of it still stands in the watcher's world."""
    s, b = side(r), built(r)
    b.clean(r)
    out = s.film(r, STANDING, [(1.5 if i == 0 else 0, up(k, at), None) for i, (k, at) in enumerate(zip(KINDS, PLOTS))] + [(0, ("wait 0.5",), "end")])
    if not b.of(r, "BuildingHealth", *PLOTS[0], 9):
        return r.stop("the run's buildings do not stand in the watcher's world any more: this step is about just that (play it again)")
    mark = s.show(r, STANDING)
    pairs(r, out, KINDS, "all still standing", tag="standing")
    s.over(r, mark)
    r.g.run(*b.look_at(*PLOTS[0], back=12))
    r.look("after it: the watcher's own buildings are drawn again", r.shot("own-buildings"))


# --- step 2: gates and doors ----------------------------------------------------------------------------------


def turn(at, name, shut):
    """The gate's leaves turned as its key does it: the call alone moves nothing, its own Update turns them once it is on."""
    def act(r, out):
        b, kind = built(r), "WallDefensiveGate"
        found = b.of(r, kind, *at, 9)
        if found:
            h = found[0][0]
            r.g.run("call %s %s.ToggleDoorStatusAction %s" % (h, kind, str(shut).lower()), "set %s %s._alpha 0" % (h, kind),
                    "set %s %s._currentAction %s" % (h, kind, "Closing" if shut else "Openning"), "set %s %s.enabled true" % (h, kind), "wait 2.5", errors_ok=True)
        out.setdefault("turned", []).append(bool(found))
        b.seen(name, *at, 9)(r, out)
    return act


def through(at, name):
    """A built door is pushed open by the body: he walks into it."""
    def act(r, out):
        r.g.run(built(r).ALL.probe("Stand", at[0], at[1] - 3, 0), "wait 1", "axis Vertical 1 1.2", "wait 0.4", errors_ok=True)
        built(r).seen(name, *at, 9)(r, out)
    return act


def gates(r):
    s, b, g = side(r), built(r), r.g
    b.clean(r)
    old, new, door = PLOTS[0], PLOTS[1], PLOTS[2]

    def before(r):
        b.must(r, "WallDefensiveGate", *old, back=9)
        f = lib(r).first(r)
        return ["tp %.2f %.2f %.2f 270" % (f.X, f.Y + 0.2, f.Z), "wait 1"]
    out = s.film(r, GATES, [
        (1.5, lambda r, out: g.run(*b.look_at(*old, back=9)), None), (0, b.seen("old-shut", *old, 9), None), (0, turn(old, "old-open", False), None), (0, turn(old, "old-shut-again", True), None),
        (0, up("WallDefensiveGate", new), None), (0, turn(new, "new-open", False), None), (0, turn(new, "new-shut", True), None),
        (0, up("WallDoorway", door), None), (0, through(door, "door-open"), None),
        (0, turn(old, "old-left-open", False), None),
    ], state={"hands": True, "prepare": before})
    print("turned:", out.get("turned"), "put up:", out.get("wrong"))
    if not all(out.get("turned") or [False]):
        r.stop("a gate could not be turned: %s, %s" % (out.get("turned"), out.get("wrong")))
    opens = "open and shut one by hand in a run, WATCH: every log turns with its leaf"
    old_ok = b.did(r, "old-shut", "old-open", "the gate from before the run: " + opens)
    new_ok = b.did(r, "new-shut", "new-open", "the gate built in the run: " + opens)
    mark = s.show(r, GATES)
    if old_ok:
        b.same(r, out, ("old-shut", "old-open", "old-shut-again", "old-left-open"), "a gate from before the run, turned three times")
    if new_ok:
        b.same(r, out, ("WallDefensiveGate-empty", "WallDefensiveGate", "new-open", "new-shut"), "a gate built in the run, turned twice")
    if out["wrong"].get("WallDoorway"):
        r.by_hand("a door could not be put up here (%s): build one in a run and walk through it, WATCH: it turns in one piece" % out["wrong"]["WallDoorway"])
    elif b.did(r, "WallDoorway", "door-open", "walk through a door built in a run, WATCH: it turns in one piece"):
        b.same(r, out, ("WallDoorway", "door-open"), "a door built in the run, opened")
        s.beside(r, out, ("WallDoorway", "door-open"), "the door shut, then open: one leaf in one piece", crop=None)
    s.beside(r, out, ("old-shut", "old-open", "WallDefensiveGate", "new-open"), "each gate shut and open, every log with its leaf, the outer ones too", crop=None)
    s.over(r, mark)
    r.by_hand("a gate with two leaves, one from before the run and one built in it, opened, shut and hit; something caught in a trap gate or by a spiked wall: in the replay as in the run")


# --- step 3: racks ---------------------------------------------------------------------------------------------


HOLD = ("WeaponRack", "ArmorMannequin", "SnackHolder", "DryingRackLite", "Garden")


# What the testers carried as these holders took things (pc-2026-12-23j-tester2/s15b.py): a bow, a spear, meat, seeds, bone armour, medicine;
# and the crafted axe: the first two are what the weapon rack is asked for.
CARRIED = (79, 87, 56, 123, 103, 205, 207, 230, 204, 44, 114)
RACK_SLOTS = {"ArmorMannequin": 5, "SnackHolder": 10}


def mine(r, kind, at):
    """The slots (a weapon rack's) or the trigger of the building this step made, not of one that stood there before: they lie up to
    5.2 m off the plot (pc-2026-12-31-tester-2-defn), and an older rack of the save is nearer."""
    part = "WeaponRackSlot" if kind == "WeaponRack" else "MultiItemRack"
    return [f for f in built(r).of(r, part, *at, 9) if f[0] not in getattr(r, "racks_before", ())]


def holds(r, kind, at):
    """What it holds by the game's own fields; None when that is not told."""
    b, s, get = built(r), side(r), lambda *lines: r.g.run(*lines, errors_ok=True)
    if kind in ("DryingRackLite", "Garden"):     # each thing on them is an object of its own
        owner, thing = ("DryingRack", "Cook") if kind == "DryingRackLite" else ("Garden", "GardenDirtPile")
        return sorted(h for h, _ in b.of(r, thing, *at)) if b.of(r, owner, *at) else None
    if kind == "WeaponRack":
        slots = sorted(mine(r, kind, at), key=lambda f: f[1][0])
        got = [s.value(x) for x in get(*["get %s WeaponRackSlot._storedItemId" % h for h, _ in slots])] if slots else [None]
    else:
        rack = mine(r, kind, at)
        got = [s.value(x) for x in get(*["get %s MultiItemRack._storedItemIds[%d]" % (rack[0][0], k) for k in range(RACK_SLOTS[kind])])] if rack else [None]
    return None if None in got else got


def tries(r, kind, at, item):
    """The bridge lines of each way to put one more thing on it with the game's own key, from both sides of it. BuildProbe.Use
    can't: what hangs or lies there is a copy the game makes in that moment, not a picture that is switched on."""
    b = built(r)
    stand = lambda p, off: (b.ALL.probe("Stand", p[0], p[2] + off, 0 if off < 0 else 180), "wait 0.5")
    key = ("wait 0.15", "press Craft 3", "wait 0.8")
    if kind == "WeaponRack":
        slots = sorted(mine(r, kind, at), key=lambda f: f[1][0])
        place = b.place(r, item)
        for ask in ("set %%s WeaponRackSlot._currentAddItem %s" % place, "press Rotate 3")[0 if place is not None else 1:]:     # the one wanted, else what the rack offers next
            for h, p in slots:
                for off in (-0.9, 0.9):
                    yield stand(p, off) + (ask.replace("%s", h),) + key
    elif kind in RACK_SLOTS:
        for h, p in mine(r, kind, at)[:1]:
            for off in (-0.9, 0.9, -1.6, 1.6):
                for k in range(3):
                    yield stand(p, off) + ("set %s MultiItemRack.CurrentSlot %d" % (h, k),) + key
    else:
        for _, p in b.of(r, "DryingRack" if kind == "DryingRackLite" else "Garden", *at)[:1]:
            for off in (-1.4, 1.4, -0.4, 0.4, -2.2, 2.2):
                yield stand(p, off) + (('axis "Mouse Y" -1 0.13', "wait 0.6") if kind == "Garden" else ()) + key
        call = b.hung_by_call(r, at, CARRIED.index(item)) if kind == "DryingRackLite" else None
        if call:     # its key hung nothing for tester-2 in three tries (2026-12-30)
            r.rack_by_call = True
            yield (call, "wait 0.8")


def fill(kind, at, back=2.2, pitch=0):
    """One thing put on it by the game's own key, then another; out["held"] says what it held bare, after one, after both."""
    def act(r, out):
        b, s, g = built(r), side(r), r.g
        r.racks_before = {h for part in ("WeaponRackSlot", "MultiItemRack") for h, _ in b.of(r, part, *at, 30)}
        up(kind, at)(r, out)
        if out["wrong"][kind]:
            return
        x, z = at
        if kind == "WeaponRack" or kind in RACK_SLOTS:     # looked at from before its own slots
            places = [p for _, p in mine(r, kind, at)]
            if places:
                x, z = (sum(p[i] for p in places) / len(places) for i in (0, 2))
        g.run(*[s.add(i, 5) for i in CARRIED], errors_ok=True)
        held = out.setdefault("held", {})[kind] = [holds(r, kind, at)]
        for i in (1, 2):
            now = held[-1]
            for lines in tries(r, kind, at, CARRIED[i - 1]):
                g.run(*lines, errors_ok=True)
                now = holds(r, kind, at)
                if now != held[-1]:
                    break
            held.append(now)
            g.run(b.ALL.probe("Stand", x, z - back, 0), *(s.tilt(pitch) if pitch else ()), "wait %g" % (30 if kind == "Garden" else 1.2), timeout=90)   # a plant just set has no size yet
            b.seen("%s-%d" % (kind, i), *at, 9)(r, out)     # as wide as the bare one's list: did() lays them side by side
        print(kind, "held", held)
    return act


def racks(r):
    s, b = side(r), built(r)
    b.clean(r)
    out = s.film(r, RACKS, [(1.5 if i == 0 else 0, fill(k, at), None) for i, (k, at) in enumerate(zip(HOLD, PLOTS))] + [(0, ("wait 0.5",), "end")], state={"hands": True})
    mark = s.show(r, RACKS)
    if getattr(r, "rack_by_call", False):
        r.by_hand("the drying rack: its key hung nothing for this script, the game's own call hung the food; hang a piece of meat on one by its key in a run, WATCH")
    for kind in HOLD:
        if out["wrong"].get(kind):
            r.by_hand("%s could not be put up here (%s): fill one in a run by hand, WATCH: each thing at its moment" % (kind, out["wrong"][kind]))
            continue
        held = out.get("held", {}).get(kind) or [None]
        ways = "each other than the one before"
        r.read("%s in the run, by the game's own fields: bare, one thing put on, another" % kind, ways, None if None in held else held, lambda v: len(v) == 3 and v[0] != v[1] and v[1] != v[2])
        if None in held or len(held) < 3 or held[0] == held[1]:
            continue     # nothing went on: its replay proves nothing
        for one, two in ((kind, kind + "-1"), (kind + "-1", kind + "-2")):     # held, but is it drawn too? If not, a line by hand
            b.did(r, one, two, "the %s: put a thing on it by hand in a run, WATCH: there at its moment, its icon too" % kind)
        b.same(r, out, (kind, kind + "-1", kind + "-2"), "%s bare, with one thing, with another" % kind, base=kind + "-empty", skinned=0.3 if kind == "WeaponRack" else 0.0)
        s.beside(r, out, (kind, kind + "-1", kind + "-2"), "%s: each thing in its place at its moment, the icons and keys at it as in the run" % kind, crop=None)
    s.over(r, mark)


# --- step 4: counts ----------------------------------------------------------------------------------------------


def sticks(at, name):
    """Two pieces put into the nearest blueprint, as the player's key does; counted by what is drawn there."""
    def act(r, out):
        s, g = side(r), r.g
        found = s.nearest(r, "Craft_Structure", 14)
        if not found:
            return
        h, b = found[0][0], built(r)
        before = b.drawn(r, "sticks-before", *at, 9)
        g.run(*["call %s Craft_Structure.AddIngrendient_Actual 0 true null" % h] * 2, errors_ok=True)
        g.run("wait 1.5")
        now = b.drawn(r, "sticks-after", *at, 9)
        out.setdefault("put", {})[name] = len([d for d in b.ALL.differences(before, now) if b.MADE.search(d[1].root)]) if before and now else 0
        s.moment(r, out, name)
    return act


def counts(r):
    s, b, g = side(r), built(r), r.g
    b.clean(r)

    out = s.film(r, COUNTS, [
        (1.5, up("LeafShelter", PLOTS[0], finish=False), None), (0, b.up_to(PLOTS[0], b.COUNT, "hut-none"), None), (0, sticks(PLOTS[0], "hut-two"), None),
        (0, up("StickHolder", PLOTS[1], finish=False), None), (0, b.up_to(PLOTS[1], b.COUNT, "holder-none"), None), (0, sticks(PLOTS[1], "holder-two"), None), (0, b.up_to(PLOTS[0], b.COUNT, "hut-again"), None), (0, ("wait 0.5",), "end"),
    ], state={"hands": True})
    print("pieces put in, by what is drawn:", out.get("put"))
    if len(out.get("put", {})) < 2 or not all(out["put"].values()):
        r.stop("nothing could be put into one of the blueprints: %s, %s" % (out.get("put"), out.get("wrong")))
    mark = s.show(r, COUNTS)
    names = ("hut-none", "hut-two", "holder-none", "holder-two", "hut-again")
    b.told(r, out, ("hut-none", "holder-none", "hut-again"), "the count over each blueprint")
    s.beside(r, out, names, "the counts over each blueprint, what is missing and the keys beside it: the run's numbers", crop=None)
    toggle = "call %s._clock.TogglePause" % s.runner(r)
    g.run(*s.stand(r, out["at"]["hut-none"]["t"] + 0.3))
    speed = "set %s._clock.SpeedIndex" % s.runner(r)
    r.undo(speed + " 3")
    g.run(speed + " 1", toggle, "wait 3", toggle, "wait 0.3")
    if lib(r).get(r, "_clock.Speed") != "0.25":
        r.stop("the replay did not go at a quarter of the speed")
    r.look("a quarter of the speed, 0.75 s on: one count, no flicker", r.shot("counts-slow"))
    g.run(speed + " 3")
    s.view(r, "Free")
    g.run(*s.stand(r, out["at"]["hut-two"]["t"]))
    r.look("FREE CAM: no counts and no keys of the runner's", r.shot("counts-free"))
    s.over(r, mark)


# --- step 5: the house over a building ---------------------------------------------------------------------------


def house(r):
    s, b, g, x = side(r), built(r), r.g, lib(r)
    b.clean(r)
    old, new = PLOTS[0], PLOTS[2]

    def before(r):
        b.must(r, "LeafShelter", *old, back=9)
        f = x.first(r)
        return ["tp %.2f %.2f %.2f 270" % (f.X, f.Y + 0.2, f.Z), "wait 1"]

    def back(at, metres):
        return lambda r, out: g.run(b.ALL.probe("Stand", at[0], at[1] - metres, 0), "wait 2")
    out = s.film(r, HOUSE, [
        (1.5, up("LeafShelter", new), None), (0, back(new, 8), "hut-8-m"), (0, back(new, 20), "hut-20-m"), (0, back(new, 40), "hut-40-m"),
        (0, back(old, 8), "own-8-m"), (0, back(old, 30), "own-30-m"), (0, ("wait 0.5",), "end")], state={"hands": True, "prepare": before})
    if out["wrong"].get("LeafShelter"):
        r.stop("the hut was not built: " + out["wrong"]["LeafShelter"])
    mark = s.show(r, HOUSE)
    names = ("hut-8-m", "hut-20-m", "hut-40-m", "own-8-m", "own-30-m")
    s.beside(r, out, names, "the white house over the run's hut and over the older shelter: same place, size and brightness, once each", crop=None)
    g.run(*s.stand(r, out["at"]["hut-8-m"]["t"]))
    g.run("call %s.TouchBar" % s.runner(r), "wait 0.3")
    r.look("the replay bar and the overlay's HUD are drawn over the icons", r.shot("bar-over-icon"))
    r.window(1280, 720)
    g.run(*s.stand(r, out["at"]["hut-8-m"]["t"]))
    r.look("the same run in a window of 1280x720: the house as large beside the hut as in the run", "run-hut-8-m", r.shot("house-small"))
    s.over(r, mark)
    r.by_hand("an older run beside a building (one of a version before v0.24.497): the watcher's own house icons as before, no error")


def many(r):
    """T-1551.md 10, ALONE: frames beside 20 buildings while a run records."""
    b, g, s = built(r), r.g, side(r)
    b.clean(r)
    fails = []
    for i in range(20):
        at = (600.0 + 9 * (i % 5), -712.0 - 9 * (i // 5))
        wrong = b.put(r, "LeafShelter", *at, back=6)
        if wrong:
            fails.append(wrong)
    if len(fails) > 4:
        return r.stop("only %d of 20 shelters stand: %s" % (20 - len(fails), fails[0]))

    def stood(name):
        def act(r, out):
            g.run(b.ALL.probe("Stand", 618, -704, 180), "wait 3", s.SPIKES, "wait 10")
            out[name] = s.longest(r)
            a = g.run("get static:UnityEngine.Time frameCount", "get static:UnityEngine.Time realtimeSinceStartup", "wait 10", "get static:UnityEngine.Time frameCount", "get static:UnityEngine.Time realtimeSinceStartup")
            n = [s.number(v) for v in (a[0], a[1], a[3], a[4])]
            out[name + "-ms"] = round(1000 * (n[3] - n[1]) / (n[2] - n[0]), 2) if None not in n and n[2] > n[0] else None
        return act
    got = {}
    stood("still")(r, got)
    out = s.film(r, HOUSE + "-many", [(1.5, stood("recorded"), None)])
    got.update({k: out.get(k) for k in ("recorded", "recorded-ms")})
    # a number, no verdict: one pair, never by turns, and a whole run (its timer, body, enemies) against none. The limit
    # of 0.1 ms a frame is the building recorder's alone (decisions.md): round 37 step 3 measures it, on and off by turns
    ms = [got.get("still-ms"), got.get("recorded-ms")]
    r.by_hand("frames beside 20 buildings, a number to note, no limit: %s" % ("not read" if None in ms else "%.2f ms without a run, %.2f in a whole one (0.08 to 0.33 more in earlier plays)" % tuple(ms)))
    files = sorted(lib(r).files(r).runs(HOUSE + "-many"), key=lambda p: p.stat().st_size)
    print("the run's file, KB:", round(files[-1].stat().st_size / 1024) if files else "none")
    g.run(s.SPIKES)
    lib(r).watch(r, HOUSE + "-many")
    g.run("wait 1.5")
    r.read("WATCH beside them: its longest frame, ms", "under 300 (round 32)", s.longest(r), lambda v: v < 300)
    lib(r).leave(r)
    print("longest frames:", got)


STEPS = [
    ("1", "five kinds built in a run", ["T-0972", "T-0980", "T-1581"], in_run, False),
    ("1s", "the same while they still stand", ["T-1581", "T-1582"], standing, False),
    ("2", "gates and a door, turned", ["T-1580", "T-1582", "T-1585"], gates, False),
    ("3", "racks, a mannequin, a holder, a garden", ["T-1552", "T-1584", "T-1587"], racks, False),
    ("4", "counts and keys at two blueprints", ["T-1520"], counts, False),
    ("5", "the house over a hut, near and far", ["T-1551"], house, False),
    ("5m", "frames beside 20 buildings", ["T-1551"], many, True),
]
LEFT = {"T-1580": "a gate with two leaves, a real victim: by hand", "T-1585": "a gate with two leaves: by hand", "T-1552": "a stew with two things in its pot, in a run and its replay: by hand", "T-1551": "an older run: by hand; step 10's comparison with v0.24.499: not done, round 37 step 3 measures the building recorder on against off, the house icons' own cost is measured nowhere"}
