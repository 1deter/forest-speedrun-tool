"""Round 33 of the test plan (final-test-plan.md): fires and food in a replay, food after RESTART. Played by
scripts/play-round.py. T-1588.md 21, 23, 24, 26, 28 and 31, T-2296.md 1 to 4 and 7 and T-2151.md 1 to 9 have passed; here is
what was left, and one plain fire beside it."""
import re
import time

import e2e

NAME = "fires and food"
FILES = "both"

ME = "static:TheForest.Utils.LocalPlayer"
FIRE, GLOW, PLAIN, FOOD, WATCHED = ("e2e-r33-" + n for n in ("fire", "glow", "plain", "food", "watched"))
A, B = (640.0, -702.0), (632.0, -702.0)       # two plots west of the rounds' place, 8 m apart
RAW = "1"                                     # the food's state as the testers put raw meat on
NOW = "get static:UnityEngine.Time time"


def lib(r):
    return r.shared("replays")


def side(r):
    return r.shared("side_by_side")


def built(r):
    return r.shared("buildings")


def home(r):
    f = lib(r).first(r)
    return "tp %.2f %.2f %.2f 270" % (f.X, f.Y + 0.2, f.Z)


# --- step 1: fires ----------------------------------------------------------------------------------------


def before(*kinds):
    """The kinds put up and lit at A and B before the start state is captured."""
    def prepare(r):
        b = built(r)
        for kind, at in zip(kinds, (A, B)):
            b.must(r, kind, *at)
            if not b.light(r, *at) and "Light" not in kind:
                r.stop("the %s has nothing to light" % kind)
        r.g.run("wait 2")
        return [home(r), "wait 1"]
    return prepare


def broken(at):
    def act(r, out):
        out.setdefault("broken", []).append(built(r).smash(r, *at))
        r.g.run("wait 0.4")
    return act


def lit_in_run(r, out):
    b = built(r)
    out["third"] = b.put(r, "FireRockPit", *A) or (None if b.light(r, *A) else "nothing to light")
    r.g.run("wait 1.5")


def fires(r):
    s, b = side(r), built(r)
    built(r).clean(r)
    out = s.film(r, FIRE, [
        (1.5, lambda r, out: r.g.run(*b.look_at(*A)), None),
        (0, b.seen("both-burn", *A), None),
        (0, broken(A), "breaks"),
        (0, ("wait 9",), None),
        (0, b.seen("one-gone", *A), None),
        (0, lambda r, out: r.g.run(*b.look_at(*B)), None),
        (0, b.seen("other-burns", *B), None),
        (0, lit_in_run, None),
        (0, b.seen("third-burns", *A), None),
        (0, broken(A), None),
        (0, ("wait 9",), None),
        (0, b.seen("third-gone", *A), None),
    ], state={"hands": True, "prepare": before("Fire", "Fire")})
    if out.get("third") or out.get("broken") != [True, True]:
        r.stop("the run did not do it all: the third fire: %s; broken: %s" % (out.get("third") or "lit", out.get("broken")))
    mark = s.show(r, FIRE)
    b.same(r, out, ("both-burn", "one-gone", "other-burns", "third-burns", "third-gone"), "two fires lit before the run, one lit in it")
    s.beside(r, out, ("both-burn", "breaks", "one-gone"), "both fires burn from the start, the broken one flies apart and its flames, smoke and light go with it")
    s.beside(r, out, ("other-burns", "third-burns", "third-gone"), "the other burns on; the one built in the run burns, then is gone")
    s.over(r, mark)
    r.g.run("wait 2")
    r.read("after it: the watcher's own two fires, the first broken by the run in this same world, the other burning", "None, True", [b.lit(r, *A), b.lit(r, *B)], lambda v: str(v[0]) == "None" and v[1] == "True")
    r.by_hand("a raft with a lit fire on it broken as it floats, in a run: in the replay both go together and nothing burns over the water")


