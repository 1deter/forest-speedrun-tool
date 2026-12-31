"""Round 27 of the test plan (final-test-plan.md): the runner's body and hands in a replay. Played by scripts/play-round.py.
Each run is filmed at set moments and its replay stood at the same ones (side_by_side.py)."""
import re

import e2e
import round_site

NAME = "the runner's body and hands"
FILES = "both"

ME = "static:TheForest.Utils.LocalPlayer"
BODY, WALK, AGAIN, FIRE = "e2e-r27-body", "e2e-r27-walk", "e2e-r27-again", "e2e-r27-fire"
HANDS = (0.15, 0.2, 0.9, 1.0)
WHOLE = (0.2, 0.05, 0.8, 1.0)
WORN = "Clothing._wornClothingItems"
BATHROBE = (30, 31)
NIGHT = 95
FLAME = "%s Inventory.DefaultLight._lighterFlame.activeSelf" % ME


def lib(r):
    return r.shared("replays")


def side(r):
    return r.shared("side_by_side")


# --- the run of steps 1 and 2 ------------------------------------------------------------------------------


def clothes(r):
    return [int(v) for v in e2e.parse_items(r.g.run("get %s %s" % (ME, WORN))[0].lines) if v.isdigit()]


def dress(r, ids):
    r.g.run("call %s %s.Clear" % (ME, WORN), *["call %s %s.Add %d" % (ME, WORN, i) for i in ids], "call %s Clothing.RefreshVisibleClothing" % ME, "wait 0.5")


def swing(r, out):
    r.g.run("press Fire1", "wait 0.25")


def robe(r, out):
    out["clothes"] = clothes(r)
    if not out["clothes"]:
        r.stop("what he wears could not be read")
    r.undo(*["call %s %s.Clear" % (ME, WORN)] + ["call %s %s.Add %d" % (ME, WORN, i) for i in out["clothes"]] + ["call %s Clothing.RefreshVisibleClothing" % ME])
    dress(r, BATHROBE)


def sharpen(r, out):
    """The bare plane axe gets a feather."""
    s = side(r)
    r.g.run(*s.STASH)
    r.shared("02_clean_run").craft(r, (s.AXE, s.SAP, s.FEATHER))
    r.g.run("wait 1", s.equip(s.AXE), "wait 2")


def measured(r, out):
    """The changes of the look with no picture between them: what they cost."""
    s = side(r)
    r.g.run("wait 1", s.SPIKES)
    r.g.run("call player CoopPlayerVariations.UpdateSkinVariation false true false false", "wait 0.4", "call %s Stats.GotCleanReal" % ME, "wait 0.4",
            "call %s Stats.GotBloody" % ME, "wait 0.4", "call %s Stats.GotCleanReal" % ME, "wait 0.4")
    out["longest"] = s.longest(r)


def body(r):
    s = side(r)
    s.named(r, s.AXE, s.SAP, s.FEATHER)
    skin = "call player CoopPlayerVariations.UpdateSkinVariation %s"
    out = s.film(r, BODY, [
        (1.0, None, "stands"),
        (3.0, swing, "swing"),
        (5.5, ("press Fire1", "wait 0.55"), "swing-late"),
        (8.0, ("axis Vertical 1 0.8", "wait 0.5"), "walk"),
        (11.0, ("hold Run 1", "axis Vertical 1 1", "wait 0.6"), "run"),
        (14.0, ("press Jump", "wait 0.3"), "jump"),
        (17.0, (skin % "false true false false", "wait 0.3"), "mud"),
        (19.0, ("call %s Stats.GotBloody" % ME, "wait 0.3"), "blood"),
        (21.0, ("call %s Stats.AddArmorVisible LizardSkin" % ME,) * 3 + ("wait 0.3",), "armour"),
        (23.0, robe, "robe"),
        (25.0, ("call %s Stats.GotCleanReal" % ME, "wait 0.3"), "washed"),
        (27.0, measured, None),
        (30.0, sharpen, "feather"),
        (36.0, ("press Lighter 5", "wait 3"), "lighter"),
    ], state={"hands": True})
    if out.get("clothes") and tuple(clothes(r)) == BATHROBE:
        dress(r, out["clothes"])   # the watcher wears their own again
    return out


