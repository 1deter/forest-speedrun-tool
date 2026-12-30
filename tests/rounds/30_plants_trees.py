"""Round 30 of the test plan (final-test-plan.md): plants, trees and pickups in a replay. Played by scripts/play-round.py.
Filmed at set moments, the replay stood at the same ones (side_by_side.py). What testers have seen already (T-2153 whole,
T-2295, a pickup that starts a run) is played once more only where another step needs it."""
import re

import e2e

NAME = "plants, trees and pickups"
FILES = "both"

ME = "static:TheForest.Utils.LocalPlayer"
CUT, TAKE, BEND, OLD, CAVE = ("e2e-r30-" + n for n in ("cut", "take", "bend", "old", "cave"))
SAPLING = (448.7, 75.0, 109.6)         # tasks/notes/pc-2026-12-23-tester-1bp
MEADOW = (828.0, 98.0, -707.0)         # berries and mushrooms, 180 m from the spot (tasks/notes/pc-2026-12-22zr-tester2)
START = re.compile(r"Replay world: the run changed (\d+) pickup\(s\), (\d+) bush\(es\), (\d+) tree\(s\); (\d+) found here now \((\d+) pickup\(s\) by their scene object\), (\d+) trunk")


def lib(r):
    return r.shared("replays")


def side(r):
    return r.shared("side_by_side")


def begun(r, mark):
    """The replay's own count of what the run changed: pickups, bushes, trees, found, by scene object, trunks; None when not said."""
    m = START.findall(r.said(mark))
    if m:
        print("the replay's start line:", re.search(r"Replay world: the run changed[^\r\n]*", r.said(mark)).group(0))
    return [int(n) for n in m[-1]] if m else None


# --- step 1: cut and felled ------------------------------------------------------------------------------


def cut_one(name, kind, word, call, places=()):
    """The nearest plant of the kind cut by the game's own hit, a picture before, at the cut and a second later."""
    def act(r, out):
        s = side(r)
        found = s.nearest(r, kind, 40, word)
        for at in places:
            if found:
                break
            r.g.run("tp %.2f %.2f %.2f 270" % (at[0], at[1] + 1, at[2]), "wait 4")
            found = s.nearest(r, kind, 40, word)
        out.setdefault("cut", {})
        if not found:
            out["cut"][name] = None
            return
        at = found[0][1]
        r.g.run(*s.before_it(at), "wait 2")
        again = [f for f in s.nearest(r, kind, 12, word) if e2e.dist(f[1], at) < 0.5]   # up close it has its near view
        if not again:
            out["cut"][name] = None
            return
        s.moment(r, out, name + "-stands")
        r.g.run("call %s %s" % (again[0][0], call), "wait 0.2", errors_ok=True)
        s.moment(r, out, name + "-cut")
        r.g.run("wait 1.5")
        s.moment(r, out, name + "-later")
        out["cut"][name] = not [f for f in s.nearest(r, kind, 12, word) if e2e.dist(f[1], at) < 0.5]
    return act


def fell(r, out):
    """A tree hit once, then felled: the first hit brings the chopped model, four more fell it."""
    s, g = side(r), r.g
    out["tree"] = None
    whole = s.nearest(r, "TreeHealth", 90)
    if not whole:
        return
    at = whole[0][1]
    g.run(*s.before_it(at, 7, 0), "wait 3")
    whole = [t for t in s.nearest(r, "TreeHealth", 20, "High") if e2e.dist(t[1], at) < 1.5] or s.nearest(r, "TreeHealth", 20, "High")
    if not whole:
        return
    tree, at = whole[0]
    g.run(*s.before_it(at, 7, 0), "wait 1.5")
    s.moment(r, out, "tree-stands")
    g.run("call %s TreeHealth.Hit" % tree, "wait 0.6", errors_ok=True)
    left = [t for t in s.nearest(r, "TreeHealth", 16, "Cut") if e2e.dist(t[1], at) < 3]
    if not left:
        return
    s.moment(r, out, "tree-notched")
    g.run(*["call %s TreeHealth.Hit" % left[0][0]] * 4, errors_ok=True)
    g.run("wait 1")
    s.moment(r, out, "tree-falls")
    g.run("wait 5")
    s.moment(r, out, "tree-down")
    out["tree"] = True


