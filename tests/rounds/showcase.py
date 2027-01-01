"""The replay showcase (scripts/replay-showcase.py): for somebody who watches the screen, not a test. Each part plays a run
live, with no picture taken (a picture holds the game up for a second), then its replay, with a caption at the top of the
screen for what to look at. What the parts do in the game is what the rounds 27 to 40 do, by their own acts: here their
moments only note the run's clock (scripts/replay-showcase.py puts that in the place of the pictures)."""
import math
import re

import e2e

NAME = "the replay showcase"
FILES = "both"

ME = "static:TheForest.Utils.LocalPlayer"
WEATHER = "static:TheForest.Utils.Scene WeatherSystem"
OPENING = "e2e-show-opening"
FAR_END = 618                                    # the opening run's end box: 32 m over open ground
WEST, EAST, FAR = (636.0, -711.0), (654.0, -711.0), (618.0, -711.0)     # three plots south of the spots' way
MEADOW = (828.0, 98.0, -707.0)                   # berries and mushrooms
WOOD = (640.0, 95.1, -660.0)                     # where the birds of round 39 are
SEA = (690.0, 44.0, -320.0)
DEEP = ("tp 330 33 1405 0", "hold Crouch 2", "wait 1.6")
NORMAL, QUARTER, HALF = 3, 1, 2                  # ReplayClock.Speeds: 0.1, 0.25, 0.5, 1, 2


def lib(r):
    return r.shared("replays")


def side(r):
    return r.shared("side_by_side")


def built(r):
    return r.shared("buildings")


def go(r, *lines, timeout=120):
    """Bridge lines; one that is refused is printed, the show goes on."""
    for b in r.g.run(*lines, errors_ok=True, timeout=timeout):
        if b.error:
            print("not done: `%s`: %s" % (b.cmd, b.error))


def clock(r):
    return side(r).number(r.g.run(side(r).elapsed(r))[0])


# --- a run, live -----------------------------------------------------------------------------------------------


def say(what, seconds=6):
    """An act: a caption."""
    return lambda r, out: r.caption(what, seconds)


def mark(name):
    """An act: the run's clock kept under the name, for the captions of the replay."""
    def act(r, out):
        out["at"][name] = {"t": clock(r)}
    return act


def keys(*lines):
    return lambda r, out: go(r, *lines)


def trying(what, act):
    """An act that may not come off (no animal near, a throw that fails): said, and the run goes on without it."""
    def tried(r, out):
        r.trying(what, lambda: act(r, out))
    return tried


def clear(r):
    """The slot's own gate stands in the first run's way, and on v0.24.528 every WATCH doubles its saved points until the
    game stands still for seconds: away with it, in the game's memory alone (nothing is saved). Slot 5 of the anonymous
    saves has a wall with a door on the way too."""
    s, f = side(r), lib(r).first(r)

    def away():
        gates = s.nearest(r, "WallDefensiveGateArchitect", 100000)
        walls = [(h, p) for h, p in s.nearest(r, "PrefabIdentifier", 60, "Ex_WallChunkBuilt") if FAR_END - 3 < p[0] < f.X and abs(p[2] - f.Z) < 4]
        go(r, *["destroy " + h for h, _ in gates + walls] + ["wait 0.3"])
    r.trying("the gate in the way", away)


def film(r, sid, *acts, state=None, day=30, end=None, on_foot=False):
    """A run of its own spot with the acts one after the other; {"at": {name: {"t": seconds of the run}}}. `state`: the
    words of make_state, None for a spot with no start state; `end`: its end box's x; `on_foot`: he walks into it."""
    x, g, s = lib(r), r.g, side(r)
    f = x.first(r)
    r.caption("Getting the next run ready ...", 5)
    y = x.calm(r)
    clear(r)
    r.undo("set %s Instance.TimeOfDay %s" % (s.ATMOSPHERE, g.get(s.ATMOSPHERE, "Instance.TimeOfDay") or day))
    g.run("set %s Instance.TimeOfDay %s" % (s.ATMOSPHERE, day), "wait 0.3")
    if state is not None:
        x.clock(r).make_state(r, sid, (f.X, y, f.Z), narrow=True, **state)
    else:
        e2e.segments(r.context(), x.clock(r).ends(f.spot(sid, f.X, y + 0.1, f.Z, end=end or f.END)))
    had = len(x.files(r).runs(sid))
    g.run("release all", "tab close", "select " + sid, "restart " + sid, timeout=300)
    r.until("the wait for the first move at " + sid, lambda: f.holding(g), 60)
    r.caption("THE RUN, played live. The clock starts with the first step.", 5)
    r.rest(1.5)
    g.run("axis Vertical 1 0.3", "wait 0.5")
    if f.holding(g):
        r.stop("the first steps did not start the clock of " + sid)
    out = {"at": {}, "traces": {}}
    for act in acts:
        act(r, out)
    out["ends"] = clock(r)
    if on_foot:
        g.run("hold Run 6", "axis Vertical 1 6")
        r.until("the end of %s on foot" % sid, lambda: f.card(g), 12)
    else:
        g.run("release all", "wait 0.3", "tp %.2f %.2f %.2f 270" % (end or f.END, f.Y, f.Z), "wait 0.3")
    g.run("release all")
    r.until("the finish of " + sid, lambda: f.card(g), 15)
    r.until("the run of %s on disk" % sid, lambda: len(x.files(r).runs(sid)) > had, 20)
    r.rest(1.5)
    g.run("call %s %s.CloseResults" % (e2e.PLUGIN, g.mod("runresults")), "tab close")
    return out


# --- its replay --------------------------------------------------------------------------------------------------


def at(out, name, off=0.0):
    """The run's time of the moment; None when it never came, and its cue is left out."""
    m = out["at"].get(name)
    return None if m is None or m["t"] is None else max(0.0, m["t"] + off)


def till(r, t):
    """Waits until the replay has come to the run's time `t`, None for its end."""
    s, x = side(r), lib(r)
    end = None
    while True:
        b = r.g.run(*["get %s.%s" % (s.runner(r), f) for f in ("_camOn", "_clock.T", "_clock.Duration", "_clock.Speed", "_clock.Paused")])
        on, (now, whole, speed), paused = s.value(b[0]) == "True", [s.number(v) for v in b[1:4]], s.value(b[4]) == "True"
        if not on or None in (now, whole, speed):
            r.stop("the replay ended early")
        left = (whole if t is None else min(t, whole)) - now
        if left <= 0.05:
            return
        if paused:
            r.stop("the replay stands at %.1f s of %.1f" % (now, whole))
        end = end or r.now() + 30 + left / max(speed, 0.1)
        if r.now() > end:
            r.stop("the replay does not come to %.1f s" % (whole if t is None else t))
        r.rest(min(0.5, left / max(speed, 0.1)))


