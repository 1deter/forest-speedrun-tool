"""Buildings for the replay rounds 33 to 38 (r.shared("buildings")): put down and finished by the Dev build's BuildProbe, and
what is drawn round a place listed in the run and in its replay, as scripts/all-blueprints.py does for every kind."""
import collections
import importlib.util
import re
from pathlib import Path

import e2e

ME = "static:TheForest.Utils.LocalPlayer"
_spec = importlib.util.spec_from_file_location("all_blueprints", str(Path(__file__).resolve().parents[2] / "scripts" / "all-blueprints.py"))
ALL = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(ALL)
probe, said = ALL.probe, ALL.said
CLEAN = "e2e-clean"
COMPARED = "ForestOverlay_ReplayBuildings"    # in the live world the compared run's buildings, as blueprints: no part of the run that is recorded (round 37 played twice, 2026-12-27)
LIVES = re.compile(r"mutant|animal|deer|rabbit|lizard|raccoon|boar|squirrel|turtle|tortoise|goose|bird|seagull|fish|butterfly|leaf|leaves|Go\(Clone\)|^lb_|^Feather|^Pooling$", re.I)
MADE = re.compile(r"[Bb]uilt|^Ghost_|Trap_|HouseBoat|EffigyHead|ForestOverlay")     # LeafHutBuilt, Ghost_RabbitTrap: a building for all its name
WRONG = ("missing", "too much", "moved", "turned", "size")


def side(r):
    return r.shared("side_by_side")


# --- put up, used, broken -------------------------------------------------------------------------------


def clean(r):
    """The world without what earlier steps of this play put up: a start state taken before the first of them, put back."""
    x = r.shared("replays")
    if not getattr(r, "clean_state", False):
        y, f = x.calm(r), x.first(r)
        x.clock(r).make_state(r, CLEAN, (f.X, y, f.Z), hands=True, start="manual")
        r.clean_state = True
        return
    r.cheats(GodMode=True, NoEnemies=True)
    r.g.run("restart " + CLEAN, "wait 3", timeout=300)
    x.calm(r)     # after the way back: a building of an earlier step may cover the ground it looks at


def put(r, kind, x, z, back=6, finish=True, reach=6):
    """A building of the kind at (x, z), finished; he stands `back` metres south of it, looking at it. "" or what went wrong:
    what is drawn there before and after says whether one stands, the calls alone do not. `reach`: how far from (x, z) its
    blueprint is looked for to finish it, more than half the width of a large one."""
    empty = listed(r, "plot-before", x, z, reach + 2)
    if empty is None:
        return "what is drawn at the plot is not told"
    b = r.g.run(probe("Stand", x, z - 4, 0), "wait 0.5", probe("Make", kind), "wait 0.5", probe("Aim", x, z, 2), "wait 0.2", errors_ok=True, timeout=120)
    if "nothing to aim" in said(b[-2]):
        brought(r, x, z)
    placed = r.g.run(probe("Place"), probe("Stand", x, z - back, 0), "wait 1.1", *([probe("Build", x, z, reach), "wait 1.5"] if finish else []), errors_ok=True, timeout=120)
    b += placed
    bad = [a.error or said(a) for a in b if a.cmd.startswith("call ") and (a.error or said(a).startswith("FAIL"))]
    if bad:
        r.g.run(probe("Away"), errors_ok=True)
    elif not came(empty, listed(r, "plot-after", x, z, reach + 2), ghost=not finish):
        bad = ["nothing of it stands there (%s)" % "; ".join(said(a) for a in placed if re.search(r" (Place|Build)( |$)", a.cmd))]
    return "; ".join(bad)