def cut(r):
    s = side(r)
    out = s.film(r, CUT, [
        (1.5, cut_one("bush", "BushDamage", "", "BushDamage.Hit 5"), None),
        (0, fell, None),
        (0, cut_one("fern", "CutBush2", "fern", "CutBush2.Hit 8"), None),
        (0, cut_one("sapling", "CutBush2", "sapling", "CutBush2.Hit 8", places=(SAPLING,)), None),
        (0, ("wait 0.5",), "end"),
    ], state={"hands": True})
    done = dict(out.get("cut", {}), tree=out.get("tree"))
    print("cut in the run:", done)
    if not any(done.values()):
        return r.stop("nothing could be cut: no bush, fern, sapling or tree was found (draw distance on Ultra Low draws none: set it to Medium)")
    many = sum(1 for v in done.values() if v)
    s.holds(r, out, "world", "changes of the world (%s)" % ", ".join(n for n, v in done.items() if v), (many,))
    chopped_ones = lambda: len(s.nearest(r, "ExplodeTreeStump", 12)) if s.nearest(r, "TreeHealth", 90) else None
    was = None
    if done["tree"]:
        at = out["at"]["tree-stands"]["camera"]
        r.g.run("tp %.2f %.2f %.2f 270" % tuple(at), "wait 4")
        was = chopped_ones()
        r.shot("own-tree-before")
        lib(r).calm(r)
    mark = s.show(r, CUT)
    n = begun(r, mark)
    bushes = sum(1 for k in ("bush", "fern", "sapling") if done.get(k))
    trees = 1 if done["tree"] else 0
    r.read("the replay's start line: bushes and trees changed, the trunks that fall", "%d or more, %d" % (bushes + trees, trees), [n[1] + n[2], n[5]] if n else None,
           lambda v: v[0] >= bushes + trees and v[1] >= trees)
    r.read("of all it changed, how many were found here", "all", [n[3], sum(n[:3])] if n else None, lambda v: v[1] > 0 and v[0] >= v[1])
    r.read("the parts' line names no missing CutBush2 call", "none", len(re.findall(r"CutBush2\.\w+", "\n".join(l for l in r.said(0).splitlines() if "Replay parts: watching" in l)))
           if "Replay parts: watching" in r.said(0) else None, lambda v: v == 0)
    for name in ("bush", "fern", "sapling"):
        if done.get(name):
            s.beside(r, out, [name + t for t in ("-stands", "-cut", "-later")], "the %s stands, is cut at its moment, its pieces fly%s" % (name, ", its two sticks lie there" if name == "sapling" else ""))
        else:
            r.by_hand("no %s was found to cut (or it stood on): cut one in a run, WATCH: gone at its moment, its pieces fly" % name)
    if done["tree"]:
        names = ["tree-stands", "tree-notched", "tree-falls", "tree-down"]
        s.beside(r, out, names, "the tree whole, notched, falling the same way, its trunk and stump")
        s.view(r, "Free")
        shots = []
        for name in ("tree-falls", "tree-stands", "tree-down"):
            r.g.run(*s.stand(r, out["at"][name]["t"]))
            shots.append(r.shot("back-" + name))
        r.look("FREE CAM, the bar dragged about: the trunk hangs in its fall, the tree whole again, down again", *shots)
    s.over(r, mark)
    r.g.run("wait 1")
    if done["tree"]:
        at = out["at"]["tree-stands"]["camera"]
        r.g.run("tp %.2f %.2f %.2f 270" % (at[0], at[1], at[2]), "wait 4")
        now = chopped_ones()
        r.read("beside the tree the run felled in this same world: stumps within 12 m of him before WATCH, after it", "the same, 1 or more", [was, now] if was is not None and now is not None else None, lambda v: v[0] == v[1] and v[0] > 0)
        r.look("the same place before WATCH and after it: what the run left of the tree", "own-tree-before", r.shot("own-tree"))
    r.by_hand("in one run: a trip wire set off, water drunk from a collector, sap taken, a crane, a zipline and a rock thrower used, the lab's card reader and button door, past a slide show: each in the replay as in the run")