def glow(r):
    """The two of T-1588.md 24 nobody has seen yet."""
    s, b = side(r), built(r)
    built(r).clean(r)
    out = s.film(r, GLOW, [
        (1.5, lambda r, out: r.g.run(*b.look_at(*A)), None), (0, b.seen("head-burns", *A), None), (0, broken(A), "head-breaks"), (0, ("wait 9",), None), (0, b.seen("head-gone", *A), None),
        (0, lambda r, out: r.g.run(*b.look_at(*B)), None), (0, b.seen("lamp-on", *B), None), (0, broken(B), "lamp-breaks"), (0, ("wait 9",), None), (0, b.seen("lamp-gone", *B), None),
    ], state={"hands": True, "prepare": before("EffigyHead", "SkullLight")})
    if out.get("broken") != [True, True]:
        r.stop("the head effigy and the skull lamp were not both broken: %s" % out.get("broken"))
    mark = s.show(r, GLOW)
    b.same(r, out, ("head-burns", "head-gone", "lamp-on", "lamp-gone"), "a head effigy and a skull lamp from before the run")
    s.beside(r, out, ("head-burns", "head-breaks", "head-gone", "lamp-on", "lamp-breaks", "lamp-gone"), "each glows until it breaks, its light goes with it")
    s.over(r, mark)


def plain(r):
    """T-1588.md 22, 29: the old way of showing buildings, and a run without building lines."""
    s, b, x = side(r), built(r), lib(r)
    b.clean(r)
    acts = [(1.5, lambda r, out: r.g.run(*b.look_at(*A)), None), (0, b.seen("plain-burns", *A), None), (0, broken(A), "plain-breaks"), (0, ("wait 9",), None), (0, b.seen("plain-gone", *A), None)]
    out = s.film(r, PLAIN, acts, state={"hands": True, "prepare": before("Fire")})
    r.set("practicerun", "_replayBuildingSceneCfg.Value", "false")
    mark = s.show(r, PLAIN)
    s.beside(r, out, ("plain-burns", "plain-breaks", "plain-gone"), "ReplayBuildingScene off: the fire burns, breaks, is gone; no whole fire among the flying logs", tag="off")
    s.over(r, mark)
    r.set("practicerun", "_replayBuildingSceneCfg.Value", "true")
    b.clean(r)
    r.set("runtimer", "_recordBuildings", "false")
    out = s.film(r, PLAIN + "-bare", [(when, do, name and name.replace("plain", "bare")) for when, do, name in acts[:1]] + [
        (0, ("wait 0.5",), "bare-burns"), (0, broken(A), "bare-breaks"), (0, ("wait 9",), "bare-gone")], state={"hands": True, "prepare": before("Fire")})
    r.set("runtimer", "_recordBuildings", "true")
    mark = s.show(r, PLAIN + "-bare")
    s.beside(r, out, ("bare-burns", "bare-breaks", "bare-gone"), "a run recorded with RecordBuildings off: no exception, the fire is not worse than a missing one", tag="bare")
    s.over(r, mark)


# --- step 2: food on a fire (T-2296.md 5, 6, 8 to 12) ------------------------------------------------------


def put_on(r, at, kind="Fire2", i=0):
    """One piece of the kind's own list of foods laid on; its handle is found by foods()."""
    found = built(r).of(r, kind, *at)
    if not found:
        return r.stop("no %s stands there" % kind)
    h = found[0][0]
    prefab = r.shared("05_clock_start").handle(r, r.g.run("get %s %s.foodItems[%d]._cookPrefab" % (h, kind, i))[0])
    r.g.run("call %s %s.SpawnFoodPrefab %s%s" % (h, kind, prefab, " false " + RAW if kind == "Fire2" else ""), "wait 0.5")


def foods(r, at):
    """[(age in seconds, status)] of the food there, the oldest first; the age as Game/FoodKeeper has it: _doneTime is what it had at the last load."""
    s, out = side(r), []
    for h, _ in built(r).of(r, "Cook", at[0], at[1], 3):
        b = r.g.run("get %s Cook._startTime" % h, NOW, "get %s Cook.CurrentStatus" % h, "get %s Cook._doneTime" % h)
        a, n, had = s.number(b[0]), s.number(b[1]), s.number(b[3])
        out.append((round(had + n - a, 1) if None not in (a, n, had) else None, s.value(b[2])))
    return sorted(out, key=lambda f: -(f[0] or 0))