def brought(r, x, z, near=3):
    """A blueprint that hangs before him and lies elsewhere than (x, z), a cabin's 14 m off: he moves by what it is off."""
    s, me, last = side(r), [x, z - 4], None
    for _ in range(4):
        m = s.PLACE.search("\n".join(r.g.run("get %s Create._currentGhost.transform.position" % ME, errors_ok=True)[0].lines))
        if not m:
            return
        off = (x - float(m.group(1)), z - float(m.group(3)))
        far = (off[0] ** 2 + off[1] ** 2) ** 0.5
        print("the blueprint hangs %.1f m from (%g, %g)" % (far, x, z))
        if far <= near:
            return
        if last is not None and far >= last:    # it does not come with him
            r.g.run(probe("Stand", x, z - 4, 0), "wait 0.5")
            return
        me, last = [me[0] + off[0], me[1] + off[1]], far
        r.g.run(probe("Stand", me[0], me[1], 0), "wait 0.7")


def came(before, now, ghost=False):
    """More of a building is drawn there than before, a blueprint's own look counted only with `ghost`; False when a list is missing."""
    if before is None or now is None:
        return False
    had = collections.Counter(t.root for t in before)
    return any(n > had[root] for root, n in collections.Counter(t.root for t in now).items() if MADE.search(root) and (ghost or "Ghost" not in root))


def must(r, kind, x, z, **how):
    wrong = put(r, kind, x, z, **how)
    if wrong:
        r.stop("the %s was not built: %s" % (kind, wrong))


def look_at(x, z, back=6):
    return (probe("Stand", x, z - back, 0), "wait 1.2")


def of(r, kind, x, z, within=5):
    """[(handle, place)] of the components of the kind round (x, z), the nearest first."""
    flat = lambda p: e2e.dist((p[0], 0, p[2]), (x, 0, z))
    return sorted([f for f in side(r).nearest(r, kind, 60) if flat(f[1]) <= within], key=lambda f: flat(f[1]))


def call(r, kind, x, z, method, *args, within=5):
    """The method called on the nearest component of the kind there; False when there is none, or when the call failed."""
    found = of(r, kind, x, z, within)
    if not found:
        return False
    return not r.g.run("call %s %s.%s%s" % (found[0][0], kind, method, "".join(" " + a for a in args)), errors_ok=True)[0].error


def light(r, x, z, within=5):
    """A fire or an effigy there lit by the game's own calls."""
    return call(r, "Fire2", x, z, "Burn", within=within) or call(r, "enableEffigy", x, z, "receiveLightFire", within=within)


def smash(r, x, z, kind="BuildingHealth", within=5):
    """Broken down, as the last hit does it; of a BuildingHealthChunk, that part alone."""
    found = of(r, kind, x, z, within)
    if not found:
        return False
    return not r.g.run("call %s %s.Collapse %.2f,%.2f,%.2f" % ((found[0][0], kind) + found[0][1]), errors_ok=True)[0].error


def lit(r, x, z):
    """Does the fire there burn; None when none stands."""
    found = of(r, "Fire2", x, z)
    return r.g.get(found[0][0], "Fire2._lit") if found else None


# --- the game's cards at a building (docs/game-notes.md, What the HUD shows at a building) -----------------


COUNT, LOGS = "BuildingIngredientsFollow", ["HolderWidgets[%d]" % i for i in range(8)]


def shows(r, card):
    """Is the game's own card on: the count over a blueprint, a holder's (one of the list). None when it is not told."""
    b = r.g.run(*["get static:TheForest.Utils.Scene HudGui.%s.gameObject.activeInHierarchy" % c for c in ([card] if isinstance(card, str) else card)], errors_ok=True)
    on = [e2e.parse_value(a.lines[0]) == "True" for a in b if a.lines and not a.error]
    return any(on) if on else None


def up_to(at, card, name, backs=(3, 2.5, 2, 1.6, 1.2)):
    """An act: nearer and nearer to the building until its card is on, then the picture. Whether it was: out["cards"];
    a card that is on from 12 m off already says nothing."""
    def act(r, out):
        s = side(r)
        r.g.run(probe("Stand", at[0], at[1] - 12, 0), "wait 1.5")
        off = shows(r, card) is False
        for back in backs:
            r.g.run(probe("Stand", at[0], at[1] - back, 0), *s.tilt(15), "wait 1.5")
            if shows(r, card):
                break
        s.moment(r, out, name)
        out.setdefault("cards", {})[name] = off and shows(r, card) is True
        print("the card at %s: off from 12 m %s, shown %s, %g m off" % (name, off, out["cards"][name], back))
    return act