def first_person(r):
    s, x = side(r), lib(r)
    out = body(r)
    r.read("mud, a wash and blood in the run: the longest frame, ms", "under 50", out.get("longest"), lambda v: v < 50)
    r.g.run(*s.STASH)
    mark = s.show(r, BODY)
    s.eyes(r, out, 0.12)
    s.beside(r, out, ("stands", "swing", "swing-late", "walk"), "hands, axe and arms the same, the swing as far on", crop=HANDS)
    s.beside(r, out, ("run", "jump", "blood", "robe", "feather", "lighter"), "arms, sleeves, blood, the feather on the axe, the lighter lit or not as in the run", crop=HANDS)
    s.over(r, mark)
    r.by_hand("a run on the andromeda bridge spot with the lighter in the left hand, WATCH with an empty left hand: the lighter shows", "T-0977")


def third_person(r):
    s, x = side(r), lib(r)
    out = body(r)
    now = clothes(r)
    r.read("before WATCH the watcher wears something else than the runner's robe", "not %s" % list(BATHROBE), now, lambda v: v != [] and v != list(BATHROBE))
    mark = s.show(r, BODY)
    for sight in ("ThirdPerson", "Free"):
        s.view(r, sight)
        names = []
        for name in ("stands", "mud", "blood", "armour", "robe", "washed", "feather"):
            r.g.run(*s.stand(r, out["at"][name]["t"]))
            names.append(r.shot("%s-%s" % (sight.lower(), name)))
        r.look("%s at: standing, mud, blood, armour, bathrobe, washed, the feather. The whole player with head, hair and shoes, feet on the ground; the feather only in the last one"
               % ("third person" if sight == "ThirdPerson" else "FREE CAM"), *names, crop=WHOLE)
    s.over(r, mark)
    r.read("after it: what the watcher wears", now, clothes(r), lambda v: v == now)
    s.held(r, s.AXE)
    r.look("after it: the watcher's own axe and arms, clean", r.shot("own-after"), crop=HANDS)


def night(r):
    """A run at night watched by day: as bright as it was."""
    s, x = side(r), lib(r)
    out = s.film(r, "e2e-r27-night", [(1.5, None, "night"), (4, ("axis Vertical 1 0.5", "wait 1"), "night-on")], state={"hands": True}, day=NIGHT)
    r.g.run("set %s Instance.TimeOfDay 30" % s.ATMOSPHERE, "wait 1")
    mark = s.show(r, "e2e-r27-night")
    s.beside(r, out, ("night", "night-on"), "the night as bright in both", crop=None)
    s.over(r, mark)
    time = r.g.get(s.ATMOSPHERE, "Instance.TimeOfDay")
    r.read("after it: the watcher's own time of day", "between 25 and 40", float(time or "nan"), lambda v: 25 <= v <= 40)


# --- step 3: T-1626-in-game.md ---------------------------------------------------------------------------------


def aside(r, out):
    """The bridge's teleport stands for the game's own ones: a trace right after it."""
    f = lib(r).first(r)
    x, y, z = out["place"]
    side(r).trace(r, out, "a teleport of 30 m", ("tp %.2f %.2f %.2f 270" % (x, f.ground(r.g, x, z + 30) + 0.1, z + 30),), times=6, gap=0.05)


def drop(r, out):
    x, y, z = lib(r).first(r).vec(r.g.run("get player Transform.position")[0])
    side(r).trace(r, out, "a fall of 4 m", ("tp %.2f %.2f %.2f 270" % (x, y + 4, z),), times=8, gap=0.05)


MOVES = {"walking": 1, "running": 4, "a curve": 4, "a jump": 0.4, "a fall of 4 m": 1}
LIMITS = {"walking": 0.05, "running": 0.1, "a curve": 0.1, "a jump": 0.12, "a fall of 4 m": 0.15, "a teleport of 30 m": 0.1}