def turned(r, at, what, not_these, seconds):
    """Waits until the one piece there is in a state none of `not_these`; that state (raw, cooked, burnt: the game's own words)."""
    state = lambda: [f[1] for f in foods(r, at)]
    r.until(what, lambda: len(state()) == 1 and state()[0] and state()[0] not in not_these, seconds)
    return state()[0]


def cook(r, words):
    """A fire at A with one piece of meat, cooked; the states' names into `words`."""
    b = built(r)
    b.must(r, "Fire", *A)
    if not b.light(r, *A):
        r.stop("the fire has nothing to light")
    put_on(r, A)
    words["raw"] = turned(r, A, "the raw meat on the fire", (), 5)
    words["cooked"] = turned(r, A, "the meat cooked", (words["raw"],), 60)


def food_state(r, sid, prepare):
    """A spot with a start state holding what `prepare` puts up, and no run."""
    f = lib(r).first(r)
    built(r).clean(r)
    y = lib(r).calm(r)
    r.shared("05_clock_start").make_state(r, sid, (f.X, y, f.Z), hands=True, prepare=prepare, start="manual")


def again(r, sid):
    r.g.run("restart " + sid, "wait 1", timeout=300)


def food(r):
    b, s, g = built(r), side(r), r.g
    had = {}

    def cooked(r):
        cook(r, had)
        had["piece"] = foods(r, A)[0]
        g.run(home(r), "wait 0.5")
        return []
    sid = FOOD + "-cooked"
    food_state(r, sid, cooked)
    age, status = had["piece"]
    print("the cooked piece just before the capture:", had)
    g.run("wait 1")
    again(r, sid)
    got = foods(r, A)
    r.read("a cooked piece, RESTART: how many lie there, its state", "1, %s" % status, [len(got)] + [f[1] for f in got[:1]], lambda v: v == [1, status])
    r.read("its age, s (at the capture %.1f, a few seconds on)" % age, "%.0f to %.0f" % (age, age + 15), got[0][0] if got else None, lambda v: age - 0.5 <= v <= age + 15)
    had["burnt"] = turned(r, A, "the meat burnt", (had["raw"], had["cooked"]), 150)
    again(r, sid)
    r.read("left until burnt, RESTART: what lies there", "1 piece, %s" % status, [len(foods(r, A))] + [f[1] for f in foods(r, A)[:1]], lambda v: v == [1, status])
    if not b.smash(r, *A):
        return r.stop("the fire could not be broken")
    g.run("wait 3")
    gone = b.lit(r, *A)
    again(r, sid)
    r.read("the fire broken, RESTART: did it stand after the break, does it burn now, food on it", "None, True, 1", [str(gone), b.lit(r, *A), len(foods(r, A))], lambda v: v == ["None", "True", 1])
    r.look("the fire and the cooked meat are back", *[r.shot("food-back") for _ in [g.run(*b.look_at(*A, back=2.5))]])


def cold(r):
    """T-2296.md 12: raw meat on a fire that has gone out."""
    b, g = built(r), r.g

    def out_fire(r):
        b.must(r, "Fire", *A)
        b.light(r, *A)
        g.run("wait 1")
        if b.lit(r, *A) != "True":
            r.stop("the fire never burnt")
        put_on(r, A)
        g.run("wait 1")
        b.call(r, "Fire2", *A, "Off")
        g.run("wait 1")
        if b.lit(r, *A) != "False":
            r.stop("the fire did not go out")
        g.run(home(r))
        return []
    sid = FOOD + "-cold"
    food_state(r, sid, out_fire)
    first = foods(r, A)
    print("on the fire that is out:", first)
    g.run("wait 30")
    alone = foods(r, A)     # the game cooks what lies there by its own time, fire or no fire (tester-2, 2026-12-26)
    g.run("wait 30")
    before = foods(r, A)
    again(r, sid)
    now = foods(r, A)
    r.read("a fire that is out, a minute later: the piece as it was; after RESTART: how many, its state", "1 and the state it had at the capture", [len(now)] + [f[1] for f in now[:1]] if first else None, lambda v: v == [1, first[0][1]])
    print("before the RESTART:", before)
    r.by_hand("T-2296.md 12's rest: a cooked piece on a fire that is out does not burn; light the fire, wait, RESTART: raw again, not cooked at once")
    g.run("wait 30")
    late = foods(r, A)
    r.read("30 s on, still out: its state", "as 30 s after the capture without a RESTART: %s" % (alone[0][1] if alone else "not read"), late[0][1] if alone and late else None, lambda v: v == alone[0][1])


