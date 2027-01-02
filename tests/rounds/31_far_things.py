"""Round 31 of the test plan (final-test-plan.md): what a replay shows far from the watcher, and that nothing near them is
lost by it. Played by scripts/play-round.py. T-1226.md 2, 4, 5 and T-2291.md 2 to 4, 6 have passed; here is the rest."""
import re

import e2e

NAME = "far from the watcher: what is there"
FILES = "both"

ME = "static:TheForest.Utils.LocalPlayer"
FAR, BARE, NEAR = "e2e-r31-far", "e2e-r31-bare", "e2e-r31-near"
MEADOW, PLAIN = (828.0, 98.0, -707.0), (448.7, 75.0, 109.6)   # 180 m and 830 m from the spot, both known ground
POND = (722.8, 57.9, 401.9)


def lib(r):
    return r.shared("replays")


def side(r):
    return r.shared("side_by_side")


def at(place, yaw=270):
    return "tp %.2f %.2f %.2f %d" % (place[0], place[1] + 1, place[2], yaw)


STOPS = [(1.5, None, "start"), (3, (at(MEADOW), "wait 5"), "180-m"), (0, (at(PLAIN), "wait 5"), "830-m"), (0, (at(PLAIN, 90), "wait 1"), "830-m-east"), (0, ("wait 0.5",), "end")]


def longest(r):
    return side(r).longest(r)


def far(r):
    s, g = side(r), r.g
    out = s.film(r, FAR, STOPS, state={"hands": True})
    mark = s.show(r, FAR)
    toggle = "call %s._clock.TogglePause" % s.runner(r)
    names = ("180-m", "830-m", "830-m-east")
    for sight in ("FirstPerson", "Free"):
        s.view(r, sight)
        shots = []
        for name in names:
            g.run(*s.stand(r, 0.5))   # from the start each time: a jump over the whole way, the replay paused
            g.run("wait 1", s.SPIKES, *s.stand(r, out["at"][name]["t"]))
            g.run("wait 2")
            if sight == "Free":     # the free camera stays where it was: let go again beside the runner
                s.view(r, "FirstPerson")
                g.run("wait 0.5")
                s.view(r, "Free")
                g.run("wait 1")
            shots += ["run-" + name, r.shot("%s-%s" % (sight.lower(), name))]
            # after the picture: a long list is read from the log, which takes seconds
            print("%s, a paused jump to %s: the longest frame %s ms, the picture's own among them" % (sight, name, longest(r)))
        r.look("%s, 2 s after a paused jump there: trees, bushes, the berry bush, rocks and small plants as in the run (each pair: the run, then the replay)" % sight, *shots)
    r.read("paused through all of it: is the replay still paused", "True", lib(r).get(r, "_clock.Paused"), lambda v: v == "True")
    s.view(r, "FirstPerson")
    g.run(*s.stand(r, max(0.5, out["at"]["180-m"]["t"] - 1)))
    g.run(toggle, "wait 2.5", toggle, "wait 0.3")
    r.look("played over the jump to the meadow: near things are in", "run-180-m", r.shot("played-180-m"))
    s.over(r, mark)
    said = r.said(mark)
    line = [l.split("Replay far views:", 1)[1].strip() for l in said.splitlines() if "Replay far views:" in l]
    print("far views in the log:", line)
    r.read("the log's `Replay far views` lines: plant zones put back, a `not all kept`", "put back, none", [any("put back" in l for l in line), any("not all kept" in l for l in line)] if line else None,
           lambda v: v == [True, False])
    r.by_hand("T-1226.md 1, paused: pause pressed at once after a jump of 500 m, the same at x0.1, a dragged playhead let go, the replay at its end, FREE CAM flown 100 m: near things are in within 2 s; the longest frames beside the same with ReplayFarViews off")
    r.by_hand("a tree felled and a bush cut in a run 300 m away, WATCH: gone up close; and during such a replay nothing is heard or walks there that was not in the run")


# --- what the watcher took stays taken ----------------------------------------------------------------------


# One bird in ten lets a feather go as it flies off: a pickup that drifts tens of metres through the air. By its place it
# counts as missing after any wait (most likely the 3 and 4 missing of T-1226, sitting 20).
DRIFTS = re.compile(r"\bFeather_")
# The stones and sticks the game strews round the player land somewhere else each time (docs/game-notes.md, random per spawn).
# A tree's own sticks have the same name and pool: one of these gone is told apart by hand, never a FAIL.
STREWN = re.compile(r"Pool_PickUps/(Small)?Rock_|Pool_Greebles/Stick_")


def named(r, lines):
    """[(name, place)] of a `type` answer. The name without its copy's number: the pool puts another copy up at the same place."""
    found = []
    for l in lines:
        h, at = re.match(r"\s*#-?\d+\s+(.*)", l), side(r).PLACE.search(l)
        if h and at:
            found.append((re.sub(r"\(Clone\)\d*", "", h.group(1).split("  ")[0]).strip(), tuple(float(v) for v in at.groups())))
    return sorted(found)


