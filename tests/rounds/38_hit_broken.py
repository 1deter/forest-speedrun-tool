"""Round 38 of the test plan (final-test-plan.md): buildings hit, broken, repaired and loaded, in a replay. Played by
scripts/play-round.py. T-1588.md 17 to 20, 33, 34, 36 to 43 have passed for most kinds, and T-2254.md 1 to 4 and 6; here is what was left."""
import re

import e2e

NAME = "buildings hit and broken"
FILES = "both"

HITS, TRAP, REPAIR, BASE, LOADED, RAFT, CARDS = ("e2e-r38-" + n for n in ("hits", "trap", "repair", "base", "loaded", "raft", "cards"))
A, B, C = (636.0, -711.0), (654.0, -711.0), (618.0, -711.0)
STATE = "e2e-r38-mid"
SEA = (690.0, 44.0, -320.0)     # a raft floats here (tasks/notes/pc-2026-12-23j-tester2/s7w.py)


def lib(r):
    return r.shared("replays")


def side(r):
    return r.shared("side_by_side")


def built(r):
    return r.shared("buildings")


def to_start(r):
    f = lib(r).first(r)
    return ["tp %.2f %.2f %.2f 270" % (f.X, f.Y + 0.2, f.Z), "wait 1"]


def before(*what):
    """Buildings from before the run, for the start state's `prepare`."""
    def go(r):
        for kind, at in what:
            built(r).must(r, kind, *at, back=8)
        return to_start(r)
    return go


def stand(at, back):
    return lambda r, out: r.g.run(*built(r).look_at(*at, back=back))


# --- step 1: real hits -------------------------------------------------------------------------------------------


def swing(name, at):
    """Three strokes of the axe in the hand, at what stands before him."""
    def act(r, out):
        r.g.run(built(r).ALL.probe("Stand", at[0], at[1] - 1.6, 0), "wait 1", *["press Fire1", "wait 1.4"] * 3)
        built(r).seen(name, *at, 7)(r, out)
    return act


def hits(r):
    s, b = side(r), built(r)
    b.clean(r)
    out = s.film(r, HITS, [(1.5, stand(A, 6), None), (0, b.seen("cross", *A), None), (0, swing("cross-hit", A), None), (0, stand(B, 6), None), (0, b.seen("wall", *B), None), (0, swing("wall-hit", B), None), (0, ("wait 0.5",), "end")],
                 state={"hands": True, "prepare": before(("Cross", A), ("Wall", B))})
    mark = s.show(r, HITS)
    for name in ("cross", "wall"):
        if b.did(r, name, name + "-hit", "hit a %s from before the run three times with a real axe, WATCH: it leans as in the run, no heap" % name):
            b.same(r, out, (name, name + "-hit"), "a %s from before the run, three strokes of a real axe" % name)
    s.beside(r, out, ("cross", "cross-hit", "wall", "wall-hit"), "what was hit leans as in the run, no heap of copies", crop=None)
    s.over(r, mark)


# --- step 1t: a trap sprung and set again --------------------------------------------------------------------------


def spring(r, out):
    out["sprung"] = built(r).call(r, "trapTrigger", *A, "SprungTrap", within=9)
    if not out["sprung"]:
        print("traps within 60 m:", side(r).nearest(r, "trapTrigger", 60))
    r.g.run("wait 2.5")


def again(r, out):
    """Set again as he does it: Take held at the trap's own place for it."""
    s, b, g = side(r), built(r), r.g
    found = b.of(r, "trapTrigger", *A, 9)
    if not found:
        return
    h, mark = found[0][0], r.mark()
    g.run("call %s trapTrigger.enableTrapReset" % h, "wait 0.3", errors_ok=True)
    m = s.PLACE.search("\n".join(g.run("get %s trapTrigger.resetTrigger.transform.position" % h, errors_ok=True)[0].lines))
    if not m:
        return
    # The game's ResetTraps wants Take held for 3 or 4 s (tasks/notes/pc-2026-12-22-il/c-prompts.md, 2); 2.5 s did nothing (I-1707).
    g.run(*s.before_it([float(v) for v in m.groups()], 1, 60), "wait 1")
    # Held, it stood again and fell 1.1 s later with him still there (2026-12-31): he goes as soon as it is up.
    away = lambda now: b.look_at(*A, back=6)[:1] if up(r, now) else None
    got = b.through(r, out, "trap-reset", A, 7, ["hold Take 5.5", "wait 1", "get static:TheForest.Utils.Input DelayedActionAlpha"], 40, 0.08, then=away)
    g.run("wait 2", "release all", "wait 1")
    out["held"] = "the game's hold 1 s in: %s; exceptions meanwhile: %s" % (
        s.value(got[-1]), [l.strip()[:160] for l in r.said(mark).splitlines() if "Exception" in l][:2] or "none")