# --- step 2: taken, seen from far off -----------------------------------------------------------------------


def take_all(r, out):
    """Up to four pickups of the meadow taken as a runner does, mushrooms and berries first: he looks at one until the game's own
    prompt is up, then holds Take. No GrabEnter is called: that brought up a second prompt, beside the one the hold went to."""
    s, g = side(r), r.g
    g.run("tp %.2f %.2f %.2f 270" % (MEADOW[0], MEADOW[1] + 1, MEADOW[2]), "wait 5")
    sprouts = [h for h, _ in s.nearest(r, "PickUp", 60, "ushroom")]
    all_of_them = s.nearest(r, "PickUp", 60, "ushroom")[:2] + s.nearest(r, "PickUp", 60, "erries")[:1] + s.nearest(r, "PickUp", 60, "Stick")[:1] + s.nearest(r, "PickUp", 60, "marigold")[:1]
    out["taken"], out["mushroom"] = [], False

    def prompted():
        """The pickup whose key the game shows now, None without one."""
        here = [h for h, _ in s.nearest(r, "PickUp", 6)]
        up = g.run(*["get %s PickUp._myPickUp.activeInHierarchy" % h for h in here], errors_ok=True) if here else []
        return next((h for h, b in zip(here, up) if not b.error and s.value(b) == "True"), None)
    for i, (handle, at) in enumerate(all_of_them[:4]):
        for back, pitch in ((1, 60), (1.6, 45), (0.6, 75)):
            g.run(*s.before_it(at, back, pitch), "wait 1.5")
            handle = prompted()
            if handle:
                break
        else:
            print("no prompt of the game's own at pickup %d" % i)
            continue
        s.moment(r, out, "take-%d-stands" % i)
        g.run("hold Take 1.2", "wait 1.6", errors_ok=True)
        if handle in [h for h, _ in s.nearest(r, "PickUp", 6)]:
            print("pickup %d was not taken" % i)
            continue
        s.moment(r, out, "take-%d-gone" % i)
        out["taken"].append(i)
        out["mushroom"] = out["mushroom"] or handle in sprouts


def far_off(r):
    s = side(r)
    out = s.film(r, TAKE, [(1.5, take_all, None), (0, ("wait 0.5",), "end")], state={"hands": True})
    if not out.get("taken"):
        return r.stop("no mushroom, berry or stick was found and taken at the meadow (%.0f, %.0f)" % (MEADOW[0], MEADOW[2]))
    many = len(out["taken"])
    mark = s.show(r, TAKE)
    where = lib(r).here(r)
    r.read("the watcher stands this far from the taken things, metres", "over 100", round(lib(r).flat(where, MEADOW)), lambda v: v > 100)
    n = begun(r, mark)
    # Of the kinds taken here only a mushroom has a scene object of its own to be known by from afar (T-1210); the twinberry's and the marigold's told nothing (30 December).
    least = 1 if out.get("mushroom") else 0
    r.read("the replay's start line: pickups changed, found here at once (the rest as the meadow comes in: the pictures), by their scene object (a mushroom's only)", "%d, %d or more, %d or more" % (many, least, least),
           [n[0], n[3], n[4]] if n else None, lambda v: v[0] >= many and v[1] >= least and v[2] >= least)
    if not out.get("mushroom"):
        r.by_hand("no mushroom was taken here: two mushrooms taken in a run, WATCH from 60 m or more: each stands until its take and is gone after (T-1210.md, T-1223)")
    names = [k for i in out["taken"] for k in ("take-%d-stands" % i, "take-%d-gone" % i)]
    s.beside(r, out, names, "each thing stands until it is taken and is gone after, seen from a watcher 180 m off")
    r.g.run(*s.stand(r, out["at"][names[0]]["t"]))
    r.look("back on the bar: the first one stands again", r.shot("take-back"))
    s.over(r, mark)
    r.g.run("tp %.2f %.2f %.2f 270" % (MEADOW[0], MEADOW[1] + 1, MEADOW[2]), "wait 5")
    r.look("after it, at the meadow: his own things stand", r.shot("own-meadow"))