def cam(r, *lines):
    """Calls and sets of the replay's own module: ("call X", "set Y 1")."""
    go(r, *[l if l.startswith("wait") else l.split(" ", 1)[0] + " " + side(r).runner(r) + "." + l.split(" ", 1)[1] for l in lines])


def back_to(r, t):
    """Plays on from the run's time `t`: at its end a replay stands, and a jump alone leaves it standing."""
    cam(r, "set _clock.T %.2f" % t, "set _camSnap true", "set _clock.Paused false")


def speed(r, index):
    cam(r, "set _clock.SpeedIndex %d" % index)


def third(r, out=2):
    """The wheel turned back out of first person, `out` notches farther."""
    cam(r, "call SetCameraWord 0")
    if lib(r).get(r, "_camView") != "ThirdPerson":
        cam(r, "call _orbit.Wheel -2", "call SetCameraWord 0")
    cam(r, *["call _orbit.Wheel -1"] * out)


def eyes(r):
    cam(r, "call _orbit.Forget", "call SetCameraWord 0")


def smooth(r, lines):
    """Calls one after the other at about 60 a second, whatever the frame rate: the bridge plays one line a frame."""
    if r.pad is None:
        t = [side(r).number(b) for b in r.g.run("get static:UnityEngine.Time frameCount", "wait 1", "get static:UnityEngine.Time frameCount")[::2]]
        r.pad = max(0, min(3, round((t[1] - t[0]) / 60.0) - 1)) if None not in t else 0
    cam(r, *[l for line in lines for l in [line] + ["wait 0"] * r.pad])