def told(r, out, names, what):
    """The run's own cards were on in those pictures; if not, the pairs say nothing and the task stays open."""
    on = [out.get("cards", {}).get(n) for n in names]
    r.read("in the run %s: on at %s" % (what, ", ".join(names)), "True each", on if all(on) else None, lambda v: set(v) == {True})
    return all(on)


# --- what is drawn ---------------------------------------------------------------------------------------


def still(t):
    """No creature, no leaf in the wind and no glint of a pickup (it comes and goes; a building's icon stays); a fire of the game's pool is one of the things to see."""
    if "FlareGunSheen" in t.mats or "Sheen" in t.mats and not MADE.search(t.root):
        return False
    return bool(MADE.search(t.root)) or not LIVES.search(t.root) or t.root == "Pooling" and bool(re.search("fire|flame|smoke", t.mesh, re.I))


def listed(r, name, x, z, radius):
    """What is drawn round (x, z), in <name>.txt of the round's folder; None when nothing was written, [] for bare ground."""
    to = r.folder / (name + ".txt")
    e2e.remove([to])
    r.g.run(probe("Drawn", x, z, radius, to))
    if not to.exists():
        return None
    return [t for t in ALL.things(to.read_text(encoding="utf-8")) if still(t) and not (t.root == COMPARED and name.startswith(("run-", "plot-")))]


def drawn(r, name, x, z, radius):
    """The same, None for bare ground too: two empty lists say nothing about a replay."""
    return listed(r, name, x, z, radius) or None


def seen(name, x, z, radius=7, picture=True):
    """An act of a film: the moment's picture, and the list of what is drawn round (x, z), with its own time."""
    def act(r, out):
        s = side(r)
        if picture:
            s.moment(r, out, name)
        drawn(r, "run-" + name, x, z, radius)
        out.setdefault("lists", {})[name] = {"t": s.number(r.g.run(s.elapsed(r))[0]), "at": (x, z, radius)}
    return act


def of_run(r, name):
    """The run's list of that moment; None when there is none."""
    file = r.folder / ("run-%s.txt" % name)
    return [t for t in ALL.things(file.read_text(encoding="utf-8")) if still(t) and t.root != COMPARED] or None if file.exists() else None


def changed(r, one, two):
    """How many of a building's things differ between two moments of the run; 0 too when a list is missing."""
    a, b = of_run(r, one), of_run(r, two)
    return len([d for d in ALL.differences(a, b) if d[0] in WRONG and MADE.search(d[1].root)]) if a and b else 0


def part(t):
    """A mesh of a building itself: the game's pictures at it (a key, the skull at a set trap) come and go with where he
    stands, and a replay draws them apart from the building (Game/SceneWatch `_board`)."""
    return t.sort == "mesh" and still(t) and bool(MADE.search(t.root)) and "BillBoard" not in t.mesh + t.mats


def parts(path):
    """How many of the buildings' meshes a list names; None when it was not written."""
    if not path.exists():
        return None
    return len([t for t in ALL.things(path.read_text(encoding="utf-8")) if part(t)])


def height(things):
    """How high the buildings' meshes of a list stand, on the mean; None without any."""
    ys = [t.p[1] for t in things or [] if part(t)]
    return sum(ys) / len(ys) if ys else None


def stands(things, up, down):
    """Whether a trap's list is nearer the one of it set than the one of it sprung; None when one is missing or both are as high."""
    now, high, low = height(things), height(up), height(down)
    return None if None in (now, high, low) or high - low < 0.3 else now > (high + low) / 2