# --- step 3: a bush he stands in ----------------------------------------------------------------------------


def into(name, kind, word):
    """Walks from 8 m off into the nearest plant of the kind and stands in it for four seconds. Not put beside it: a bush reaches over 4 m, and
    one a `tp` ends in is hit at the leap's speed, as by no player (tasks/notes/pc-2026-12-26-tester-1-run520b/run.md)."""
    def act(r, out):
        s, x, g = side(r), lib(r), r.g
        found = s.nearest(r, kind, 60, word)
        out.setdefault("in", {})[name] = bool(found)
        if not found:
            return
        at = found[0][1]
        try:
            y = x.first(r).ground(g, at[0] + 8, at[2], at[1] + 2.4)
        except e2e.Fail as e:
            print(e)
            y = at[1] + 0.8
        # The leap stays in the runner's speed, as the bushes feel it, for some seconds.
        g.run("tp %.2f %.2f %.2f 270" % (at[0] + 8, y + 0.2, at[2]), *s.tilt(10), "wait 5")
        a = x.here(r)
        g.run("axis Vertical 1 0.5", "wait 0.8")
        b = x.here(r)
        pace = x.flat(a, b) / 0.5 if a and b else 0
        if pace > 0.5:
            g.run("axis Vertical 1 %.2f" % min(6.0, max(0.1, (x.flat(b, at) - 1.3) / pace)), "wait 3")
        here = x.here(r)
        out.setdefault("off", {})[name] = x.flat(here, at) if here else None
        s.moment(r, out, name + "-in")
        g.run("wait 1")
    return act


def bend(r):
    s = side(r)
    out = s.film(r, BEND, [(1.5, into("bush", "BushDamage", ""), None), (0, into("fern", "CutBush2", "fern"), None), (0, ("wait 0.5",), "end")], state={"hands": True})
    names = [n + "-in" for n in ("bush", "fern") if out.get("in", {}).get(n)]
    if not names:
        return r.stop("no bush and no fern near the rounds' place")
    off = out.get("off", {})
    r.read("how far from the plant's middle he came to stand, walking: %s" % off, "under 2.5 m each", list(off.values()) if off and None not in off.values() else None, lambda v: max(v) < 2.5)
    mark = s.show(r, BEND)
    s.view(r, "FirstPerson")
    shots = []
    for name in names:
        s.played(r, out["at"][name]["t"])
        shots += ["run-" + name, r.shot("bend-" + name)]
    r.look("the plant the runner stands in lies as in the run (each pair: the run, then the replay)", *shots)
    r.read("the overlay's visitor that bends them", "1 object(s)", (re.findall(r"(\d+) object", "\n".join(r.g.run("find ForestOverlay.BushVisitor")[0].lines)) or [None])[-1], lambda v: v == "1")
    # out of it and back within 5 s: down again within half a second
    t = out["at"][names[0]]["t"]
    r.g.run(*s.stand(r, 0.5))
    s.played(r, t, 0.8)
    r.look("jumped back into the first one and played for 0.8 s: it lies again", "run-" + names[0], r.shot("bend-again"))
    r.read("bush scripts the log calls not as expected", "0", len(re.findall(r"Replay world: (?:bushes stay upright|a bush jumped back)", r.said(mark))) if "Replay camera: on" in r.said(mark) else None, lambda v: v == 0)
    s.over(r, mark)
    if "fern" not in out.get("in", {}) or not out["in"]["fern"]:
        r.by_hand("no fern was near: walk through one in a run, WATCH: it bends as in the run")
    r.by_hand("a rabbit trap set by hand beside the way of a run, then WATCH that run: the trap does not fire")