def up(r, now):
    """Whether the trap stands, by how high its sticks are: its own flag says "not sprung" after a spring too."""
    b = built(r)
    return b.stands(now, b.of_run(r, "trap-set"), b.of_run(r, "trap-sprung"))


def trap(r):
    s, b = side(r), built(r)
    b.clean(r)
    out = s.film(r, TRAP, [(1.5, stand(A, 6), None), (0, b.seen("trap-set", *A), None), (0, spring, None), (0, b.seen("trap-sprung", *A), None), (0, again, None), (0, stand(A, 6), None), (0, b.seen("trap-again", *A), None), (0, spring, None), (0, b.seen("trap-twice", *A), None)],
                 state={"hands": True, "prepare": before(("TrapDeadfall", A))})
    if not out.get("sprung"):
        r.stop("the deadfall trap could not be sprung (log.txt names the traps near it)")
    mark = s.show(r, TRAP)
    names = ("trap-set", "trap-sprung", "trap-again", "trap-twice")
    if not b.did(r, "trap-set", "trap-sprung", "spring a deadfall trap in a run, WATCH: all three sticks fall"):
        return s.over(r, mark)
    by_hand = "set a sprung trap again by hand in a run and spring it, WATCH: it stands again at that moment, once, and falls again"
    stood = [up(r, b.of_run(r, n)) for n in ("trap-again", "trap-twice")] if "held" in out else []
    twice = stood == [True, False]
    if not twice:
        names = names[:2]
        r.by_hand("the trap did not stand again after a held Take and then fall (stood, by its sticks' height, then: %s; %s): %s" % (
            stood, out.get("held", "no trap or no place to reset it from"), by_hand))
    b.same(r, out, names, "a deadfall trap set, sprung" + (", set again, sprung" if twice else ""))
    if twice:
        b.never_missing(r, out, "trap-reset", "the trap set again")
    s.beside(r, out, names, "all three sticks fall" + (", then it stands as the run has it, and they fall again" if twice else ""))
    s.over(r, mark)


# --- step 2: repairs ---------------------------------------------------------------------------------------------


REPAIRS = (("BuildingHealth", "RespawnBuilding"), ("FoundationHealth", "RespawnFoundation", "false"))     # tasks/notes/pc-2026-12-22-il/world-4-fires-traps.md, Q4


def mend(at, name, round_it=9):
    """Hit until it leans, a part of it off where it has parts, repaired whole by the game's own call; its meshes, and those
    of what stands `round_it` metres round it, counted through the repair."""
    def act(r, out):
        b, g = built(r), r.g
        did = []
        g.run(*b.look_at(*at, back=10))
        b.seen(name + "-whole", *at, 9)(r, out)
        for n in range(14):   # a hit turns each piece by nothing or a degree, and the turns add up (world-4-fires-traps.md, Q4); one in 0.5 s counts
            g.run(b.ALL.probe("Use", *at, 7, r.folder / (name + "-use.log")), "wait 0.7")
            b.drawn(r, "run-%s-now" % name, *at, 9)
            if b.changed(r, name + "-whole", name + "-now"):
                break
        print("%s: %d hits" % (name, n + 1))
        if b.smash(r, *at, kind="BuildingHealthChunk", within=9):
            did.append("a part off")
        g.run("wait 4")
        b.seen(name + "-hurt", *at, 9)(r, out)
        found = [(b.of(r, kind, *at, 9), kind, how) for kind, *how in REPAIRS]
        lines = ["call %s %s.%s" % (f[0][0], kind, " ".join(how)) for f, kind, how in found if f]
        if lines and any(not a.error for a in b.through(r, out, name + "-repair", at, round_it, lines, 24, 0.08)):
            did.append("repaired")
        g.run("wait 1.5")
        b.seen(name + "-repaired", *at, 9)(r, out)
        out.setdefault("did", {})[name] = did
    return act