def through(r, out, name, at, radius, lines, times, gap=0.03, then=None):
    """`lines` in the run, and how many meshes the buildings round `at` have, counted twice before them and `times` times
    after, each with the run's clock. Gives back the lines' own answers. `then`: asked after every second count, with what is
    drawn there now; the lines it gives back are run once, at that moment."""
    s = side(r)
    to = [r.folder / ("run-%s-%03d.txt" % (name, i)) for i in range(times + 2)]
    e2e.remove(to)
    one = lambda i: [s.elapsed(r), probe("Drawn", *at, radius, to[i]), "wait %.2f" % gap]
    first = [*one(0), *one(1), *lines]
    step = 2 if then else times
    b = []
    for i in range(2, times + 2, step):
        b += r.g.run(*first, *[c for n in range(i, min(i + step, times + 2)) for c in one(n)], errors_ok=True, timeout=180)
        first, last = [], to[min(i + step, times + 2) - 1]
        more = then([t for t in ALL.things(last.read_text(encoding="utf-8")) if t.root != COMPARED]) if then and last.exists() else None
        if more:
            r.g.run(*more, errors_ok=True)
            print("%s: %s after count %d" % (name, more[0], i + step - 3))
            then = None
    clock = [s.number(a) for a in b[:6:3] + b[6 + len(lines)::3]]
    out.setdefault("through", {})[name] = {"at": (*at, radius), "t": clock, "many": [parts(p) for p in to]}
    return b[6:6 + len(lines)]


def short(run, now):
    """The most meshes the replay lacks at one of the counted times: under the least of the run's counts at that time and the
    two beside it. What only the replay has from the first on (its own things) is taken off. None when one was not counted or
    nothing stood there in the run."""
    if not run or len(run) != len(now) or None in run or None in now or max(run) == 0:
        return None
    own = max(0, now[0] - run[0])
    return max(max(0, min(run[max(0, i - 1):i + 2]) - (n - own)) for i, n in enumerate(now))


def never_missing(r, out, name, what):
    """The replay at each time counted in through(): nothing gone that the run had then."""
    s = side(r)
    s.view(r, "FirstPerson")
    kept = out.get("through", {}).get(name) or {"t": [], "many": []}
    now = []
    for i, t in enumerate(kept["t"]):
        to = r.folder / ("replay-%s-%03d.txt" % (name, i))
        e2e.remove([to])
        if t is not None:
            r.g.run(*s.stand(r, t)[:-1], "wait 0.15", probe("Drawn", *kept["at"], to))
        now.append(parts(to))
    print("%s, meshes counted: run %s, replay %s" % (name, kept["many"], now))
    r.read("%s, %d times from just before it: the most meshes the replay lacked at one of them" % (what, len(now)), "0", short(kept["many"], now), lambda v: v == 0)


def did(r, one, two, what):
    """Did the run itself change a building between two of its moments? If not, `what` is a step by hand: a replay in
    which nothing changes either would prove nothing."""
    many = changed(r, one, two)
    print("the run, from %s to %s: %d things differ" % (one, two, many))
    if not many:
        r.by_hand("nothing changed in the run from %s to %s: %s" % (one, two, what))
    return many > 0


def wrong(r, out, name, tag="replay", only=None):
    """The differences of the run's list and the replay's at that moment, of the things `only` says; None when one is missing."""
    s = side(r)
    kept = out.get("lists", {}).get(name)
    bare = name.endswith(("-empty", "-gone"))     # the ground before anything was put up, or after it broke: nothing but leaves and trees there is a right answer
    file = r.folder / ("run-%s.txt" % name)
    then = of_run(r, name) or ([] if bare and file.exists() else None)
    if not kept or then is None:
        return None
    r.g.run(*s.stand(r, kept["t"]))
    now = (listed if bare else drawn)(r, "%s-%s" % (tag, name), *kept["at"])
    if now is None:
        return None
    # What the lists leave out by its root in the run (a tree of the game's pool) stands in the replay under one of ours.
    # Each one left out excuses one of ours, and none while the pool's own stands there too: that would be a double.
    out_of = lambda path: [t for t in ALL.things(path.read_text(encoding="utf-8")) if not still(t)]
    alike = lambda t, u: (t.sort, t.mesh, t.verts) == (u.sort, u.mesh, u.verts) and e2e.dist(t.p, u.p) < 0.5
    loose = out_of(file)
    for t in out_of(r.folder / ("%s-%s.txt" % (tag, name))):
        twin = next((i for i, u in enumerate(loose) if alike(t, u)), None)
        if twin is not None:
            loose.pop(twin)

    def was_there(d):
        twin = next((i for i, u in enumerate(loose) if alike(d[1], u)), None) if d[0] == "too much" else None
        if twin is not None:
            loose.pop(twin)
        return twin is not None
    if only:
        then, now = [t for t in then if only(t)], [t for t in now if only(t)]
        if not then:
            return None
    return [d for d in ALL.differences(then, now) if d[0] in WRONG and not was_there(d)]