def rack(r):
    """T-2296.md 9: food on a drying rack."""
    b, g = built(r), r.g

    def hang(r):
        b.must(r, "DryingRackLite", *B)
        put_on(r, B, "DryingRack")
        g.run("wait 2", home(r))
        return []
    sid = FOOD + "-rack"
    food_state(r, sid, hang)
    was = foods(r, B)
    g.run("wait 20")
    again(r, sid)
    now = foods(r, B)
    r.read("food on a drying rack 20 s later, RESTART: how many, its state", "as at the capture: %s" % was, [len(now)] + [f[1] for f in now[:1]] if was else None, lambda v: v == [len(was), was[0][1]])
    r.by_hand("T-2296.md 5's and 9's rest: start states with a cooked and a burnt piece, RESTART after a change (look, age, `stats|cooked` before and after); RESTART after the rack's food was done")
    r.look("it hangs on the rack", *[r.shot("rack-back") for _ in [g.run(*b.look_at(*B, back=3))]])


def watched(r):
    """T-2296.md 10, 11: a run whose start has a cooked piece, burnt in the run; the watcher's own goes on after."""
    s, b, g = side(r), built(r), r.g
    b.clean(r)

    words = {}

    def cooked(r):
        cook(r, words)
        g.run(home(r))
        return []

    def burn(r, out):
        out["words"] = dict(words, burnt=turned(r, A, "the meat burnt", (words["raw"], words["cooked"]), 150))
    out = s.film(r, WATCHED, [
        (1.5, lambda r, out: r.g.run(*b.look_at(*A, back=2.5)), None), (0, b.seen("cooked", *A, 3), None), (0, burn, None),
        (0, ("wait 1",), None), (0, b.seen("burnt", *A, 3), None)], state={"hands": True, "prepare": cooked})
    mark = s.show(r, WATCHED)
    own = foods(r, A)
    s.beside(r, out, ("cooked", "burnt"), "the meat on the fire is cooked from the replay's start, not raw, and burnt when it was", crop=(0.2, 0.2, 0.8, 1.0))
    g.run("wait 10")
    held = foods(r, A)
    s.over(r, mark)
    print("the watcher's own food as the replay began, 10 s and more into it:", own, held)
    after = foods(r, A)
    r.read("the watcher's own piece after the replay: how many, its state", "1, %s, as the run left it" % out["words"]["burnt"], [len(after)] + [f[1] for f in after[:1]], lambda v: v == [1, out["words"]["burnt"]])
    said_of = r.said(mark)
    r.read("warnings of the food's keeper", "0", len(re.findall(r"\[Warning[^\r\n]*FoodKeeper", said_of)) if "Replay camera: on" in said_of else None, lambda v: v == 0)


def pot(r):
    r.by_hand("T-2296.md 8: a pot of stew with one ingredient on a fire, a start state, RESTART: the pot and its ingredient stand; one put on after the capture is gone or left alone as before, no warning in the log")


# --- step 3: an own effigy ----------------------------------------------------------------------------------


def said_true(block):
    return not block.error and re.search(r"returned True", "\n".join(block.lines)) is not None