def repairs(r):
    s, b = side(r), built(r)
    b.clean(r)
    kinds = (("Foundation", A, "foundation"), ("Dock", B, "dock"), ("LogCabin", C, "cabin"))
    up = []

    def ready(r):
        up.extend((k, at, n) for k, at, n in kinds if not b.put(r, k, *at, back=9))
        return to_start(r)
    out = s.film(r, REPAIR, [(1.5 if i == 0 else 0, mend(at, n), None) for i, (k, at, n) in enumerate(kinds)] + [(0, ("wait 0.5",), "end")], state={"hands": True, "prepare": ready})
    done = [n for n, did in out["did"].items() if "repaired" in did]
    print("done:", out["did"])
    if not done:
        r.stop("nothing was repaired: %s" % out["did"])
    mark = s.show(r, REPAIR)
    for n in done:
        by_hand = "hit the %s and repair it by hand in a run (T-1588.md 36), WATCH: every log there all the time" % n
        if not (b.did(r, n + "-whole", n + "-hurt", by_hand) and b.did(r, n + "-hurt", n + "-repaired", by_hand)):
            continue
        b.same(r, out, (n + "-whole", n + "-hurt", n + "-repaired"), "the %s from before the run: whole, hit%s, repaired" % (n, " with a part off" if "a part off" in out["did"][n] else ""))
        b.never_missing(r, out, n + "-repair", "the %s repaired" % n)
        s.beside(r, out, (n + "-whole", n + "-hurt", n + "-repaired"), "the %s: the same logs, none missing after the repair" % n, crop=None)
    s.over(r, mark)
    missing = [n for _, _, n in kinds if n not in done]
    if missing:
        r.by_hand("not put up or not repaired by a call: %s. Once by hand in a run (T-1588.md 36), WATCH: every log there before, during and after" % ", ".join(missing))


