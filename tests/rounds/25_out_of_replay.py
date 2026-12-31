"""Round 25 of the test plan (final-test-plan.md): out of a replay. Played by scripts/play-round.py. What he holds, wears
and carries is read before each WATCH and after it. The plan's spear is the climbing axe here (its id is known); a
replay is left by the camera's own switch, which ends it as ESC does (replays.py)."""
import re

import e2e

NAME = "out of a replay"
FILES = "both"

ME = "static:TheForest.Utils.LocalPlayer"
NEAR, SUIT, BARE, CARD, SLOW = "e2e-r25-near", "e2e-r25-suit", "e2e-r25-bare", "e2e-r25-card", "e2e-r25-slow"
AXE, CLIMB_AXE, BOMB, KEYCARD, WARM_SUIT, REBREATHER, ROCK = 80, 138, 29, 210, 299, 143, 53
HIT = "call player PlayerStats.Hit 20 true Physical"
HEALTH = "get player PlayerStats.Health"
HAS = {"hand": "Inventory.RightHand._itemId", "suit": "Inventory._equipmentSlots", "rebreather": "Stats.AirBreathing.RebreatherIsEquipped",
       "logs": "Inventory.Logs._logs"}


def lib(r):
    return r.shared("replays")


def add(item, n=1):
    return "call %s Inventory.AddItem %d %d true false null" % (ME, item, n)


def equip(item):
    return "call %s Inventory.Equip %d false" % (ME, item)


def worn(r):
    """{slot number: item} of what he holds and wears (hands, chest, feet ...)."""
    slots = "%s Inventory._equipmentSlots" % ME
    n = int(r.g.get(ME, "Inventory._equipmentSlots.Length") or 0)
    if not n:
        r.stop("the slots of what he wears could not be read")
    out = {}
    for i, b in enumerate(r.g.run(*["get %s[%d]._itemId" % (slots, i) for i in range(n)], errors_ok=True)):
        if not b.error and b.lines:
            out[i] = e2e.parse_value(b.lines[0])
    return out


def many(r, item):
    b = r.g.run("call %s Inventory.AmountOf %d false" % (ME, item))[0]
    return int(b.lines[0].split()[-1]) if b.lines and b.lines[0].split()[-1].lstrip("-").isdigit() else None


def has(r):
    """What he holds, wears and carries, and how many bombs and keycards he owns."""
    out = {k: r.g.get(ME, path) for k, path in HAS.items() if k not in ("hand", "suit")}
    out["suit"] = str(str(WARM_SUIT) in worn(r).values())   # by the slot: the game's own Stats.Warmsuit goes to the log beside it
    print("Stats.Warmsuit:", r.g.get(ME, "Stats.Warmsuit"))
    b = r.g.run("get %s %s" % (ME, HAS["hand"]), errors_ok=True)[0]   # with logs on the shoulder the hand is empty
    out["hand"] = "nothing" if b.error or not b.lines or e2e.parse_value(b.lines[0]) == "-1" else e2e.parse_value(b.lines[0])
    out.update(bombs=many(r, BOMB), keycards=many(r, KEYCARD))
    if any(v in ("", None) for k, v in out.items() if k != "hand"):
        r.stop("what he has could not be read: %s" % out)
    return out


def words(h):
    return ", ".join("%s %s" % x for x in h.items())


def drop_logs(r):
    """The two logs on his shoulder dropped: the axe is in the hand."""
    for _ in range(2):
        r.g.run("call %s Inventory.Logs.PutDown false true true null" % ME, "wait 0.8")
    r.g.run("wait 1.5")
    r.read("the logs dropped: logs, the hand", "0, %d" % CLIMB_AXE, [r.g.get(ME, HAS["logs"]), r.g.get(ME, HAS["hand"])], lambda v: v == ["0", str(CLIMB_AXE)])


def same(r, what, before, but=None):
    want = dict(before, **(but or {}))
    r.read(what, words(want), words(has(r)), lambda v: v == words(want))


