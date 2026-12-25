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
LIVES = re.compile(r"mutant|animal|deer|rabbit|lizard|raccoon|boar|squirrel|turtle|tortoise|goose|bird|seagull|fish|butterfly|leaf|leaves|Go\(Clone\)|^lb_|^Feather|^Pooling$", re.I)
MADE = re.compile(r"[Bb]uilt|^Ghost_|Trap_|HouseBoat|EffigyHead|ForestOverlay")     # LeafHutBuilt, Ghost_RabbitTrap: a building for all its name
WRONG = ("missing", "too much", "moved", "turned", "size")


def side(r):
    return r.shared("side_by_side")


# --- put up, used, broken -------------------------------------------------------------------------------


def clean(r):
    """The world without what earlier steps of this play put up: a start state taken before the first of them, put back."""
    x = r.shared("replays")
    y = x.calm(r)
    if not getattr(r, "clean_state", False):
        f = x.first(r)
        x.clock(r).make_state(r, CLEAN, (f.X, y, f.Z), hands=True, start="manual")
        r.clean_state = True
        return
    r.g.run("restart " + CLEAN, "wait 3", timeout=300)


def put(r, kind, x, z, back=6, finish=True):
    """A building of the kind at (x, z), finished; he stands `back` metres south of it, looking at it. "" or what went wrong:
    what is drawn there before and after says whether one stands, the calls alone do not."""
    empty = listed(r, "plot-before", x, z, 8)
    if empty is None:
        return "what is drawn at the plot is not told"
    b = r.g.run(probe("Stand", x, z - 4, 0), "wait 0.5", probe("Make", kind), "wait 0.5", probe("Aim", x, z, 2), "wait 0.2", probe("Place"), probe("Stand", x, z - back, 0), "wait 1.1",
                *([probe("Build", x, z, 6), "wait 1.5"] if finish else []), errors_ok=True, timeout=120)
    bad = [a.error or said(a) for a in b if a.cmd.startswith("call ") and (a.error or said(a).startswith("FAIL"))]
    if bad:
        r.g.run(probe("Away"), errors_ok=True)
    elif not came(empty, listed(r, "plot-after", x, z, 8), ghost=not finish):
        bad = ["nothing of it stands there"]
    return "; ".join(bad)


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
    """The method called on the nearest component of the kind there; False when there is none."""
    found = of(r, kind, x, z, within)
    if not found:
        return False
    r.g.run("call %s %s.%s%s" % (found[0][0], kind, method, "".join(" " + a for a in args)))
    return True


def light(r, x, z):
    """A fire or an effigy there lit by the game's own calls."""
    return call(r, "Fire2", x, z, "Burn") or call(r, "enableEffigy", x, z, "receiveLightFire")


def smash(r, x, z, kind="BuildingHealth"):
    """Broken down, as the last hit does it."""
    found = of(r, kind, x, z)
    if not found:
        return False
    r.g.run("call %s %s.Collapse %.2f,%.2f,%.2f" % ((found[0][0], kind) + found[0][1]))
    return True


def lit(r, x, z):
    """Does the fire there burn; None when none stands."""
    found = of(r, "Fire2", x, z)
    return r.g.get(found[0][0], "Fire2._lit") if found else None


# --- what is drawn ---------------------------------------------------------------------------------------


def still(t):
    """No creature and no leaf in the wind."""
    return bool(MADE.search(t.root)) or not LIVES.search(t.root)


def listed(r, name, x, z, radius):
    """What is drawn round (x, z), in <name>.txt of the round's folder; None when nothing was written, [] for bare ground."""
    to = r.folder / (name + ".txt")
    e2e.remove([to])
    r.g.run(probe("Drawn", x, z, radius, to))
    if not to.exists():
        return None
    return [t for t in ALL.things(to.read_text(encoding="utf-8")) if still(t)]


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
    return [t for t in ALL.things(file.read_text(encoding="utf-8")) if still(t)] or None if file.exists() else None


def did(r, one, two, what):
    """Did the run itself change a building between two of its moments? If not, `what` is a step by hand: a replay in
    which nothing changes either would prove nothing."""
    a, b = of_run(r, one), of_run(r, two)
    many = len([d for d in ALL.differences(a, b) if d[0] in WRONG and MADE.search(d[1].root)]) if a and b else 0
    print("the run, from %s to %s: %d things differ" % (one, two, many))
    if not many:
        r.by_hand("nothing changed in the run from %s to %s: %s" % (one, two, what))
    return many > 0


def wrong(r, out, name, tag="replay"):
    """The differences of the run's list and the replay's at that moment; None when one is missing."""
    s = side(r)
    kept = out.get("lists", {}).get(name)
    then = of_run(r, name)
    if not kept or not then:
        return None
    r.g.run(*s.stand(r, kept["t"]))
    now = drawn(r, "%s-%s" % (tag, name), *kept["at"])
    if not now:
        return None
    return [d for d in ALL.differences(then, now) if d[0] in WRONG and not ALL.cleared(d)]


def same(r, out, names, what, base=None, tag="replay"):
    """Each list of the run against the replay's at its time: nothing missing, nothing twice, nothing elsewhere. `base`: a
    moment before anything changed; what differs there already (grass, stones) does not count later."""
    side(r).view(r, "FirstPerson")
    known = wrong(r, out, base, tag) if base else []
    got = {}
    for name in names:
        d = wrong(r, out, name, tag)
        got[name] = None if d is None or known is None else ALL.news(known, d)
        print("%s: %s" % (name, ALL.line_of(got[name]) if got[name] else got[name]))
    values = [len(v) if v is not None else None for v in got.values()]
    r.read("%s: meshes, flames and lights that differ from the run at %s (log.txt names them)" % (what, ", ".join(got)), "0 each", values if None not in values else None,
           lambda v: v != [] and set(v) == {0})