def gone(before, after):
    """What of `before` has nothing of its name within 0.3 m of its place in `after`, each thing there counted once."""
    left, missing = list(after), []
    for name, at in before:
        there = [t for t in left if t[0] == name and e2e.dist(at, t[1]) <= 0.3]
        if there:
            left.remove(min(there, key=lambda t: e2e.dist(at, t[1])))
        else:
            missing.append((name, at))
    return missing


def lying(r, metres, kind="PickUp"):
    return [t for t in named(r, r.g.run("type %s %g max=200" % (kind, metres), errors_ok=True)[0].lines) if not DRIFTS.search(t[0])]


def settled(r, metres, look=lying):
    """What lies near once two readings 3 s apart are the same: after a walk the game puts plants up one a frame."""
    was = look(r, metres)
    for _ in range(7):
        r.g.run("wait 3")
        now = look(r, metres)
        if not gone(was, now) and not gone(now, was):
            return now
        was = now
    r.stop("what lies within %g m still changed after 21 s: no list to compare" % metres)


def lost(r, when, before, after):
    """What is gone but for strewn stones and sticks; those are named and left to a look."""
    missing = gone(before, after)
    firm, strewn = [t for t in missing if not STREWN.search(t[0])], [t for t in missing if STREWN.search(t[0])]
    if missing:
        print("%s, gone: %s; new: %s" % (when, firm, gone(after, before)))
    if strewn:
        r.by_hand("%s: stones or sticks gone: %s. Strewn round the player they land anew, a tree's own stick must stand" % (when, strewn))
    return firm


def back(place, things):
    """Does something lie where the taken thing was."""
    return any(e2e.dist(place, at) <= 0.3 for _, at in things)


def taken(r):
    """T-1226.md 3: a pickup taken just before WATCH is still gone after, all the others stand. Near the rounds' place, or at
    the meadow where nothing lies there."""
    s, x, g = side(r), lib(r), r.g
    f = x.first(r)
    y = x.calm(r)
    s.film(r, BARE, STOPS)
    r.by_hand("T-1226.md 3's rest: a zone's plant taken before WATCH, one taken right after ESC, the sticks around trees: the taken ones stay gone, the others stand; T-1226.md 6: on a rock WATCH run A, pick run B while A's runner is 300 m off, ESC: still on it")
    key, home, before = None, None, []
    for home in ((f.X, y, f.Z), MEADOW):
        g.run(at(home), "wait 6")
        for handle, place in [p for word in ("Stick", "arigold", "ushroom") for p in s.nearest(r, "PickUp", 40, word)[:2]]:
            g.run(*s.before_it(place, 1, 60), "wait 1.5", "call %s PickUp.GrabEnter" % handle, "wait 0.3", "hold Take 1.2", "wait 1.6", errors_ok=True)
            g.run(at(home), "wait 4")
            before, key = settled(r, 40), place
            if before and not back(key, before):
                break
            key = None
        if key:
            break
    if not key:
        return r.stop("no stick, marigold or mushroom could be taken within 40 m of the rounds' place or at the meadow")
    print("taken at", home, key)
    if all(STREWN.search(name) for name, _ in before):
        return r.stop("nothing but strewn stones and sticks lies within 40 m, so nothing says what a replay lost")
    print("pickups within 40 m before WATCH:", before)
    for way, seconds in (("ESC after 5 s", 5), ("WATCH again at once, ESC at the far end", None)):
        mark = s.show(r, BARE)
        if seconds:
            g.run("call %s._clock.TogglePause" % s.runner(r), "wait %d" % seconds)
        else:
            s.view(r, "FirstPerson")
            g.run(*s.stand(r, s.known(r, BARE)["at"]["830-m"]["t"]))
            g.run("wait 2")
        s.over(r, mark)
        g.run("wait 15")
        after = settled(r, 45)   # a little further: what was at the edge is still looked for
        missing = lost(r, way, before, after)
        r.read("%s, 15 s later: is the taken thing back; pickups of before that are missing (feathers, strewn stones and sticks left out)" % way, "False, 0", [back(key, after), len(missing)] if after else None, lambda v: v == [False, 0])
    g.run(at((home[0] - 110, home[1], home[2])), "wait 5", at(home), "wait 6")
    after = settled(r, 45)
    r.read("walked 110 m off and back: is the taken thing back", "False", back(key, after) if after else None, lambda v: v is False)


# --- what he stands on -------------------------------------------------------------------------------------