def bare(r):
    """Nothing worn or carried, the axe in the hand, at the flat place."""
    x = lib(r)
    y = x.calm(r)
    for slot, item in worn(r).items():
        if item in (str(WARM_SUIT), str(REBREATHER)):
            r.g.run("call %s Inventory.UnequipItemAtSlot %d false true false" % (ME, slot), "wait 0.6", errors_ok=True)
    for _ in range(int(r.g.get(ME, HAS["logs"]) or 0)):
        r.g.run("call %s Inventory.Logs.PutDown false true true null" % ME, "wait 0.6")
    r.g.run(add(AXE), equip(AXE), "wait 1.5")
    return y


def loaded_up(r, logs=0):
    """The suit and the rebreather on, a bomb owned, the climbing axe in the hand, `logs` on the shoulder."""
    bare(r)
    r.g.run(add(WARM_SUIT), "wait 0.5", equip(WARM_SUIT), "wait 2", add(REBREATHER), "wait 0.5", equip(REBREATHER), "wait 1.5",
            add(BOMB), add(CLIMB_AXE), equip(CLIMB_AXE), "wait 2", errors_ok=True)
    for _ in range(logs):
        r.g.run("call %s Inventory.Logs.Lift" % ME, "wait 0.8")
    h = has(r)
    if h["logs"] != str(logs) or h["suit"] != "True" or not logs and h["hand"] != str(CLIMB_AXE):
        r.stop("he was not dressed for the step: " + words(h))
    return h


def make(r):
    """NEAR: a start with the axe and nothing else. SUIT: one with the warm suit on and two logs. BARE: no start state."""
    x = lib(r)
    f, c = x.first(r), x.clock(r)
    if not x.files(r).runs(NEAR):
        bare(r)
        x.run_of(r, NEAR)
    if not x.files(r).runs(SUIT):
        y = bare(r)
        c.make_state(r, SUIT + "-only", (f.X, y, f.Z), start="manual", prepare=lambda r: [add(WARM_SUIT), "wait 0.5", equip(WARM_SUIT), "wait 2",
                     "call %s Inventory.Logs.Lift" % ME, "wait 0.8", "call %s Inventory.Logs.Lift" % ME, "wait 0.8"])
        src, to = (e2e.CONFIG / "savestates" / "segments" / (n + ".fosave") for n in (SUIT + "-only", SUIT))
        bare(r)
        x.run_of(r, SUIT)
        to.write_bytes(src.read_bytes())   # the run's own start with the dressed state: what WATCH restores
        r.g.run("call " + x.files(r).practice(r, "Reload"), "wait 1")
    if not x.files(r).in_list(r, BARE):
        e2e.segments(r.context(), f.spot(BARE, f.X, f.Y + 0.1, f.Z, start="manual"))


# --- step 1 ----------------------------------------------------------------------------------------------


def own_things(r):
    x, g = lib(r), r.g
    make(r)
    for logs, what in ((0, "climbing axe, bomb, suit, rebreather"), (2, "the same and two logs")):
        before = loaded_up(r, logs)
        mark = r.mark()
        x.watch(r, NEAR)
        g.run("wait 1")
        during = r.shot("during%d" % logs)
        x.leave(r)
        g.run("wait 3")
        same(r, "WATCH of a start with none of it, then out: " + what, before)
        r.look("his own hands, suit%s again" % (" and logs" if logs else ""), during, r.shot("after%d" % logs))
        if logs:
            r.read("the log", "no 'logs not set back'", "said" if "logs not set back" in r.said(mark) else "not said", lambda v: v == "not said")
            drop_logs(r)
    bare(r)
    before = has(r)
    x.watch(r, SUIT)
    g.run("wait 1")
    x.leave(r)
    g.run("wait 3")
    same(r, "WATCH of a start with the suit and two logs, then out: nothing of them", before)
    r.look("no suit, no log on the shoulder, the axe in the hand", r.shot("bare"))
    before = loaded_up(r, 2)
    mark = r.mark()
    x.watch(r, SUIT)
    g.run("wait 1")
    x.leave(r)
    g.run("wait 3")
    same(r, "two logs up, WATCH of a start with two logs, then out", before)
    r.read("the log after it", "no 'logs not set back'", "said" if "logs not set back" in r.said(mark) else "not said", lambda v: v == "not said")
    drop_logs(r)
    before = loaded_up(r)
    g.run("press Inventory", "wait 1.5")
    if g.get(ME, "Inventory.CurrentView") != "Inventory":
        r.stop("the inventory did not open")
    x.watch(r, NEAR)
    g.run("wait 1")
    x.leave(r)
    g.run("wait 3")
    same(r, "WATCH with the inventory open, then out", before)
    r.by_hand("Settings > GAME > Logs in the inventory on, 20 stored: WATCH %s, ESC: 20 back" % NEAR)