def effigy(r):
    """T-2151: a small effigy burns 600 s of its own; ten minutes with replays on count only outside them."""
    s, b, g = side(r), built(r), r.g
    b.clean(r)
    lib(r).run_of(r, "e2e-r33-bare", state=False)
    b.must(r, "EffigySmall", *B)
    for one in b.of(r, "enableEffigy", *B)[:1]:      # receiveLightFire does nothing on a script that is off, as it is until he stands in reach (IL)
        g.run("set %s enableEffigy.enabled true" % one[0])
    if not b.call(r, "enableEffigy", *B, "receiveLightFire"):
        return r.stop("the effigy has nothing to light")
    g.run("wait 2")
    there = lambda: (b.of(r, "enableEffigy", *B) or [None])[0]
    if not there():
        return r.stop("the effigy is not there")
    h = there()[0]
    # its own flag and the end it waits for; neither proves flames (the overlay sets that end anew after a replay): those are looked at
    burns = lambda: [g.get(h, "enableEffigy.lightBool"), str(said_true(g.run("call %s enableEffigy.IsInvoking die" % h, errors_ok=True)[0]))]
    g.run(*b.look_at(*B))
    lit_before = burns()
    r.shot("effigy-before")
    age = lambda: s.number(g.run("get %s enableEffigy.timer._startTime" % h)[0])
    now = lambda: s.number(g.run(NOW)[0])
    began, first = age(), now()
    g.run(home(r))
    mark = s.show(r, "e2e-r33-bare")
    until, start = time.time() + 110, now()
    while time.time() < until:     # it plays: a paused replay stops the game's time, and nothing would grow older anyway
        if lib(r).get(r, "_clock.Paused") == "True":
            g.run("call %s._clock.TogglePause" % s.runner(r))
        g.run("wait 0.3")
    stop = now()
    s.over(r, mark)
    ended, last = age(), now()
    if None in (began, first, start, stop, ended, last):
        return r.read("the effigy's own timer and the game's time", "read each time", None, bool)
    played = stop - start
    if played < 60:
        return r.stop("the game's time ran only %.0f s in 110 s of replay: too little to tell" % played)
    outside = last - first - played
    print("the effigy's start and the game's time, before and after:", began, first, ended, last)
    r.read("%.0f s of the game's time in a replay that played: how much older the lit effigy grew by its own timer, s" % played, "%.0f at the most, what passed outside it" % outside, round((last - ended) - (first - began), 1), lambda v: -1 <= v <= outside + 1)
    lit_after = burns()
    r.read("the effigy's own flag that it is lit, its end still to come: before the replay, after it", "True, True both times", [lit_before, lit_after] if lit_before == ["True", "True"] else None, lambda v: v[0] == v[1])
    g.run(*b.look_at(*B))
    r.look("the effigy burns after the replay as before it", "effigy-before", r.shot("effigy-after"))

    def burnt():
        """Its light out, or the game took it away: it can go between two reads (2026-12-31)."""
        if not b.of(r, "enableEffigy", *B):
            return True
        lit = g.run("get %s enableEffigy.lightBool" % h, errors_ok=True)[0]
        return bool(lit.error) or s.value(lit) == "False"
    r.until("the effigy to burn out, 600 s of its own", burnt, 720)
    here = now()
    r.read("the same effigy left alone: its own seconds until it burnt out, without the replay's", "600, 15 more or less", round(here - ended) if here is not None else None, lambda v: 585 <= v <= 615)
    g.run(*b.look_at(*B))
    r.look("the effigy burnt out: no flames, no light", r.shot("effigy-out"))
    return None


STEPS = [
    ("1", "fires from before the run and one lit in it, broken", ["T-1630", "T-1890"], fires, False),
    ("1g", "a head effigy and a skull lamp broken in the run", ["T-1630", "T-1890"], glow, False),
    ("1p", "the same without ReplayBuildingScene, without RecordBuildings", ["T-1630", "T-1890"], plain, False),
    ("2", "cooked food after RESTART, left until burnt, its fire broken", ["T-2296"], food, False),
    ("2c", "raw meat on a fire that is out", ["T-2296"], cold, False),
    ("2r", "food on a drying rack", ["T-2296"], rack, False),
    ("2w", "WATCH of a run whose start has cooked meat", ["T-2296"], watched, False),
    ("2p", "a pot of stew", ["T-2296"], pot, False),
    ("3", "an own lit effigy under a replay of 110 s, then left to burn out (12 min)", ["T-2151"], effigy, False),
]
LEFT = {"T-1630": "a raft broken with its fire: by hand", "T-1890": "what the reading costs beside ten lit fires: round 37's step 4", "T-2296": "the pot; cooked and burnt starts and the count of cooked meals (5), a rack's food that is done (9), a cooked piece on a fire that is out (12): by hand"}