def stays(r, where, prepare):
    """WATCH of the far run from `where`, stood at its far end, ESC: he is where he was, unhurt, and can walk."""
    s, x, g = side(r), lib(r), r.g
    prepare()
    r.cheats(GodMode=False, NoEnemies=True)
    here = x.here(r)
    was = float(g.get(ME, "Stats.Health") or "nan")
    out = s.known(r, BARE)
    mark = s.show(r, BARE)
    g.run(*s.stand(r, out["at"]["830-m"]["t"]))
    g.run("call %s._clock.TogglePause" % s.runner(r), "wait 1.5")
    s.over(r, mark)
    now = x.here(r)
    r.read("%s: metres from where he was as the replay ended, health lost" % where, "under 0.5, 0", [round(e2e.dist(here, now), 2), round(was - float(g.get(ME, "Stats.Health") or "nan"), 1)],
           lambda v: v[0] < 0.5 and v[1] <= 0.5)
    r.cheats(GodMode=True, NoEnemies=True)
    r.look("%s: he stands there again, the world round him whole" % where, r.shot("stands-" + where.split()[-1]))
    g.run("wait 1")
    return x.free(r)


def on_roof(r):
    x, g, s = lib(r), r.g, side(r)
    f = x.first(r)
    y = x.calm(r)
    s.film(r, BARE, STOPS)

    def roof():
        top = s.raised(r, "LeafShelter", (f.X - 6, y, f.Z))
        g.run("tp %.2f %.2f %.2f 270" % (f.X - 6, y + 6, f.Z), "wait 3")
        if x.here(r)[1] < y + 1:
            r.stop("he does not stand on the shelter %s" % top)
    r.read("on a shelter's roof, after ESC: metres he walks in half a second", "above 0.3", stays(r, "on a built roof", roof), lambda v: v > 0.3)
    r.by_hand("WATCH from the top of a large rock or a cliff, ESC at the run's far end: no fall, no hurt, he walks at once; the same on a rock in the wait for the first move, a key pressed at once starts the clock")


def stands(r):
    x, g, s = lib(r), r.g, side(r)
    x.calm(r)
    s.film(r, BARE, STOPS)

    def cave():
        d = r.shared("14_cave_doors")
        d.walk_in(r)
        d.through(r)
    stays(r, "in the water", lambda: g.run("tp %.2f %.2f %.2f 0" % POND, "wait 5"))
    r.read("in a cave, after ESC: metres he walks in half a second", "above 0.3", stays(r, "in a cave", cave), lambda v: v > 0.3)
    r.read("in a cave, after ESC: is he in the cave still", "True", r.shared("14_cave_doors").in_cave(r), lambda v: v is True)


# --- a save after it -------------------------------------------------------------------------------------------


def into_cave(r):
    """T-2291.md 5: ESC and through a cave's door within 5 s, out again."""
    d, s, g = r.shared("14_cave_doors"), side(r), r.g
    lib(r).calm(r)
    s.film(r, BARE, STOPS)
    outside = (d.DOOR[0], d.DOOR[1], d.DOOR[2] - 6)
    kinds = ("PickUp", "LOD_Bush", "CutBush2")
    look = lambda r, metres: [(k + " " + name, place) for k in kinds for name, place in lying(r, metres, k)]
    g.run(*d.AT_DOOR, "wait 6")
    before = settled(r, 35, look)
    if all(STREWN.search(name) for name, _ in before):
        return r.stop("no plant and no pickup but strewn stones and sticks was found round the cave's door")
    print("round the door before WATCH:", {k: sum(1 for p in before if p[0].startswith(k + " ")) for k in kinds}, outside)
    mark = s.show(r, BARE)
    g.run(*s.stand(r, s.known(r, BARE)["at"]["830-m"]["t"]))
    g.run("wait 2")
    lib(r).leave(r)
    g.run("press Take", "wait 0.6")
    if not d.walking(r):
        return r.stop("no walk through the door began right after ESC")
    d.through(r)
    g.run("wait 3", "axis Vertical -1 1", "wait 1.2", "press Take", "wait 0.6")
    d.through(r, inside=False)
    g.run("wait 10")
    after = settled(r, 50, look)   # he stands some metres off now: what was at the edge is still looked for
    missing = lost(r, "through the cave's door and back", before, after)
    r.read("plants and pickups round the door that are gone after it (strewn stones and sticks left out)", "0 of %d" % sum(1 for t in before if not STREWN.search(t[0])), len(missing), lambda v: v == 0)
    s.warned(r, mark)
    r.look("the entrance after it: its plants stand", r.shot("door-after"))


STEPS = [
    ("1", "a run of 180 m and 830 m beside its replay", ["T-1226"], far, False),
    ("1t", "a pickup taken before WATCH stays taken", ["T-1226"], taken, False),
    ("1r", "WATCH from a roof", ["T-1226"], on_roof, False),
    ("1s", "WATCH in water and in a cave", ["T-1226"], stands, False),
    ("2", "ESC, then into a cave at once", ["T-2291"], into_cave, False),
]
LEFT = {"T-1226": "by hand: what is heard, a rock or cliff under him (run A, then run B there too), a tree felled far off; of step 1 pause pressed at once after a jump, a jump at x0.1, a dragged playhead, the replay at its end, FREE CAM flown 100 m, the longest frames against ReplayFarViews off; of step 3 a zone's plant, the sticks around trees, one taken right after ESC"}