# --- step 2 ----------------------------------------------------------------------------------------------


def upgrade(r):
    x, g = lib(r), r.g
    make(r)
    bare(r)
    most = "call %s Inventory.GetMaxAmountOf %d" % (ME, ROCK)
    top = lambda: "".join(g.run(most)[0].lines).split()[-1]
    plain = top()
    g.run("call %s Inventory.SetMaxAmountBonus %d 7" % (ME, ROCK), "wait 0.2")
    r.undo("call %s Inventory.SetMaxAmountBonus %d 0" % (ME, ROCK))
    g.run(add(ROCK, 60), "wait 1")
    was = [top(), many(r, ROCK)]
    if was[0] == plain:
        r.stop("the bag's room for rocks did not grow")
    mark = r.mark()
    x.watch(r, NEAR)
    x.leave(r)
    g.run("wait 2")
    r.read("room for 7 more rocks, all carried, over a WATCH: the most, how many", was, [top(), many(r, ROCK)], lambda v: v == was)
    said = r.said(mark)
    r.read("the log", "'your own game is back' (the whole game comes back, T-2511), no '(n refused)'", ["your own game is back" in said, bool(re.search(r"\d+ refused\)", said))], lambda v: v == [True, False])
    x.watch(r, NEAR)
    g.run("go " + BARE, "wait 3")
    r.read("the same with a Go out of the replay", was, [top(), many(r, ROCK)], lambda v: v == was)
    r.by_hand("a real pouch: craft one, fill it, WATCH, ESC, save, load: still upgraded, the count held")


# --- step 3 ----------------------------------------------------------------------------------------------


def go_out(r):
    x, g = lib(r), r.g
    make(r)
    before = loaded_up(r, 2)
    mark = r.mark()
    x.watch(r, NEAR)
    g.run("wait 0.5", "go " + BARE, "wait 4")
    r.read("a Go to a spot with no start state in a replay: a replay on, the log", "False, 'your own game is back'",
           [x.on(r), "your own game is back" in r.said(mark)], lambda v: v == [False, True])
    same(r, "his own things and two logs", before)
    r.look("he stands at the spot with his own things", r.shot("go"))
    # a restart whose start can't be read
    state = e2e.CONFIG / "savestates" / "segments" / (NEAR + ".fosave")
    before = loaded_up(r, 2)
    mark = r.mark()
    x.watch(r, SUIT)
    whole = state.read_bytes()
    try:
        state.write_bytes(whole[:200])
        g.run("restart " + NEAR, "wait 4", timeout=200, errors_ok=True)
    finally:
        state.write_bytes(whole)
    f = x.first(r)
    if f.holding(g):
        f.move(g)
    said = r.said(mark)
    r.read("a restart in a replay whose start file is broken: the log", "'Start state of ... not restored', 'the start was not restored, the bag from WATCH back'",
           ["Start state of '%s' not restored" % NEAR in said, "the start was not restored, the bag from WATCH back" in said], lambda v: v == [True, True])
    same(r, "his own things after it", before)
    # a Go to a spot with a start state is a Go: his own bag
    before = loaded_up(r)
    x.watch(r, SUIT)
    g.run("go " + NEAR, "wait 4")
    if f.holding(g):
        f.move(g)
    r.read("a Go to a spot with a start state in a replay: a replay on", "False", x.on(r), lambda v: v is False)
    same(r, "his own things after that Go", before)
    # and one that restores: that start's bag
    before = loaded_up(r)
    x.watch(r, SUIT)
    g.run("restart " + NEAR, "wait 4", timeout=200)
    if f.holding(g):
        f.move(g)
    r.read("a restart in a replay whose start restores: the hand, the suit", "that start's: %d, False" % AXE, [has(r)["hand"], has(r)["suit"]],
           lambda v: v == [str(AXE), "False"])
    r.by_hand("WATCH of a spot with a start, GO on another spot while it loads: 'Still busy.' under GO, the replay plays, ESC: back with your own bag")
    r.by_hand("the same with a keycard in the watched cave start, Go during 'Loading the cave': no keycard, your own bag")