def places(r):
    s = side(r)
    traces = [("walking", 1.5, ("axis Vertical 0.4 3", "wait 0.4")), ("running", 6, ("hold Run 3", "axis Vertical 1 3", "wait 0.6")),
              ("a curve", 12, ("hold Run 3", "axis Vertical 1 3", "axis Horizontal 0.5 3", "wait 0.4")), ("a jump", 18, ("press Jump", "wait 0.05"))]
    acts = [(at, lambda r, out, name=name, keys=keys: s.trace(r, out, name, keys), None) for name, at, keys in traces]
    acts += [(22, drop, None), (27, aside, None), (31, ("wait 0.5",), "end")]
    out = s.film(r, WALK, acts, state={"hands": True})
    mark = s.show(r, WALK)
    said = r.said(mark)
    m = re.search(r"Replay camera: on .*?(\d+) body place\(s\)", said)
    r.read("the replay's start line: body places", "above 0", int(m.group(1)) if m else None, lambda v: v > 0)
    went = {name: round(max(e2e.dist(p[1], t[0][1]) for p in t), 1) for name, t in out["traces"].items()}
    print("the run's camera moved, metres:", went)
    still = [n for n, least in MOVES.items() if went.get(n, 0) <= least]
    if still:
        r.stop("the run hardly moved in: %s (%s): nothing can be told of its replay" % (", ".join(still), ", ".join("%s m" % went.get(n, 0) for n in still)))
    s.view(r, "FirstPerson")
    for name, limit in LIMITS.items():
        far = s.off(r, out["traces"][name])
        r.read("%s: the replay's camera from the run's, metres" % name, "%.2f at the most" % limit, far, lambda v, limit=limit: v != [] and max(v) <= limit)
    s.view(r, "ThirdPerson")
    names = []
    for i, (t, _) in enumerate(out["traces"]["running"][:4]):
        r.g.run(*s.stand(r, t))
        names.append(r.shot("run%d" % i))
    r.look("third person, four moments of the running: the figure in the middle, feet on the ground", *names, crop=WHOLE)
    s.over(r, mark)
    r.by_hand("a rope climbed up and down, and a raft stood on, walked on and rowed, each in a run: in first person the replay's view is where it was; third person played at normal speed: no shaking")
    r.by_hand("a run from v0.24.499 or before: its start line says 0 body place(s) and it looks as it did")


def again(r):
    """RESTART in the middle of walking: the new run's first second doesn't slide in from the old place."""
    s, x, g = side(r), lib(r), r.g
    f = x.first(r)
    y = x.calm(r)
    e2e.segments(r.context(), f.spot(AGAIN, f.X, y + 0.1, f.Z))
    g.run("release all", "select " + AGAIN, "restart " + AGAIN, timeout=200)
    r.until("the wait at " + AGAIN, lambda: f.holding(g), 30)
    g.run("wait 0.5", "axis Vertical 1 2.5", "wait 1.5", "restart " + AGAIN, timeout=100)
    r.until("the wait after the restart", lambda: f.holding(g), 30)
    g.run("wait 0.5")
    out = {"at": {}, "traces": {}}
    s.trace(r, out, "first second", ("axis Vertical 1 2",), times=8, gap=0.03)
    g.run("wait 1", "tp %.2f %.2f %.2f 270" % (f.END, f.Y, f.Z), "wait 0.3")
    r.until("the finish", lambda: f.card(g), 10)
    r.until("the run on disk", lambda: len(x.files(r).runs(AGAIN)) > 0, 15)
    g.run("call %s %s.CloseResults" % (e2e.PLUGIN, g.mod("runresults")))
    mark = s.show(r, AGAIN)
    s.view(r, "FirstPerson")
    begun = [p for p in out["traces"]["first second"] if p[0] > 0]
    r.read("RESTART while walking, the new run's first second: the replay's camera from the run's, metres", "0.12 at the most", s.off(r, begun), lambda v: len(v) >= 3 and max(v) <= 0.12)
    s.over(r, mark)


def ghost(r):
    """The figure beside a live run."""
    s, x, g = side(r), lib(r), r.g
    f = x.first(r)
    out = s.film(r, BODY + "-g", [(1, ("axis Vertical 1 2", "wait 2.2"), None)], state={"hands": True})
    r.option("views.compared.ghost", "on")
    r.set("practicerun", "_ghostLookCfg.Value", "Figure")
    g.run("select " + BODY + "-g", "restart " + BODY + "-g", timeout=200)
    r.until("the wait", lambda: f.holding(g), 30)
    g.run("wait 0.5", "axis Vertical 1 0.2", "wait 0.4")
    names = [r.shot("ghost%d" % i) for i in range(3)]
    r.look("the ghost as the player's own figure ahead in a live run, about 1 s apart: whole, on the ground, not a wire shape", *names)
    if x.running(r):
        g.run("call %s %s.AbortRun" % (e2e.PLUGIN, g.mod("runtimer")))