GRID = [(600.0 + 14 * (i % 4), -712.0 - 14 * (i // 4)) for i in range(12)]


def large(r):
    """A repair among twelve buildings: none of the others is missing for it."""
    s, b = side(r), built(r)
    b.clean(r)
    failed = []

    def ready(r):
        for at in GRID:
            wrong = b.put(r, "LeafShelter", *at, back=8)
            if wrong:
                failed.append((at, wrong))
        return to_start(r)

    def breaks(r, out):
        out["broken"] = b.smash(r, *GRID[6])
        r.g.run("wait 6")
    middle = (GRID[5][0], GRID[5][1])
    out = s.film(r, BASE, [(1.5, mend(middle, "among", 30), None), (0, stand(middle, 10), None), (0, b.seen("base", *middle, 30), None), (0, breaks, None), (0, b.seen("base-one-less", *middle, 30), None)], state={"hands": True, "prepare": ready})
    print("not put up:", failed)
    if not out.get("broken"):
        r.stop("the neighbour was not broken")
    if "repaired" not in out["did"]["among"]:
        r.stop("the shelter among the others was not repaired: %s, %s" % (out["did"], failed))
    mark = s.show(r, BASE)
    by_hand = "a building hit and repaired by hand in a large base in a run, WATCH: every log of all of them there"
    if b.did(r, "among-whole", "among-hurt", by_hand) and b.did(r, "among-hurt", "among-repaired", by_hand):
        b.same(r, out, ("among-whole", "among-hurt", "among-repaired"), "a shelter repaired among %d other buildings" % (11 - len(failed)))
        b.never_missing(r, out, "among-repair", "a shelter repaired in the base, all of it counted")
    if b.did(r, "base", "base-one-less", "a building of a large base broken in a run, WATCH: only that one goes"):
        b.same(r, out, ("base", "base-one-less"), "a neighbour broken")
    s.beside(r, out, ("among-hurt", "among-repaired", "base", "base-one-less"), "the whole base there, one gone at the end", crop=None)
    s.over(r, mark)


# --- step 2l: broken, a state of before it loaded, broken again ------------------------------------------------------


def loaded(r):
    s, b, g = side(r), built(r), r.g
    b.clean(r)

    def taken(r, out):
        e2e.remove([e2e.CONFIG / "savestates" / (STATE + ".fosave")])
        g.run("capture " + STATE, timeout=240)

    def broken(r, out):
        out.setdefault("broken", []).append(b.smash(r, *A))
        g.run("wait 0.6")

    def back(r, out):
        g.run("restore " + STATE, "wait 3", *b.look_at(*A, back=9), timeout=200)
    out = s.film(r, LOADED, [
        (1.5, stand(A, 9), None), (0, taken, None), (0, b.seen("stands", *A, 9), None), (0, broken, "flies"), (0, ("wait 5",), None), (0, b.seen("gone", *A, 9), None),
        (0, back, None), (0, b.seen("back", *A, 9), None), (0, broken, "flies-again"), (0, ("wait 5",), None), (0, b.seen("gone-again", *A, 9), None)], state={"hands": True, "prepare": before(("LogCabin", A), ("LeafShelter", B))})
    if out.get("broken") != [True, True]:
        r.stop("the cabin was not broken twice: %s" % out.get("broken"))
    again = "break a cabin in a run, load a state from before, break it again, WATCH: gone, back with the load, gone"
    if not all([b.did(r, one, two, again) for one, two in (("stands", "gone"), ("gone", "back"), ("back", "gone-again"))]):
        return
    mark = s.show(r, LOADED)
    b.same(r, out, ("stands", "gone", "back", "gone-again"), "a cabin broken, brought back by a state loaded in the run, broken again")
    s.beside(r, out, ("flies", "flies-again"), "each flying log with its own mesh, no white box, the second time too", crop=None)
    s.over(r, mark)


# --- step 3: a raft that floats -----------------------------------------------------------------------------------


def raft(r):
    s, b, g = side(r), built(r), r.g
    x, y, z = SEA

    def where(r):
        """The raft's own place, None when it is not told."""
        found = s.nearest(r, "RaftPush", 60)
        m = s.PLACE.search("\n".join(g.run("get %s RaftPush._raft.transform.position" % found[0][0], errors_ok=True)[0].lines)) if found else None
        return (found[0][0], tuple(float(v) for v in m.groups())) if m else (None, None)

    def seen(name):
        def act(r, out):
            _, at = where(r)
            if at:
                out.setdefault("ways", []).append(at)
                b.seen(name, at[0], at[2], 7)(r, out)
        return act

    def launched(r, out):
        g.run("tp %.0f %.0f %.0f 0" % SEA, "wait 1.2", b.ALL.probe("Make", "Raft"), "wait 0.5", b.ALL.probe("Place"), "wait 0.3", b.ALL.probe("Build", x, z, 24), "wait 2", errors_ok=True, timeout=60)
        h, at = where(r)
        out["raft"] = bool(h)
        if not h:
            return
        # What the raft is made of, before he stands on it: once he does, his own body hangs under it too.
        out["made"] = sorted({t.mesh for t in b.drawn(r, "raft-made", at[0], at[2], 7) or [] if t.sort != "skinned"})
        m = s.PLACE.search("\n".join(g.run("get %s RaftPush._driverPos.position" % h, errors_ok=True)[0].lines))
        seat = tuple(float(v) for v in m.groups()) if m else at
        g.run("tp %.2f %.2f %.2f 0" % (seat[0], seat[1] + 1.6, seat[2]), "wait 1.5")

    def rowed(r, out):
        h, _ = where(r)
        if h:
            g.run("call %s RaftPush.GrabEnter" % h, "press Take 3", "wait 1.5", "axis Horizontal 1 1.2", "hold Fire1 6", "wait 6.5", errors_ok=True, timeout=60)

    def left(r, out):
        g.run("press Take 3", "wait 1.2")

    def health(r, at):
        """The raft's own health; None when it is not told."""
        found = b.of(r, "BuildingHealth", at[0], at[2], 8)
        return s.number(g.run("get %s BuildingHealth.Hp" % found[0][0], errors_ok=True)[0]) if found else None

    def hurt(r, out):
        _, at = where(r)
        if at:
            was = health(r, at)
            g.run(b.ALL.probe("Use", at[0], at[2], 7, r.folder / "raft-use.log"), "wait 1", errors_ok=True)
            out["health"] = [was, health(r, at)]

    def whole(r, out):
        _, at = where(r)
        if at:
            b.call(r, "BuildingHealth", at[0], at[2], "RespawnBuilding", within=8)
            g.run("wait 1.5")
            out.setdefault("health", [None, None]).append(health(r, at))
    b.clean(r)
    out = s.film(r, RAFT, [(1.5, launched, None), (0, seen("floats"), None), (0, rowed, "rows"), (0, seen("rowed"), None), (0, left, None), (0, hurt, None), (0, seen("raft-hit"), None), (0, whole, None), (0, seen("raft-mended"), None)], state={"hands": True})
    ways = out.get("ways", [])
    if len(ways) < 2:
        r.stop("no raft floats at (%.0f, %.0f, %.0f)" % SEA)
    went = e2e.dist(ways[0], ways[1])
    if went < 1:
        r.by_hand("the raft did not move for the oar (%.1f m): row one 20 m by hand in a run, WATCH: it moves with the runner, also on the water" % went)
    mark = s.show(r, RAFT)
    hp = out.get("health", [])
    print("the raft's health before the hit, after it, repaired:", hp)
    hit = len(hp) > 1 and None not in hp[:2] and hp[1] < hp[0]
    mended = hit and len(hp) > 2 and hp[2] is not None and hp[2] > hp[1]
    # The foam round it is particles, which no run holds since T-2608.
    own = lambda t: t.sort not in ("skinned", "particles") and t.mesh in out["made"] and not re.search("BillBoard", t.mesh + t.mats)     # a key's picture comes and goes with where he stands
    b.same(r, out, [n for n in ("floats", "rowed", "raft-hit", "raft-mended") if n in out["lists"]], "a raft's own parts on the water: built, rowed %.0f m%s%s" % (went, ", hit" if hit else "", ", repaired" if mended else ""), only=own)
    s.beside(r, out, [n for n in ("floats", "rows", "rowed", "raft-hit", "raft-mended") if n in out["at"]], "one raft, under the runner while they row; hit it leans, no heap", crop=None)
    s.over(r, mark)
    if not mended:
        r.by_hand("its health does not tell of a hit and a repair here (%s): a raft that floats hit and repaired in a run (T-1588.md 36), WATCH: none of its logs is gone" % hp)


# --- step 4: the cards that did not change ---------------------------------------------------------------------------


def cards(r):
    s, b, g = side(r), built(r), r.g
    b.clean(r)

    def at_the(back, at):
        return lambda r, out: g.run(b.ALL.probe("Stand", at[0], at[1] - back, 0), "wait 1.5")

    def logs(r, out):
        """An empty holder has no card for one who carries nothing."""
        found = b.of(r, "LogHolder", *B, 9)
        if found:
            g.run("set %s LogHolder.Logs 3" % found[0][0], "wait 0.5", errors_ok=True)

    def ready(r):
        wrong = b.put(r, "LeafShelter", *A, back=9, finish=False)
        if wrong:
            r.stop("no blueprint of a shelter stands there: " + wrong)
        b.must(r, "LogHolder", *B, back=9)
        return to_start(r)
    for w, h in ((1920, 1080), (2560, 1440)):
        r.window(w, h)
        sid = "%s-%d" % (CARDS, h)
        b.clean(r)
        far, count, card = ["%s-%d" % (n, h) for n in ("blueprint-5m", "blueprint-near", "holder-near")]
        out = s.film(r, sid, [(1.5, at_the(5, A), far), (0, b.up_to(A, b.COUNT, count), None), (0, logs, None), (0, b.up_to(B, b.LOGS, card), None), (0, ("wait 0.5",), "end")],
                     state={"hands": True, "prepare": ready})
        mark = s.show(r, sid)
        b.told(r, out, (count,), "the count over the blueprint")
        s.beside(r, out, (far, count, card), "%dx%d: the count over the blueprint, what the log holder shows and the keys: the run's size and place" % (w, h), tag="cards", crop=None)
        if not out["cards"][card]:
            r.by_hand("%dx%d: the holder's own card was not on by the script's reading: seen in the picture above it is right, else once at a holder with logs in a run" % (w, h))
        s.over(r, mark)
    said = r.said(0)
    r.read("the log: 'not found' of the cards' two names", "0", len(re.findall(r"_scaleDepthByMonitorHeight or _baseMonitorHeight not found", said)) if said else None, lambda v: v == 0)


STEPS = [
    ("1", "a real axe on a cross and a wall", ["T-1589", "T-1213"], hits, False),
    ("1t", "a trap sprung, set again, sprung", ["T-1624", "T-1891", "T-1213"], trap, False),
    ("2", "a foundation, a dock, a cabin repaired", ["T-2152"], repairs, False),
    ("2b", "a repair in a base of twelve", ["T-1891", "T-2152"], large, False),
    ("2l", "broken, brought back by a load, broken again", ["T-1624", "T-1891", "T-2293", "T-2294"], loaded, False),
    ("3", "a raft on the water: rowed, hit, repaired", ["T-1589", "T-2152", "T-1214"], raft, False),
    ("4", "counts, a holder's card, keys at two sizes", ["T-2254"], cards, False),
]
LEFT = {"T-1214": "the sled and the glider: round 39"}