# --- step 4 ----------------------------------------------------------------------------------------------


def cut_short(r):
    x, g = lib(r), r.g
    f = x.first(r)
    make(r)
    x.run_of(r, SLOW, load=True)
    cam = lambda: g.get("static:ForestOverlay.Game.FreeCamBehaviour", "InUse")
    y = x.calm(r)
    away = (f.X - 30, y + 1, f.Z)
    g.run("tp %.2f %.2f %.2f 270" % away, "wait 2", "capture e2e-r25-other", timeout=100)
    there = x.here(r)
    x.calm(r)
    for what, line in (("Quick load", "restore e2e-r25-other"), ("Full load", "restart " + SLOW)):
        mark = r.mark()
        x.watch(r, NEAR)
        g.run(line, "wait 6", timeout=300)
        if f.holding(g):
            f.move(g)
        said = x.ending(r, mark)
        r.read("a %s in the replay's first second: a replay on, 'off -' lines, the view flown" % what, "False, one, by nobody",
               [x.on(r), len([l for l in said if l.startswith("off")]), "null" in cam()], lambda v: v == [False, 1, True])
        if line.startswith("restore"):
            r.read("where he stands: metres from the state's place", "under 1", round(e2e.dist(x.here(r), there), 1), lambda v: v < 1)
        r.read("after the %s: metres walked" % what, "above 0.3", x.free(r), lambda v: v > 0.3)
        r.look("after the %s: his own view and hands" % what, r.shot("after-" + what[:4].lower()))
    # the module fails
    x.calm(r)
    x.watch(r, NEAR)
    g.run("call %s %s.Failed" % (e2e.PLUGIN, g.mod("practicerun")), "wait 1")
    r.read("the module's Failed() in a replay: a replay on, the view flown, time", "False, by nobody, 1",
           [x.on(r), "null" in cam(), g.get("static:UnityEngine.Time", "timeScale")], lambda v: v == [False, True, "1"])
    r.read("then: metres walked", "above 0.3", x.free(r), lambda v: v > 0.3)
    r.look("his own body and view", r.shot("failed"))
    r.by_hand("the same near live cannibals (NoEnemies off): `call %s _modules[N].Failed` in a replay: they stand where they were and move again" % e2e.PLUGIN)


def compare(r):
    """T-1368: the comparison run's replay, paused; Compare to changed."""
    x, g = lib(r), r.g
    make(r)
    run = g.mod("practicerun")
    if len(x.files(r).runs(NEAR)) < 2:
        x.files(r).finished(r, NEAR)   # a second run: Compare to has another to go to
    x.calm(r)
    g.run("tab close", "select " + NEAR, "go " + NEAR, "wait 2", "call %s %s.ToggleReplayCamera" % (e2e.PLUGIN, run))
    r.until("the comparison run's replay", lambda: x.on(r), 20)
    r.undo("set static:UnityEngine.Time timeScale 1", "wait 0.3")
    g.run("wait 0.5", "call %s %s._clock.TogglePause" % (e2e.PLUGIN, run), "wait 0.3")
    if x.get(r, "_clock.Paused") != "True":
        r.stop("the replay did not pause")
    was = x.get(r, "ReferenceKind", "runtimer")
    g.run("call %s %s.CycleComparison" % (e2e.PLUGIN, g.mod("runtimer")), "wait 1")
    r.undo(*["call %s %s.CycleComparison" % (e2e.PLUGIN, g.mod("runtimer"))] * 3)   # four kinds: round to the first
    now = x.get(r, "ReferenceKind", "runtimer")
    if now == was:
        r.stop("Compare to did not change")
    r.read("Compare to from %s to %s over a paused replay: a replay on, paused" % (was, now), "True, True", [str(x.on(r)), x.get(r, "_clock.Paused")], lambda v: v == ["True", "True"])
    r.look("the paused replay", r.shot("paused"))
    x.leave(r)