def round_him(r, degrees=360, step=3):
    """The view turned round the runner, a little each frame."""
    smooth(r, ["call _orbit.Turn %d 0" % step] * (degrees // step))


def replay(r, sid, *cues, hint="THE REPLAY, through the runner's eyes. Compare it with the run you just saw."):
    """WATCH as the typed line starts it, `cues` = (time of the run or None, what to do or say), then out of it as ESC does."""
    x = lib(r)
    r.caption(hint, 6)
    x.watch(r, sid)
    speed(r, NORMAL)
    for t, do in sorted([c for c in cues if c[0] is not None], key=lambda c: c[0]):
        till(r, t)
        if callable(do):
            do(r)
        else:
            r.caption(do, 6)
    till(r, None)
    r.rest(1.5)
    out_of(r)


def out_of(r):
    x = lib(r)
    cam(r, 'call EndReplayCamera "Esc"', "wait 1.5")
    r.until("the end of the replay", lambda: not x.on(r), 10)


# --- the parts ----------------------------------------------------------------------------------------------------


def opening(r, again=False):
    """The first run: a walk, a look round, a jump, two swings, a sprint into the end. Made once a play."""
    x, s = lib(r), side(r)
    if not again and x.files(r).runs(OPENING) and x.files(r).in_list(r, OPENING):
        return
    x.calm(r)
    go(r, s.add(s.AXE), s.equip(s.AXE), "wait 1.5")
    film(r, OPENING,
         keys("axis Vertical 1 1.5", "wait 1.6"),
         say("Walking, looking round, a jump, two swings of the axe"),
         keys('axis "Mouse X" 0.6 0.7', "wait 0.8", 'axis "Mouse X" -0.6 0.7', "wait 0.9", "press Jump", "wait 1.2", "press Fire1", "wait 1.3", "press Fire1", "wait 1.3"),
         say("A sprint into the end of the run"),
         end=FAR_END, on_foot=True)


def start(r):
    opening(r, again=True)
    p = r.shared("practice_page")

    def page():
        r.caption("Every finished run is kept on the spot's TIMES page. Pick one and press WATCH.", 7)
        p.show(r, OPENING, p.TIMES)
        p.call(r, "PickAttempt", p.handle(r, "_timesAttempts[0]"))
        r.rest(5)
    r.trying("the TIMES page", page)
    r.g.run("tab close", "wait 0.3")
    r.caption("Or type it: / then  watch <spot>", 5)
    x = lib(r)
    here = x.here(r)
    replay(r, OPENING, (0.5, "THE REPLAY, through the runner's eyes: their arms, their axe, their moves, their sounds"),
           (5, "Your own body stands still and unseen meanwhile, and nothing can hurt you"), hint="The replay loads ...")
    print("he stood at %s before the replay, at %s after it" % (here, x.here(r)))
    r.caption("ESC leaves it: you stand where you stood before, and play on", 5)
    go(r, "axis Vertical -1 1", "wait 2.5")


def bar(r):
    """The bar at the foot: what its keys call is called here, no key is pressed."""
    opening(r)
    for name, on in (("_barAutoHideCfg", "false"), ("_replaySplitsCfg", "false"), ("_replayInputsCfg", "false"), ("_replayActionsCfg", "false")):
        r.trying(name, lambda: r.set("practicerun", name + ".Value", on))

    def key(what, *lines, hold=3.5):
        r.caption(what, hold + 1)
        r.rest(1.5)
        cam(r, *lines)
        r.rest(hold)

    def controls(r):
        key("SPACE: pause. The whole world stands still, not only the runner", "call _clock.TogglePause")
        key("RIGHT and LEFT: 5 seconds on or back", "call BarStep 5", "wait 1.2", "call BarStep -5", "wait 1.2", "call BarStep 5", hold=2)
        key("SHIFT with them: 1 second", "call BarStep -1", "wait 0.8", "call BarStep -1", "wait 0.8", "call BarStep 1", hold=2)
        key(", and . : a single frame", *["call _clock.Seek 0.0333", "wait 0.35"] * 8, hold=1.5)
        back_to(r, 0)
        key("DOWN: slower, here a quarter of the speed. It goes down to a tenth", "call _clock.Slower", "call _clock.Slower", hold=6)
        back_to(r, 0)
        key("UP: faster, here double speed", *["call _clock.Faster"] * 3, hold=3)
        speed(r, NORMAL)
        back_to(r, 0)
        key("1: the SPLITS beside it", "call ToggleShow 0")
        back_to(r, 0)
        key("2: INPUTS, the keys the runner pressed", "call ToggleShow 1", hold=5)
        back_to(r, 0)
        key("3: ACTIONS, what happened when. This short run has none: the bag shows them later", "call ToggleShow 2", hold=3)
        back_to(r, 0)
        key("RIGHT CLICK frees the cursor: then drag the bar to any moment", "call ToggleCursor", hold=1)
        for _ in range(4):      # as a drag moves it
            smooth(r, ["call _clock.Seek 0.06"] * 40 + ["call _clock.Seek -0.09"] * 25)
        cam(r, "call ToggleCursor")
        back_to(r, 0)
        r.caption("Left alone, the bar hides itself after some seconds", 5)
        cam(r, "set _barAutoHideCfg.Value true")
    replay(r, OPENING, (1.5, controls), hint="THE BAR at the foot of a replay, key by key")


def views(r):
    f = lib(r).first(r)
    opening(r)

    def wheel(r):
        r.caption("The mouse wheel: out of the runner's eyes into third person", 6)
        third(r, 0)
        r.rest(1.5)
        for _ in range(4):
            cam(r, "call _orbit.Wheel -1", "wait 0.25")
        speed(r, QUARTER)
        r.caption("The mouse turns the view round the runner. It never turns by itself", 7)
        round_him(r)
        r.caption("The wheel the other way: back into the runner's eyes", 5)
        for _ in range(7):
            cam(r, "call _orbit.Wheel 1", "wait 0.2")
        eyes(r)
        speed(r, NORMAL)

    def fly(r):
        r.caption("V: FREE CAM. Fly anywhere with W A S D and the mouse", 7)
        # three flights, (metres west of the start, above the ground, south of the runner's way; minus is north) from and to
        for one, two, yaw in (((2, 2, -6), (20, 5, -8), 180), ((24, 14, -12), (6, 9, -10), 180), ((26, 2, -4), (30, 3, 4), 60)):
            back_to(r, 0)
            cam(r, "call SetCameraWord 1")
            lines = []
            for i in range(150):
                west, up, south = (a + (b - a) * i / 149.0 for a, b in zip(one, two))
                pitch = math.degrees(math.atan2(up - 1, 10))
                lines.append('call _replayCam.Place "%.2f,%.2f,%.2f" %.1f %d' % (f.X - west, f.Y + up, f.Z - south, pitch, yaw))
            smooth(r, lines)
            r.rest(1)
    replay(r, OPENING, (0.8, wheel), (9, fly), hint="THE VIEWS: the same run seen from anywhere")


def body(r):
    b, s = r.shared("27_body_hands"), side(r)
    skin = "call player CoopPlayerVariations.UpdateSkinVariation false true false false"

    def stands_clean(r, out):
        if out.get("clothes") and tuple(b.clothes(r)) == b.BATHROBE:
            b.dress(r, out["clothes"])
    out = film(r, "e2e-show-body",
               say("What the runner holds: the axe, then a lighter"), mark("hands"), keys("press Fire1", "wait 1.4", "press Fire1", "wait 1.4", "press Lighter 5", "wait 3.5"),
               say("What the runner looks like: mud, washed off, blood, armour, a bathrobe"), mark("mud"), keys(skin, "wait 2.5"),
               mark("washed"), keys("call %s Stats.GotCleanReal" % ME, "wait 1.5"),      # blood does not show on mud
               mark("blood"), keys("call %s Stats.GotBloody" % ME, "wait 2"),
               mark("armour"), keys(*["call %s Stats.AddArmorVisible LizardSkin" % ME] * 3 + ["wait 2"]),
               mark("robe"), trying("the bathrobe", b.robe), keys("wait 3"),
               state={"hands": True})
    r.trying("his own clothes back on", lambda: stands_clean(r, out))
    go(r, *s.STASH)

    def outside(r):
        r.caption("From outside: the mud, washed off, the blood, the armour, the bathrobe, each at its moment", 8)
        third(r, 1)
        round_him(r, 160)
    replay(r, "e2e-show-body", (0.5, "The same axe, the same swings, the lighter and its light"), (at(out, "mud", -1.2), outside))


# --- the runner's pointer: in the bag, the book and the pause menu ---


CRAFTED = 87             # the crafted axe: the mat makes none for somebody who has one
ARROW = "static:TheForest.UI.VirtualCursor Instance._position"   # the arrow over the bag and the book, y from the bottom


def pace(r):
    """Idle frames after each line that make about 60 lines a second, in the view that is up (the bag is held at 60)."""
    t = [side(r).number(b) for b in r.g.run("get static:UnityEngine.Time frameCount", "wait 0.5", "get static:UnityEngine.Time frameCount")[::2]]
    return max(0, min(5, round((t[1] - t[0]) / 30.0) - 1)) if None not in t else 0


def glide(r, spot, seconds=1.1, pad=None):
    """The arrow taken there as a hand would: slow, fast, slow."""
    a = [side(r).number(b) for b in r.g.run("get %s.x" % ARROW, "get %s.y" % ARROW)]
    if None in a:
        r.stop("the arrow's place can't be read")
    pad = pace(r) if pad is None else pad
    n, lines = max(2, int(seconds * 30)), []
    for i in range(1, n + 1):
        k = (1 - math.cos(math.pi * i / n)) / 2
        for axis, was, to in zip("xy", a, spot):
            lines += ["set %s.%s %.1f" % (ARROW, axis, was + (to - was) * k)] + ["wait 0"] * pad
    go(r, *lines)


def triple(b):
    """The three numbers of a bridge answer, None without them."""
    m = None if b.error else re.search(r"\((-?[\d.eE+-]+), (-?[\d.eE+-]+), (-?[\d.eE+-]+)\)", "\n".join(b.lines))
    return tuple(float(v) for v in m.groups()) if m else None


def seen_at(r, camera, places):
    """Where things of the world stand on the screen of `camera` ("<target> <path to it>."): (x, y from the bottom), None off it."""
    known = [p for p in places if p]
    w, h = (side(r).number(b) for b in r.g.run("get static:UnityEngine.Screen width", "get static:UnityEngine.Screen height"))
    got = r.g.run(*['call %sWorldToScreenPoint "%.4f,%.4f,%.4f"' % ((camera,) + p) for p in known], errors_ok=True) if known else []
    on = dict(zip(known, map(triple, got)))
    fits = lambda s: s and s[2] > 0 and w and h and 0 < s[0] < w - 20 and 20 < s[1] < h
    return [on[p][:2] if p and fits(on.get(p)) else None for p in places]


def bag_places(r, items):
    """{item: where the arrow finds it over the open bag, "cog": the mat's cog}: looked up once, before the run."""
    m, s, g = r.shared("28_screen_menus"), side(r), r.g
    g.run(*m.packed(r), s.add(s.ROPE, 2), "wait 0.3")
    m.bag_open(r, None)
    try:
        g.run("wait 0.8")
        here = [h for h, _ in s.nearest(r, "InventoryItemView", 5000, most=400)]
        kinds = g.run(*[q for h in here for q in ("get %s InventoryItemView._itemId" % h, "get %s InventoryItemView._isCraft" % h)], errors_ok=True) if here else []
        found = {}
        for item in items:
            ours = [h for k, h in enumerate(here) if s.value(kinds[2 * k]) == str(item) and s.value(kinds[2 * k + 1]) != "True"][:3]
            mids = [triple(b) for b in g.run(*["get %s InventoryItemView._renderers[0]._renderer.bounds.center" % h for h in ours], errors_ok=True)] if ours else []
            for spot in [p for p in seen_at(r, ME + " InventoryCam.", mids) if p]:
                near = [(0, 0)] + [(a * n, b * n) for n in (12, 30) for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))]
                hit = next((d for d in near if m.pointed(r, spot[0] + d[0], spot[1] + d[1], 0.1) == (str(item), False)), None)
                if hit:
                    found[item] = (spot[0] + hit[0], spot[1] + hit[1])
                    break
            else:
                print("no place for the arrow over the bag's %s" % s.NAMES.get(item, item))
        if not found:
            r.stop("the arrow finds none of the things in the bag")
        found["cog"] = seen_at(r, ME + " InventoryCam.", [triple(g.run("get %s Inventory._craftingCog.transform.position" % ME, errors_ok=True)[0])])[0]
        return found
    finally:
        m.bag_shut(r, None)