def without_actors(r):
    """[Runs] RecordActors = false: a run and a recording still hold where the body was."""
    s, x, g = side(r), lib(r), r.g

    def config(value):
        e2e.CFG.write_text(round_site.with_values(e2e.CFG.read_text(encoding="utf-8-sig"), {("Runs", "RecordActors"): value}), encoding="utf-8")

    def places(mark):
        m = re.search(r"Replay camera: on .*?(\d+) body place\(s\)", r.said(mark))
        return int(m.group(1)) if m else None
    r.restart_game(lambda: config("false"))
    try:
        e2e.load_slot(r.context(), e2e.SLOT)
        s.film(r, "e2e-r27-plain", [(1, ("axis Vertical 1 2", "wait 2.2"), None)])
        r.read("RecordActors = false: a new run's body places", "above 0", places(s.show(r, "e2e-r27-plain")), lambda v: v > 0)
        x.leave(r)
        me = "%s %s" % (e2e.PLUGIN, g.mod("practicerun"))
        had = int(x.get(r, "_recFiles.Count") or 0)
        g.run("call %s.ToggleRecording" % me, "wait 0.3", "axis Vertical 1 2", "wait 2.2", "call %s.ToggleRecording" % me, "wait 1")
        n = int(x.get(r, "_recFiles.Count") or 0)
        if n != had + 1:   # an older recording is the tester's: neither watched nor deleted
            return r.stop("the recording was not kept: " + x.get(r, "_takeStatus"))
        mark = r.mark()
        x.ends_with_step(r)
        g.run("call %s.WatchRecording %d" % (me, n - 1), "wait 1")
        r.until("the recording's replay", lambda: x.on(r), 30)
        r.read("a recording made with Record and Done: body places", "above 0", places(mark), lambda v: v > 0)
        x.leave(r)
        g.run(*["call %s.RemoveRecording %d" % (me, n - 1)] * 2)
    finally:
        r.restart_game(lambda: config("true"))


# --- step 4: lights ------------------------------------------------------------------------------------------------


def wrapped(r, out=None):
    """The axe with cloth round it, lit, in the hand."""
    s = side(r)
    r.g.run(*s.STASH)
    r.shared("02_clean_run").craft(r, (s.AXE, s.CLOTH))
    r.g.run("wait 1", s.equip(s.AXE), "wait 2")
    for _ in range(4):
        r.g.run("hold Lighter 1.2", "wait 3")
        if r.g.get(ME, "Inventory.IsWeaponBurning") == "True":
            return
    r.stop("the cloth on the axe did not catch fire in 4 tries")


def alight(r, out):
    r.g.run("press Lighter 5")
    r.until("the lighter to be lit", lambda: r.g.get(*FLAME.split(" ")) == "True", 15)


def torch(r, out):
    s = side(r)
    r.g.run(*s.STASH)
    r.g.run(s.add(s.FLASHLIGHT), s.equip(s.FLASHLIGHT))
    hands = lambda: [r.g.get(ME, "Inventory.%s._itemId" % h) for h in ("RightHand", "LeftHand")]
    # it was never seen in the right hand (2026-12-31): either hand will do
    r.until("the flashlight in a hand", lambda: str(s.FLASHLIGHT) in hands(), 10)
    r.g.run("wait 1.5")