# --- step 5 ----------------------------------------------------------------------------------------------


def nothing_through(r):
    x, g = lib(r), r.g
    make(r)
    bare(r)
    r.cheats(GodMode=False, NoEnemies=True)
    view = lambda: g.get(ME, "Inventory.CurrentView")
    health = lambda: round(float(g.get("player", "PlayerStats.Health").split()[0]), 1)
    r.undo("set player PlayerStats.Health 100", "set player PlayerStats.HealthTarget 100")
    g.run("set player PlayerStats.Health 60", "set player PlayerStats.HealthTarget 60")
    start = health()
    x.watch(r, NEAR)
    g.run("wait 0.5", "call %s %s._clock.TogglePause" % (e2e.PLUGIN, g.mod("practicerun")), "wait 0.2")
    for act in ("Inventory", "SurvivalBook"):
        g.run("press " + act, "wait 1")
        r.read("%s pressed in a paused replay: the game's view, a replay on" % act, "World, True", [view(), x.on(r)], lambda v: v == ["World", True])
    shown = health()   # the replay's own: the run's, not his
    g.run(HIT, "wait 0.5")
    r.read("hit for 20 in a replay: health", shown, health(), lambda v: abs(v - shown) < 0.6)
    r.look("the replay, no inventory, no book", r.shot("held"))
    r.by_hand("in a running replay beside a berry bush: Use takes nothing, Jump does nothing; after ESC the inventory, the book, Use and Jump work")
    x.leave(r)
    r.read("after it: health", start, health(), lambda v: abs(v - start) < 1.5)
    g.run("press Inventory", "wait 1.5")
    r.read("Inventory pressed after it", "Inventory", view(), lambda v: v == "Inventory")
    g.run("press Inventory", "wait 1.5", "call static:ForestOverlay.Game.MenuClose IfOpen")
    f = x.first(r)
    if f.holding(g):   # armed before WATCH he waits for his first move again, and nobody who waits loses health
        f.move(g)
    start = health()
    g.run(HIT, "wait 0.5")
    r.read("hit for 20 after it: health lost", "above 2", round(start - health(), 1), lambda v: v > 2)
    # noclip
    g.run("set player PlayerStats.Health 40", "set player PlayerStats.HealthTarget 40", "call %s %s.ToggleNoclip" % (e2e.PLUGIN, g.mod("debugview")), "wait 1")
    if x.get(r, "NoclipOn", "debugview") != "True":
        r.stop("noclip did not begin")
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen")
    a = health()
    g.run(HIT, "wait 5")
    b = health()
    g.run("call %s %s.ToggleNoclip" % (e2e.PLUGIN, g.mod("debugview")), "wait 1")
    r.read("noclip for 5 s, hit in it: health before, after", "the same, 40", [a, b], lambda v: abs(v[0] - 40) < 1.5 and abs(v[0] - v[1]) < 1.5)


LEFT = {"T-1354": "a real pouch over a save and a load", "T-1172": "a replay that enters a cave and breaks a panel there",
        "T-1368": "a bomb run's explosions in its replay", "T-1181": "noclip into deep sea"}

STEPS = [
    ("1", "his own things back after a WATCH", ["T-1135", "T-1141", "T-1351", "T-1550"], own_things, False),
    ("2", "the bag's room", ["T-1354"], upgrade, False),
    ("3", "a Go, a broken start, a good one, in a replay", ["T-1357", "T-1420"], go_out, False),
    ("4", "a load and a failure in a replay", ["T-1172", "T-1360"], cut_short, False),
    ("4c", "Compare to over a paused replay", ["T-1368"], compare, False),
    ("5", "no game action, no harm in a replay", ["T-1102", "T-1100", "T-1181"], nothing_through, False),
]