# --- step 4: a tree that was chopped before the run, a cave -------------------------------------------------


def chopped(r):
    """The nearest near-view tree hit once and twice more; where he then stands is where the start state is taken."""
    s, g = side(r), r.g
    whole = s.nearest(r, "TreeHealth", 90)
    if not whole:
        return r.stop("no tree within 90 m of the rounds' place") or []
    g.run(*s.before_it(whole[0][1], 7, 0), "wait 3")
    whole = s.nearest(r, "TreeHealth", 20, "High")
    if not whole:
        return r.stop("the tree has no near view") or []
    tree, at = whole[0]
    g.run("call %s TreeHealth.Hit" % tree, "wait 0.6", errors_ok=True)
    left = [t for t in s.nearest(r, "TreeHealth", 16, "Cut") if e2e.dist(t[1], at) < 3]
    if not left:
        return r.stop("the tree has no chopped model") or []
    g.run("call %s TreeHealth.Hit" % left[0][0], "wait 0.6", errors_ok=True)
    r.shot("tree-at-capture")
    return [*s.before_it(at, 7, 0), "wait 1"]


def old_tree(r):
    s, f = side(r), lib(r).first(r)
    y = lib(r).calm(r)
    out = s.film(r, OLD, [(1.5, None, "start"), (4, ("wait 0.5",), "end")], state={"hands": True, "prepare": chopped}, at=(f.X, y, f.Z))
    changes = s.recorded(out, "world")
    print("the run's own lines:", out["said"])
    r.read("changes of the world in a run that changed none, its start state holding a chopped tree", "none", changes[:1] or [0] if out["said"] else None, lambda v: v == [0])
    mark = s.show(r, OLD)
    s.beside(r, out, ("start", "end"), "the tree stands notched from the first moment, as the run found it")
    s.over(r, mark)


def cave(r):
    d, s, g = r.shared("14_cave_doors"), side(r), r.g

    def go_in(r, out):
        d.walk_in(r)
        d.through(r)

    def go_out(r, out):
        g.run("axis Vertical -1 1", "wait 1.2", "press Take", "wait 0.6")
        d.through(r, inside=False)
        g.run("wait 1")
    out = s.film(r, CAVE, [(1.5, None, "outside"), (3, go_in, None), (0, ("wait 2",), "in-the-cave"), (0, go_out, None), (0, ("wait 1",), "outside-again")], state={"hands": True}, day=30)
    mark = s.show(r, CAVE)
    s.view(r, "FirstPerson")
    got = []
    for name in ("outside", "in-the-cave", "outside-again", "in-the-cave", "outside"):
        g.run(*s.stand(r, out["at"][name]["t"]))
        g.run("wait 1.5")
        got.append(d.in_cave(r))
    r.read("stood outside, in the cave, outside again, back in the cave, at the start: is the world the cave's", "False, True, False, True, False", got, lambda v: v == [False, True, False, True, False])
    s.beside(r, out, ("outside", "in-the-cave", "outside-again"), "daylight, the cave's dark and walls, daylight; no hole, no floating rock")
    s.over(r, mark)
    r.read("after it: is he in a cave", "False", d.in_cave(r), lambda v: v is False)


STEPS = [
    ("1", "a bush, a tree, a fern and a sapling cut in a run, its replay beside it", ["T-1210", "T-1220", "T-1228"], cut, False),
    ("2", "mushrooms, berries and a stick taken 180 m from the watcher", ["T-1223"], far_off, False),
    ("3", "a bush and a fern the runner stands in", ["T-2153", "T-2295"], bend, False),
    ("4", "a tree chopped before the run", ["T-1369"], old_tree, False),
    ("5", "through a cave door and back: the world is the run's", ["T-0975"], cave, False),
]
LEFT = {
    "T-1220": "trip wire, water, sap, crane, zipline, rock thrower, lab lamps and slide show: by hand",
    "T-2153": "the rabbit trap beside the way: by hand (a tester's own read passed for the other traps)",
}