def lights(r):
    s, x, g = side(r), lib(r), r.g
    s.named(r, s.AXE, s.CLOTH, s.FLASHLIGHT, s.LIGHTER)
    # no start state: WATCH would put one back, and the watcher's own fire would be gone with it
    x.calm(r)
    g.run(*s.STASH)
    out = s.film(r, FIRE, [
        (1, None, "dark"),
        (3, alight, "lighter"),
        (20, ("press Lighter 5", "wait 2"), "put-away"),
        (24, wrapped, "burning"),
        (48, ("press Fire1", "wait 0.4"), "burning-swing"),
        (51, torch, "flashlight"),
    ], day=NIGHT, more=(FLAME,))
    r.read("the run's lighter lit at: dark, lighter, put away", "False, True, False", [(out["at"][n]["more"] or [None])[0] for n in ("dark", "lighter", "put-away")],
           lambda v: v == ["False", "True", "False"])
    names = ("dark", "lighter", "put-away", "burning", "burning-swing", "flashlight")
    # the watcher's own: nothing in the hands, then a weapon that burns
    g.run(*s.STASH)
    mark = s.show(r, FIRE)
    s.beside(r, out, names[:3], "the lighter in the hand and lit as in the run, else dark", crop=None)
    s.beside(r, out, names[3:], "the axe's fire and its light, the flashlight's light", crop=None)
    s.over(r, mark)
    # the mat takes axe and cloth once a start, not after a load either (seen 2026-12-31): a new start for the second one
    r.restart_game()
    e2e.load_slot(r.context(), e2e.SLOT)
    x.calm(r)
    wrapped(r)
    r.shot("own-fire-before")
    mark = s.show(r, FIRE)
    r.read("the replay on: does the watcher's own axe burn on under it", "True", g.get(ME, "Inventory.IsWeaponBurning"), lambda v: v == "True")
    for sight in ("FirstPerson", "ThirdPerson", "Free"):
        s.view(r, sight)
        shots = []
        for name in ("dark", "burning"):
            g.run(*s.stand(r, out["at"][name]["t"]))
            shots.append(r.shot("own-%s-%s" % (sight.lower(), name)))
        r.look("%s, WATCH with an own burning axe: all dark first, then only the runner's fire" % sight, *shots)
    if g.get(ME, "Inventory.IsWeaponBurning") != "True":
        r.stop("the watcher's own axe burnt out while the pictures were taken: they say nothing of it, play the step again")
    said = r.said(mark)
    r.read("the log: the watcher's own fire is silent", "Replay sounds: the watcher's own ... is paused", (re.findall(r"Replay sounds: (the watcher's own \S+ is paused)", said) or ["not said"])[0],
           lambda v: v.endswith("is paused"))
    s.over(r, mark)
    r.look("after it: the watcher's own axe, burning on (or burnt out by now)", r.shot("own-fire-after"))
    r.by_hand("an own burning torch, WATCH a run on a spot with no start state, sound on: only the runner's fire is heard; ESC: the own one crackles again, once", "T-1296")


# --- step 5 -----------------------------------------------------------------------------------------------------------


def preview(r):
    r.window(1920, 1080)
    r.option("views.compared.ghost", "on")
    v = r.shared("18_views")
    shots = []
    r.undo("call %s.SetView FirstPerson" % side(r).runner(r))
    for name, sight in (("first", "FirstPerson"), ("free", "Free")):
        v.page(r, v.REPLAY)
        r.g.run("call %s.SetView %s" % (side(r).runner(r), sight), "wait 0.8")
        shots.append(r.shot("preview-" + name))
    r.look("Views > REPLAY's PREVIEW, Camera on PLAYER, then on FREE CAM: the hand with the lighter whole, then the model whole; nothing cut at the frame's edge", *shots, crop=(0.55, 0.1, 1.0, 0.95))


LEFT = {"T-0977": "run 527 itself (the andromeda bridge spot)", "T-1626": "a rope, a raft, a run of an old version", "T-1296": "by ear",
        "T-1187": "an own lighter lit, an own timed bomb, a dark cave, WATCH again from the recordings", "T-1183": "the lighter in water", "T-1189": "the watcher's axe upgraded and the runner's bare"}

STEPS = [
    ("1", "first person: hands, swings, looks", ["T-0977", "T-1080", "T-1184"], first_person, False),
    ("2", "third person and FREE CAM", ["T-0979", "T-1189", "T-1221"], third_person, False),
    ("2n", "a run at night watched by day", ["T-1221"], night, False),
    ("3", "the camera where it was: walking, running, a jump, a fall, a teleport", ["T-1626"], places, False),
    ("3r", "a restart while walking", ["T-1626"], again, False),
    ("3g", "the figure beside a live run", ["T-1626", "T-0979"], ghost, False),
    ("4", "lighter, burning axe, flashlight; the watcher's own fire", ["T-1183", "T-1187", "T-1296"], lights, False),
    ("5", "Views > REPLAY's preview", ["T-0982"], preview, False),
    ("3o", "recorded with RecordActors off (two restarts of the game)", ["T-1626"], without_actors, False),
]