def same(r, out, names, what, base=None, tag="replay", only=None, skinned=0.0):
    """Each list of the run against the replay's at its time: nothing missing, nothing twice, nothing elsewhere. `base`: a
    moment before anything changed; what differs there already (grass, stones) does not count later. `skinned`: metres a skinned
    mesh may be off, as its place is the middle of a box whose size differs: a bow that hung right read 0.18 (pc-2026-12-23j-tester2)."""
    side(r).view(r, "FirstPerson")
    known = wrong(r, out, base, tag, only) if base else []
    got = {}
    for name in names:
        d = wrong(r, out, name, tag, only)
        if d and skinned:
            d = [x for x in d if not (x[0] == "moved" and x[1].sort == "skinned" and float(x[2].split(" ")[0]) <= skinned)]
        got[name] = None if d is None or known is None else ALL.news(known, d)
        print("%s: %s" % (name, ALL.line_of(got[name]) if got[name] else got[name]))
        for t in sorted({d[1] for d in (got[name] or [])[:12]}):    # where, whose, and all of its kind in both lists: missing, or a second one in the run?
            lists = [of_run(r, name) or [], [u for u in ALL.things((r.folder / ("%s-%s.txt" % (tag, name))).read_text(encoding="utf-8")) if still(u)]]
            print("  %s, %d vertices, under %s at %.2f %.2f %.2f; all of it: run %s, replay %s" % (
                (t.mesh, t.verts, t.root) + t.p + tuple(["%s at %.2f %.2f %.2f" % ((u.root,) + u.p) for u in l if (u.mesh, u.verts) == (t.mesh, t.verts)] for l in lists)))
    values = [len(v) if v is not None else None for v in got.values()]
    r.read("%s: meshes, flames and lights that differ from the run at %s (log.txt names them)" % (what, ", ".join(got)), "0 each", values if None not in values else None,
           lambda v: v != [] and set(v) == {0})


# --- things on racks ------------------------------------------------------------------------------------------


CRAFTED_AXE = 87     # hangs on a weapon rack; the plane axe (80) did not (pc-2026-12-30-tester-2-n531)


def place(r, item):
    """The item's place in the game's own item list, which is what `_currentAddItem` of a weapon rack's slot and of the rock
    thrower holds (not its id); None when the game does not say."""
    told = re.search(r"returned (\d+)", " ".join(r.g.run("call static:TheForest.Items.ItemDatabase ItemIndexById %d" % item, errors_ok=True)[0].lines))
    return int(told.group(1)) if told else None


def hung_by_call(r, at, i=0):
    """The bridge line that hangs the i-th of the drying rack's own foods by the game's own method, where its key hangs nothing; None when there is no rack."""
    rack = of(r, "DryingRack", *at)
    if not rack:
        return None
    told = r.g.run("get %s DryingRack.foodItems[%d]._cookPrefab" % (rack[0][0], i), errors_ok=True)[0]
    return None if told.error else "call %s DryingRack.SpawnFoodPrefab %s" % (rack[0][0], r.shared("05_clock_start").handle(r, told))