def bag(r):
    m, c, s = r.shared("28_screen_menus"), r.shared("02_clean_run"), side(r)
    s.named(r, s.STICK, s.ROCK, s.ROPE, s.CLOTH, s.MEAT)
    lib(r).calm(r)
    r.caption("Getting the bag ready for the next run ...", 8)
    spots = {}
    r.trying("where things lie in the bag", lambda: spots.update(bag_places(r, (s.MEAT, s.CLOTH, s.STICK, s.ROCK, s.ROPE))))

    def cards(r, out):
        pad = pace(r)
        for item in (s.MEAT, s.CLOTH):
            if item in spots:
                glide(r, spots[item], pad=pad)
                r.g.run("wait 1.6")      # its card comes 0.2 s after the arrow

    def made(r, out):
        pad = pace(r)
        for item in c.CRAFTED_AXE:
            if item in spots:
                glide(r, spots[item], pad=pad)
                r.g.run("wait 0.9", "press Combine", "wait 0.7")
        if spots.get("cog"):
            glide(r, spots["cog"], pad=pad)
            r.g.run("wait 0.8")
        cog = "%s Inventory._craftingCog." % ME
        go(r, "call %sCheckForValidRecipe" % cog)
        if r.g.get(ME, "Inventory._craftingCog.CanCraft") == "True":
            r.g.run("call %sDoCraft" % cog, "wait 0.8")
        else:
            print("the mat was not filled with the arrow: laid out by calls")
            c.craft(r, c.CRAFTED_AXE)
    out = film(r, "e2e-show-bag",
               say("The runner's bag: the arrow goes from thing to thing, each lights up and shows its card"), mark("bag"), m.bag_open, keys("wait 1"), trying("the cards in the bag", cards),
               say("A stick, a rock and a rope go on the mat, then the cog: a crafted axe"), mark("mat"), trying("an axe made", made), keys("wait 2"), m.bag_shut, keys("wait 1.2"),
               state={"hands": True, "prepare": lambda r: m.packed(r) + [s.add(s.ROPE, 2), "call %s Inventory.RemoveItem %d 1 true false" % (ME, CRAFTED), "wait 0.3"]})
    r.trying("ACTIONS on", lambda: r.set("practicerun", "_replayActionsCfg.Value", "true"))
    r.trying("SPLITS on", lambda: r.set("practicerun", "_replaySplitsCfg.Value", "true"))
    replay(r, "e2e-show-bag", (at(out, "bag", -0.5), "The game's own bag with the RUNNER's things in it, not yours: their arrow, the thing it lights, its card"),
           (at(out, "mat"), "The mat fills as it did in the run. ACTIONS names the axe they made"))


def links(r):
    """The open book's links: [(handle, the page it leads to, where it is on the screen or None)]."""
    s = side(r)
    here = [h for h, _ in s.nearest(r, "SelectPageNumber", 5000, most=60)]
    b = r.g.run(*[q for h in here for q in ("get %s SelectPageNumber.MyPageNew.name" % h, "get %s Renderer.bounds.center" % h, "get %s Transform.position" % h)], errors_ok=True) if here else []
    spots = seen_at(r, ME + " MainCam.", [triple(b[3 * k + 1]) or triple(b[3 * k + 2]) for k in range(len(here))]) if here else []
    return [(h, s.value(b[3 * k]) if not b[3 * k].error else None, spots[k]) for k, h in enumerate(here)]


def book(r):
    been = []

    def page(r, out):
        """The arrow over one link, then on to another, which is clicked: a page not seen yet."""
        all_ = links(r)
        if not all_:
            r.stop("the open book shows no link")
        fresh = [l for l in all_ if l[1] not in been] or all_
        there = [l for l in fresh if l[2]] or fresh
        first, then = there[len(there) // 3], there[2 * len(there) // 3]
        if len(been) == 2:      # the third is the crafting page, the one with keys on it (T-2260)
            then = next((l for l in all_ if "CraftingIndex" in (l[1] or "")), then)
        pad = pace(r)
        for h, name, spot in ([first] if first is not then else []) + [then]:
            if spot:
                glide(r, spot, pad=pad)
            r.g.run("wait 0.7")
        been.append(then[1])
        r.g.run("call %s SelectPageNumber.OnClick" % then[0], "wait 1.6")
    turned = trying("a page of the book", page)
    out = film(r, "e2e-show-book",
               say("The survival book: the arrow goes over its links, four pages are turned"), mark("book"), keys("call %s Create.OpenBook" % ME, "wait 2.5"),
               turned, turned, mark("later"), turned, turned, keys("call %s Create.CloseTheBook false" % ME, "wait 2"),
               state={"hands": True})
    replay(r, "e2e-show-book", (at(out, "book", -0.5), "The runner's book comes up in their hands, on the page they had, with their arrow"),
           (at(out, "later"), "Each page turns at its moment, and at last the book goes away again"))


def menus(r):
    o, s = r.shared("41_game_options"), side(r)
    menu = {}

    def point(r, target, seconds=1.1):
        """The real pointer taken to a button of the game's menu: that menu knows no other. Without `alone` it stays where it is."""
        if not r.alone:
            return
        if "cam" not in menu:
            here = [h for h, _ in s.nearest(r, "UICamera", 1000000, "PauseMenu", most=30)]
            if not here:
                r.stop("the pause menu's camera is not found")
            menu["cam"] = here[0] + " Camera."
        spot = seen_at(r, menu["cam"], [triple(r.g.run('get "%s" Transform.position' % target, errors_ok=True)[0])])[0]
        if spot is None:
            r.stop("%s is not on the screen" % target.split("/")[-1])
        r.real("glide", 0, round(spot[0]), round(s.number(r.g.run("get static:UnityEngine.Screen height")[0]) - spot[1]), seconds)
        r.g.run("wait 0.6")

    def to(r, target):
        r.trying("the pointer on " + target.split("/")[-1], lambda: point(r, target))

    def opened(r, out):
        r.undo("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.8")
        r.g.run("press Esc", "wait 1.5")
        if not lib(r).paused_menu(r):
            r.stop("the pause menu did not open")
        options, now = o.PAUSE_MENU + "Panel - Main/Button - Options", "display"
        to(r, options)
        o.click(r, options, 1.5)
        for page in ("graphics", "display", "controls"):
            if now != "display" or page != "display":
                to(r, o.root(r) + o.ROOM + o.TABS[now][0] + "/" + o.TABS[page][1])
            o.turn(r, page)
            r.g.run("wait 1.2")
            now = page
        to(r, o.root(r) + o.PAGES + "Icons/Button - Back")
        o.shut(r)
    out = film(r, "e2e-show-menus",
               say("The pause menu, then OPTIONS and its pages, opened in the run"), mark("menu"), opened, keys("wait 1.5"),
               state={"hands": True})
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5")

    def outside(r):
        third(r, 1)
        r.caption("From outside there is no menu: it is the runner's own", 5)
        r.rest(2)
        eyes(r)
    replay(r, "e2e-show-menus", (at(out, "menu", -0.5), "The runner's pause menu with their pointer, the world blurred behind it, and the pages of OPTIONS they opened"),
           (at(out, "menu", 6), outside))


def hurt(r):
    r.undo("set static:BleedBehavior BloodAmount 0", "set %s Stats.FrostScript.coverage 0" % ME)
    out = film(r, "e2e-show-hurt",
               say("Hurt: red on the screen, then frost"), mark("hurt"), keys(*["set static:BleedBehavior BloodAmount 1", "wait 0.1"] * 25 + ["wait 1.5"]),
               mark("frost"), keys("set %s Stats.FrostScript.coverage 0.7" % ME, "wait 2.5", "set %s Stats.FrostScript.coverage 0" % ME, "wait 0.5"),
               state={"hands": True})
    replay(r, "e2e-show-hurt", (at(out, "hurt", -0.3), "The red on the runner's screen"), (at(out, "frost", -0.3), "Then the frost"))


def prompts(r):
    h, s = r.shared("29_used_heard"), side(r)
    place = h.hearth(r)
    out = film(r, "e2e-show-prompts", keys(*s.go_to(place, pitch=50), "wait 1.5"),
               say("Hold E to light the fire: let go too early first, then held to the end"), mark("early"), keys("hold Take 0.4", "wait 2"),
               mark("held"), keys("hold Take 1.8", "wait 5"), state={"hands": True})
    replay(r, "e2e-show-prompts", (at(out, "early", -0.8), "The key over the fire, its ring begun and dropped"), (at(out, "held"), "Held through: the fire burns from here on"))


def throws(r):
    h, s = r.shared("29_used_heard"), side(r)
    out = film(r, "e2e-show-throws", keys(*s.tilt(8)),       # a little down: what lands stays in the picture
               say("An arrow"), mark("arrow"), trying("the arrow", h.shoot),
               say("A slingshot's stone"), mark("stone"), trying("the stone", h.sling), say("A spear"), mark("spear"), trying("the spear", h.spear),
               say("A molotov"), mark("molotov"), trying("the molotov", h.molotov), keys("wait 1"), say("A flare"), mark("flare"), trying("the flare", h.flare),
               say("A bomb"), mark("bomb"), trying("the bomb", h.bomb), mark("lands"), keys("wait 6"), state={"hands": True})

    def blast(r):
        r.caption("The bomb once more, slowly and from outside", 6)
        third(r, 3)
        speed(r, HALF)
        back_to(r, at(out, "lands", -1))
    replay(r, "e2e-show-throws", (at(out, "arrow"), "Each flies and lands where it did in the run"), (at(out, "molotov"), "The molotov and the flare, each lit, then thrown; the molotov's fire burns where it broke, its pieces beside it"),
           (at(out, "bomb"), "The bomb goes off at the same moment"), (at(out, "lands", 4.8), blast))


def trees(r):
    n = r.shared("30_plants_trees")
    out = film(r, "e2e-show-trees", say("A bush cut down"), trying("a bush", n.cut_one("bush", "BushDamage", "", "BushDamage.Hit 5")),
               say("A tree: notched, then felled"), trying("a tree", n.fell), state={"hands": True})

    def again(r):
        r.caption("Back on the bar: the tree stands again, and falls again", 6)
        back_to(r, at(out, "tree-notched"))
        third(r, 5)
        speed(r, HALF)
    replay(r, "e2e-show-trees", (at(out, "bush-stands"), "The bush stands until its moment, then its pieces fly"),
           (at(out, "tree-stands"), "The tree stands whole again, though the run has felled it"),
           (at(out, "tree-down", 0.3), again))


def taking(r):
    n = r.shared("30_plants_trees")
    out = film(r, "e2e-show-taking", say("Mushrooms and berries, 180 m away from here"), n.take_all,
               say("A young tree, cut for its sticks"), trying("a sapling", n.cut_one("sapling", "CutBush2", "sapling", "CutBush2.Hit 8", places=(n.SAPLING,))), keys("wait 1"),
               state={"hands": True})
    replay(r, "e2e-show-taking", (0.8, "You stand 180 m away, yet it is all there: the world comes in round the runner"),
           (at(out, "take-0-stands"), "Each stands until the runner takes it, then it is gone"), (at(out, "sapling-stands"), "The young tree falls into its two sticks"))


def fight(r):
    w, s = r.shared("35_fights"), side(r)

    def swings(r, out):
        for _ in range(4):
            w.angry(r)
            go(r, "press Fire1", "wait 1.2")

    def killed(r, out):
        found = s.nearest(r, "EnemyHealth", 40)
        if found:
            out["at"]["killed"] = {"t": clock(r)}
            go(r, *s.before_it(found[0][1], 4, 5), "wait 0.6", "call %s EnemyHealth.Hit 5000" % found[0][0], "wait 3")
    out = film(r, "e2e-show-fight", say("Five kinds of enemies are called"), mark("called"), w.called, mark("fight"), swings,
               trying("a bloody one", w.bloody), swings, trying("one killed", killed), state={"hands": True})
    r.cheats(NoEnemies=True)
    came = [k for k, n in out.get("came", {}).items() if n > 0]
    print("came:", out.get("came"))
    if not came:
        r.stop("none of the enemies came")

    def outside(r):
        r.caption("From outside. They are copies: they can't see you or hurt you", 6)
        third(r, 4)

    def slow(r):
        r.caption("The kill, slowly: the body falls and lies as it did", 6)
        speed(r, HALF)
    half = None if at(out, "fight") is None else (at(out, "fight") + out["ends"]) / 2
    replay(r, "e2e-show-fight", (at(out, "called", 1), "Every enemy at its place, in its moves, bloody once it was hit"), (half, outside), (at(out, "killed"), slow))


def burning(r):
    n, s = r.shared("34_burning"), side(r)

    def bush(r, out):
        n.first_bush(r, out)
        r.g.run("wait 6")

    def cannibal(r, out):
        r.cheats(GodMode=True, NoEnemies=False)
        n.cannibal(r, out)
    out = film(r, "e2e-show-burning", say("A bush set on fire"), trying("a bush on fire", bush), say("A cannibal set on fire"), trying("a burning cannibal", cannibal), state={"hands": True})
    r.cheats(NoEnemies=True)
    replay(r, "e2e-show-burning", (at(out, "green"), "The bush is green, burns, turns dark"),
           (at(out, "enemy-lit"), "The flames go with the cannibal, and with its body when it falls"))


def beside(r, kind, back, up, pitch, word=""):
    """An act: twice, some seconds each, `back` metres east of the nearest one, his feet `up` above it, held there: the water
    would lift him to its surface, where all is a blur."""
    s, hold = side(r), "set player Rigidbody.isKinematic "
    r.undo(hold + "false")

    def act(r, out):
        try:
            for _ in range(2):
                found = s.nearest(r, kind, 200, word)
                if not found:
                    r.stop("none is near")
                x, y, z = found[0][1]
                go(r, hold + "true", *s.go_to((x + back, y + up, z), 270, pitch), "wait 3.5")
        finally:
            go(r, hold + "false")      # or the rest of the run plays frozen
    return act


def animals(r):
    s, w = side(r), r.shared("39_water_birds_rides")

    def game(r, out):
        found = s.nearest(r, "animalHealth", 90)
        if not found:
            r.stop("no animal within 90 m")
            return
        h, where = found[0]
        go(r, *s.before_it(where, 4, 20), "wait 1.5")
        mark("animal")(r, out)
        go(r, "call %s animalHealth.Hit 500" % h, "wait 4")
    def bird(r, out):
        """Three times 3 m from the nearest one, as round 98 found them; it flies off, so each look is short."""
        for i in (1, 2, 3):
            r.shared("98_birds_seen").at("lb_Bird", "", 3)(r, out, ["bird-%d" % i])
            r.g.run("wait 1.7")
        if not any(n.startswith("bird-") for n in out["at"]):
            r.stop("no bird is near")
    out = film(r, "e2e-show-animals", say("An animal, hunted"), trying("an animal", game),
               say("Birds"), mark("birds"), w.at_place(WOOD, "birds", looks=1, gap=4, pitch=-10), trying("a bird from near", bird),
               say("Geese at the lake"), mark("geese"), w.at_place(w.GEESE, "geese", looks=1, gap=1, pitch=0),
               trying("the geese", beside(r, "newGooseAi", 5, -0.7, 8)), state={"hands": True})
    replay(r, "e2e-show-animals", (at(out, "animal", -1), "The animal in its moves, killed at its moment"), (at(out, "birds"), "The birds of the run, not yours: your own are hidden"),
           (at(out, "geese"), "The geese where they swam"))


def water(r):
    s, w = side(r), r.shared("39_water_birds_rides")
    pond = (w.POND[0], w.POND[1] + 1.5, w.POND[2])
    out = film(r, "e2e-show-water", say("Fish in the pond"), mark("pond"), w.at_place(pond, "pond", looks=1, gap=1, pitch=40), trying("the fish", beside(r, "Fish", 3, 0.4, 35)),
               say("Sharks"), mark("sharks"), w.at_place(w.SHARK, "sea", looks=1, gap=2, pitch=5), trying("the sharks", beside(r, "Fish", 5, -1.5, 0, "shark")),
               say("Under water"), mark("under"), keys(*DEEP, "wait 3"), state={"hands": True})
    replay(r, "e2e-show-water", (at(out, "pond"), "The same fish"), (at(out, "sharks"), "The sharks, where they swam"), (at(out, "under"), "The look under water, and the air left"))


def building(r):
    b, u = built(r), r.shared("36_building_run")
    b.clean(r)

    def gate(r, out):
        u.up("WallDefensiveGate", FAR)(r, out)
        u.turn(FAR, "gate-open", False)(r, out)
        u.turn(FAR, "gate-shut", True)(r, out)
    out = film(r, "e2e-show-building", say("A shelter, a wall with a door, stairs: each put up in the run"), u.up("LeafShelter", WEST), u.up("WallDoorway", EAST), u.up("Stairs", (636.0, -729.0)),
               say("A gate, opened and shut"), trying("the gate", gate), state={"hands": True})
    print("not put up:", {k: v for k, v in out.get("wrong", {}).items() if v})
    replay(r, "e2e-show-building", (1, "The ground is empty again: each building comes at its moment"),
           (at(out, "WallDefensiveGate-empty"), "The gate turns, every log with its leaf"))


def hang(at, items, most=2):
    """An act: things put on the weapon rack's slots by the game's own key, as the testers did it (tasks/notes/pc-2026-12-23e-tester2/kr.py);
    then a close look from the side they were hung from. BuildProbe.Use can't fill this rack: a hung thing is a copy the game makes."""
    def act(r, out):
        b, s, hung, front = built(r), side(r), 0, -1
        places = [b.place(r, i) for i in items]
        if None in places:
            r.stop("the game does not say where the things to hang stand in its item list")
        for h, p in b.of(r, "WeaponRackSlot", *at)[:6]:
            for way in (front, -front):
                said = r.g.run(b.ALL.probe("Stand", p[0], p[2] + 0.9 * way, 0 if way < 0 else 180), "wait 0.4", "set %s WeaponRackSlot._currentAddItem %d" % (h, places[hung]),
                               "wait 0.15", "press Craft", "wait 0.7", "get %s WeaponRackSlot._storedItemId" % h, errors_ok=True)[-1]
                if s.value(said) == str(items[hung]):
                    hung, front = hung + 1, way
                    break
            if hung == most:
                break
        if not hung:
            r.stop("nothing hangs on it")
        print("%d thing(s) hang on the weapon rack" % hung)
        out["at"]["hung"] = out["at"]["rack"]
        go(r, b.ALL.probe("Stand", at[0], at[1] + 1.8 * front, 0 if front < 0 else 180), *s.tilt(25), "wait 3")
    return act


def dry(at):
    """An act: food hung on the drying rack by the game's own key, then a close look."""
    def act(r, out):
        b, before = built(r), None
        for way in (-1, 1):
            before = len(b.of(r, "Cook", *at))
            go(r, b.ALL.probe("Stand", at[0], at[1] + 1.4 * way, 0 if way < 0 else 180), "wait 0.6", "press Craft", "wait 0.8", "press Craft", "wait 0.8")
            if len(b.of(r, "Cook", *at)) > before:
                out["at"]["food"] = out["at"]["dry"]
                return go(r, *side(r).tilt(15), "wait 3")
        call = b.hung_by_call(r, at)       # its key hung nothing for tester-2 (2026-12-30): the game's own method then
        if call:
            print("the drying rack: its key hung nothing, the game's own call does it")
            go(r, call, "wait 0.8")
        if not call or len(b.of(r, "Cook", *at)) <= before:
            r.stop("nothing hangs on it")
        out["at"]["food"] = out["at"]["dry"]
        go(r, *side(r).tilt(15), "wait 3")
    return act


FOOD = (123, 44, 114)       # what the testers carried as the rack took a piece; 123 is raw meat


def filling(r):
    b, u, s = built(r), r.shared("36_building_run"), side(r)
    bow = r.shared("29_used_heard").BOW
    b.clean(r)
    out = film(r, "e2e-show-filling", say("A weapon rack is built, a bow and an axe are hung on it"), u.up("WeaponRack", WEST), mark("rack"), trying("the weapon rack", hang(WEST, (bow, b.CRAFTED_AXE))),
               say("A drying rack, and food on it"), u.up("DryingRackLite", EAST), mark("dry"), trying("the drying rack", dry(EAST)),
               state={"hands": True, "prepare": lambda r: [s.add(bow), s.add(b.CRAFTED_AXE)] + [s.add(i, 3) for i in FOOD] + ["wait 0.5"]})
    replay(r, "e2e-show-filling", (1, "The ground is empty, then the rack comes up"), (at(out, "hung"), "What was hung hangs there from its moment on"),
           (at(out, "food"), "The drying rack fills as it did in the run, with the game's own icons"))


def breaking(r):
    b, s = built(r), side(r)
    b.clean(r)
    fire, trap, cabin = (640.0, -702.0), EAST, FAR

    def ready(r):
        b.must(r, "Fire", *fire)
        b.light(r, *fire)
        b.must(r, "TrapDeadfall", *trap, back=8)
        b.must(r, "LeafShelter", *cabin, back=8)      # a log cabin can't be aimed: it stays a blueprint
        f = lib(r).first(r)
        return ["tp %.2f %.2f %.2f 270" % (f.X, f.Y + 0.2, f.Z), "wait 1"]
    out = film(r, "e2e-show-breaking",
               say("A burning fire, broken"), keys(*b.look_at(*fire)), mark("fire"), lambda r, out: b.smash(r, *fire), keys("wait 4"),
               say("A deadfall trap, sprung"), keys(*b.look_at(*trap, back=4)), mark("trap"), lambda r, out: b.call(r, "trapTrigger", *trap, "SprungTrap", within=9), keys("wait 3"),
               say("A leaf shelter, torn down"), keys(*b.look_at(*cabin, back=7), "wait 1"), mark("cabin"), lambda r, out: b.smash(r, *cabin, within=9), keys("wait 6"),
               state={"hands": True, "prepare": ready})

    def slow(r):
        r.caption("Once more, slowly: every piece is its own", 6)
        back_to(r, at(out, "cabin"))
        speed(r, QUARTER)
        r.rest(8)
        speed(r, NORMAL)
    replay(r, "e2e-show-breaking", (0.8, "All three stand whole again"), (at(out, "fire"), "The flames and the light go with the fire"), (at(out, "trap"), "The trap falls"),
           (at(out, "cabin", -0.5), "The shelter comes down"), (at(out, "cabin", 3), slow))


def rides(r):
    """The game's own grab of each, as round 39's step 3 has it."""
    b, s, f = built(r), side(r), lib(r).first(r)
    b.clean(r)

    def ready(r):
        b.must(r, "LogSled", *FAR, back=8)
        b.must(r, "HangGlider", *EAST, back=8)
        return ["tp %.2f %.2f %.2f 270" % (f.X, f.Y + 0.2, f.Z), "wait 1"]

    def sled(r, out):
        found = b.of(r, "activateSledPush", *FAR, 9)
        if not found:
            r.stop("no sled stands there")
            return
        where = found[0][1]
        go(r, b.ALL.probe("Stand", where[0], where[2] - 1.5, 0), "wait 1", "call %s activateSledPush.enableSled" % found[0][0], "wait 2", "axis Vertical 1 4", "wait 4.5", "press Take", "wait 1.5", "axis Vertical -1 1.5", "wait 2")

    def glider(r, out):
        if not b.call(r, "activateHangGlider", *EAST, "SendPickupGlider", within=9):
            r.stop("the glider was not taken")
        go(r, "wait 1.5", "tp 660 %.1f -730 270" % (f.Y + 45), "wait 5")
        go(r, "press Drop", "wait 2.5")
    out = film(r, "e2e-show-rides", say("A log sled, pushed and left"), mark("sled"), trying("the sled", sled), say("A hang glider"), mark("glider"), trying("the glider", glider),
               state={"hands": True, "prepare": ready})
    replay(r, "e2e-show-rides", (at(out, "sled"), "The sled goes with the runner and stays where they left it"), (at(out, "sled", 3), lambda r: third(r, 3)),
           (at(out, "glider"), "The glider over the runner in the air"), (at(out, "glider", 0.5), lambda r: third(r, 4)))


def raft(r):
    """Round 38's raft, without its readings."""
    b, s = built(r), side(r)
    b.clean(r)

    def handle(r):
        found = s.nearest(r, "RaftPush", 60)
        return found[0][0] if found else None

    def rowed(r, out):
        go(r, "tp %.0f %.0f %.0f 0" % SEA, "wait 1.2", b.ALL.probe("Make", "Raft"), "wait 0.5", b.ALL.probe("Place"), "wait 0.3", b.ALL.probe("Build", SEA[0], SEA[2], 24), "wait 2")
        h = handle(r)
        if not h:
            r.stop("no raft floats there")
            return
        m = s.PLACE.search("\n".join(r.g.run("get %s RaftPush._driverPos.position" % h, errors_ok=True)[0].lines))
        if m:
            go(r, "tp %s %.2f %s 0" % (m.group(1), float(m.group(2)) + 1.6, m.group(3)), "wait 1.5")
        mark("rows")(r, out)
        go(r, "call %s RaftPush.GrabEnter" % h, "press Take 3", "wait 1.5", "axis Horizontal 1 1.2", "hold Fire1 8", "wait 8.5", "press Take 3", "wait 1.2")
    out = film(r, "e2e-show-raft", say("A raft, built and rowed"), rowed, state={"hands": True})
    replay(r, "e2e-show-raft", (0.8, "The raft goes with the runner on the water"), (at(out, "rows", 3), lambda r: third(r, 5)))


def sky(r):
    """The rain is thin streaks that can hardly be seen by a bright day: a low sun, a grey sky, the view up at it. `TurnOn` brings
    no clouds of its own, and `AllOff` leaves the weather's state at Raining (docs/game-notes.md *Weather*)."""
    s, f = side(r), lib(r).first(r)
    day = "set %s Instance.TimeOfDay %%d" % s.ATMOSPHERE
    grey = lambda v: ["set %s.CloudOvercast%sValue %s" % (WEATHER, w, v) for w in ("Current", "Target")] + ["call %s.CloudOvercastMat.SetFloat OvercastAmount %s" % (WEATHER, v)]
    dry = ("call %s.AllOff" % WEATHER, "set %s.Raining false" % WEATHER)
    r.undo(*dry, *grey(0.1))

    def up(r, out):
        go(r, "tp %.2f %.2f %.2f 60" % (f.X, f.Y + 0.2, f.Z), *s.tilt(-20), "wait 0.5")
    out = film(r, "e2e-show-sky", say("Heavy rain out of a grey sky: thin streaks, seen best against the clouds", 8), up, mark("rain"), keys(*grey(1), "call %s.TurnOn Heavy" % WEATHER, "wait 8", *dry, *grey(0.1), "wait 2"),
               say("Dusk, then night, with the lighter"), mark("dusk"), keys(*s.tilt(0), day % 85, "wait 3", day % 100, "press Lighter 5", "wait 5"), state={"hands": True}, day=80)
    go(r, day % 30, "wait 0.5")
    replay(r, "e2e-show-sky", (0.3, "It is morning in your world now. The replay has the run's hour, its light and its clouds"), (at(out, "rain", 2), "Its rain, streak by streak against the clouds"),
           (at(out, "dusk"), "Its night, and the lighter's light"))
    r.caption("Your own morning is back", 4)
    r.rest(3)


def cave(r):
    d = r.shared("14_cave_doors")

    def into(r, out):
        d.walk_in(r)
        mark("door")(r, out)
        d.through(r)
        mark("inside")(r, out)
        go(r, "press Lighter 5", "wait 3")

    def back(r, out):
        go(r, "axis Vertical -1 1.2", "wait 1.4", "press Take", "wait 0.6")
        d.through(r, inside=False)
        mark("outside")(r, out)
        r.g.run("wait 1.5")
    out = film(r, "e2e-show-cave", say("Into a cave and out again", 8), into, back, state={"hands": True})
    replay(r, "e2e-show-cave", (at(out, "door", -1), "The door, the squeeze through it, the dark: the cave loads as in the run"), (at(out, "outside"), "And the daylight again"))


def sleep(r):
    s = side(r)
    out = film(r, "e2e-show-sleep", say("A night's sleep"), keys("wait 1.5"), mark("sleep"), keys("call player PlayerStats.GoToSleep", "wait 3"), keys("wait 8"), keys("wait 4"), state={"hands": True}, day=100)
    go(r, "set %s Instance.TimeOfDay 30" % s.ATMOSPHERE, "wait 0.5")
    replay(r, "e2e-show-sleep", (at(out, "sleep"), "The screen goes black, then it is the run's next morning"))


def ghost(r):
    """The recordings' other use: the best run beside the one going. The ghost is not drawn within about 6 m of the camera
    (GhostBody.NearWhole) and stands for some seconds after its first steps: the runner backs off and lets it go ahead."""
    f, g, s = lib(r).first(r), r.g, side(r)
    opening(r)
    r.option("features.Views", "on")
    for field, value in (("_ghostCfg.Value", "true"), ("_showLines", "true"), ("_lineBehindCfg.Value", "Through")):    # _showLines: the setting beside it is read at the game's start alone
        r.set("practicerun", field, value)
    lib(r).calm(r)
    clear(r)
    r.caption("The same recordings while you run: your best run goes ahead of you as a ghost, with its line on the ground", 8)
    g.run("release all", "tab close", "select " + OPENING, "restart " + OPENING, timeout=300)
    r.until("the wait for the first move", lambda: f.holding(g), 60)
    r.rest(1.5)
    go(r, "axis Vertical 1 0.3", "wait 0.4", "axis Vertical -1 1.4", "wait 1.6")
    seen = 0
    for _ in range(6):      # it looks round, jumps and swings its axe, then sprints off
        r.rest(1)
        figure, near, wire = (s.value(b) == "True" for b in g.run(*["get %s.%s" % (s.runner(r), n) for n in ("_figureShown", "_figureNear", "_lines.HasGhost")], errors_ok=True))
        seen += wire or figure and not near      # one too near to be drawn counts as shown to the overlay
    print("the ghost was drawn at %d of 6 looks" % seen)
    go(r, "hold Run 3", "axis Vertical 1 3")
    r.rest(3)
    if not seen:
        r.stop("the overlay draws no ghost")
    r.caption("That was everything.", 8)
    r.rest(6)


# id, what the caption's headline says, minutes with its getting ready and its replay (the rehearsal's times; fight, sleep and ghost are counted by the stand-in of scripts/tests/test_replay_showcase.py), function
PARTS = [
    ("start", "HOW A REPLAY STARTS AND ENDS", 1.0, start),
    ("bar", "THE BAR AND ITS KEYS", 1.6, bar),
    ("views", "THE VIEWS", 0.8, views),
    ("body", "HANDS, BODY, CLOTHES", 1.2, body),
    ("bag", "BAG AND CRAFTING", 2.1, bag),
    ("book", "THE SURVIVAL BOOK", 2.1, book),
    ("menus", "PAUSE MENU AND OPTIONS", 1.9, menus),
    ("hurt", "HURT AND FROST", 0.8, hurt),
    ("prompts", "KEY PROMPTS AND A FIRE", 1.1, prompts),
    ("throws", "ARROW, SPEAR, MOLOTOV, FLARE, BOMB", 2.1, throws),
    ("trees", "A BUSH AND A TREE", 1.4, trees),
    ("taking", "THINGS TAKEN FAR AWAY", 1.4, taking),
    ("fight", "ENEMIES", 2.4, fight),
    ("burning", "FIRE ON PLANTS AND ENEMIES", 1.7, burning),
    ("animals", "ANIMALS AND BIRDS", 1.4, animals),
    ("water", "FISH, SHARKS, UNDER WATER", 1.5, water),
    ("building", "BUILDING", 2.4, building),
    ("filling", "RACKS FILLED", 1.8, filling),
    ("breaking", "FIRE, TRAP AND SHELTER BROKEN", 1.9, breaking),
    ("rides", "SLED AND GLIDER", 1.6, rides),
    ("raft", "A RAFT", 1.2, raft),
    ("sky", "RAIN AND NIGHT", 1.2, sky),
    ("cave", "INTO A CAVE", 1.5, cave),
    ("sleep", "SLEEP", 1.3, sleep),
    ("ghost", "THE GHOST BESIDE YOU", 0.5, ghost),
]
