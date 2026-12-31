"""Round 5 of the test plan, what was left of it: when the clock starts (final-test-plan.md, Round 5, steps 3 to 7).
Played as it goes by scripts/play-round.py. Steps 1, 2, 5's zones and 6 passed on v0.24.510
(tasks/notes/pc-2026-12-24ad-tester2/run.md)."""
import contextlib
import math
import re
import shutil
import time

import e2e

NAME = "when the clock starts"
FILES = "both"

HEALTH = "get player PlayerStats.Health"
HAND = "get static:TheForest.Utils.LocalPlayer Inventory.RightHand._itemId"
LIGHTER_HELD = "get static:TheForest.Utils.LocalPlayer Inventory.LeftHand._itemId"
HELD = "set static:ForestOverlay.Game.DeathHooks HeldFrame %d"   # nothing he dies of counts until that frame of the game
DEATHS = "get static:ForestOverlay.Game.DeathHooks Deaths"
BESIDE = 5   # metres: from 3 to 5 the captured ones hit him in the wait, before no hit landed there (T-1271, T-2513)
HITS = "get " + e2e.PLUGIN + " %s._hitsBack"   # what this wait has put back (PracticeRunModule.RestartHold)
AXE, LIGHTER = "80", "48"
ARMS = r"held at capture, equipped again for the animator: ([^|\r\n]*)"
# From the load's end to the world's stop: the hands get 0.5 s to land and up to 0.6 s to come up. The fault is a wait of 3 s.
STOPS = 1.6
STOPS_LIT = 2.1                      # with the lighter: the game itself is still raising the arm (T-2520)
MIDDLE = (0.2, 0.15, 0.8, 1.0)   # the hands and what they hold


def first(r):
    return r.load("08_first_move")


def on_place(r):
    """The ground's height at the round's place, with him on it. A wait still on is ended first: the world stands in it,
    so nobody falls and no cannibal comes."""
    f = first(r)
    if f.holding(r.g):
        f.move(r.g)
    return f.ground(r.g, f.X, f.Z)


def value(block):
    return e2e.parse_value(block.lines[0]) if block.lines and not block.error else None


# --- step 3: the picture after RESTART -------------------------------------------------------------


def picture(r):
    f = first(r)
    t = r.journey("08_first_move")
    if not t.shots:
        return
    g = r.g
    r.look("the wait after RESTART: the spawn, no finish card, the splits panel still with the last times", t.shots[0].stem)

    # the auto-restart keeps the card until the first move
    r.set("practicerun", "_autoRestart.Value", "true")
    here = spawn_of(r, f)
    f.finish(t, "e2e-wait")
    r.until("the auto-restart's wait", lambda: f.holding(g))
    g.run("wait 0.6")
    man, body, cam, scale = f.where(g)
    r.read("auto-restart: the picture's distance from the spawn", "0.3 m at the most, time scale 0", [f.level(cam, here), scale],
           lambda v: v[0] <= f.LEVEL and v[1] == 0)
    r.read("auto-restart: the finish card while it waits", "up", up(f.card(g)), lambda v: v == "up")
    r.look("the card over the wait after an auto-restart", r.shot("autorestart"))
    f.move(g)
    r.read("auto-restart: the card after the first move", "gone", up(f.card(g)), lambda v: v == "gone")


def up(card):
    return "up" if card else "gone"


def spawn_of(r, f):
    m = re.search(r"id\s+= e2e-wait\n.*?spawn\s+= (\S+) (\S+) (\S+)", (e2e.CONFIG / "segments" / "e2e.txt").read_text(encoding="utf-8"), re.S)
    if not m:
        r.stop("the journey's spot e2e-wait is not there")
    return tuple(float(v) for v in m.groups())


def start_states(r):
    """The picture and the hands with a start state: a Quick load on the ground and one in the air."""
    f, g = first(r), r.g
    y = on_place(r)
    make_state(r, "e2e-r5-ground", (f.X, y, f.Z), hands=True)
    waits_with_state(r, f, "e2e-r5-ground", (f.X, y, f.Z), "a start state, Quick load")
    r.read("a start state: what the right hand holds in the wait", "80, the axe", value(g.run(HAND)[0]), lambda v: v == AXE)
    r.look("a start state's wait: the view and the axe as at the capture", r.shot("state"))
    make_state(r, "e2e-r5-air", (f.X, y + 0.1, f.Z), above=12)
    waits_with_state(r, f, "e2e-r5-air", (f.X, y + 12.1, f.Z), "a start state captured in the air", room=1.5)
    r.by_hand("a start state captured on a rope: hang on one, SAVE HERE, RESTART; the picture and the hands as at the capture")


def waits_with_state(r, f, sid, at, what, room=0.5):
    r.g.run("tp %.2f %.2f %.2f" % (at[0] - 15, at[1] + 1, at[2]), "wait 1", "restart " + sid, timeout=240)
    with contextlib.suppress(Exception):   # placing the enemies takes about 1 s; if the world never stops, the line below says so
        r.until("the world's stop", lambda: f.where(r.g)[3] == 0, 5)
    r.g.run("wait 0.3")
    man, body, cam, scale = f.where(r.g)
    r.read(what + ": camera to the runner, the runner to the capture's place, time scale", "0.3 m, %.1f m, 0" % room,
           [round(f.level(cam, man), 2), round(e2e.dist(man, at), 2), scale],
           lambda v: v[0] <= f.LEVEL and v[1] <= room and v[2] == 0)


def ends(text):
    """The spot's end box 6 m wide, not 60: the rounds build and fight south of it, a runner standing there must not finish."""
    return text.replace(" 3 60 60", " 3 60 6")


def make_state(r, sid, at, hands=False, axe=True, lighter=False, load=False, above=0.0, prepare=None, health=None, start="event first-input", narrow=False):
    """A spot that starts on the first input, with a start state captured there. `prepare(r)`: just before the capture;
    `health`: what he must still have right after it, and a cannibal's blow can't kill him meanwhile; start="manual": no wait after RESTART; `narrow`: as in ends()."""
    f, g = first(r), r.g
    x, y, z = at
    if f.holding(g):
        f.move(g)
    if hands:
        g.run("call static:TheForest.Utils.LocalPlayer Inventory.StashLeftHand",
              "call static:TheForest.Utils.LocalPlayer Inventory.StashEquipedWeapon false", "wait 2", errors_ok=True)
    g.run("tab close", "tp %.2f %.2f %.2f 270" % (x, y + 0.2, z), "wait 1.5")
    if axe and hands:
        g.run("call static:TheForest.Utils.LocalPlayer Inventory.Equip %s false" % AXE, "wait 1.5")
    for again in range(3 if lighter else 0):   # a press is lost while the hands still move
        g.run("press Lighter 5", "wait 3")
        if value(g.run(LIGHTER_HELD)[0]) == LIGHTER:
            break
    if hands and axe and value(g.run(HAND)[0]) != AXE:
        r.stop("the plane axe did not come to the hand (is it in the test save's bag?)")
    if lighter and value(g.run(LIGHTER_HELD)[0]) != LIGHTER:
        r.stop("the lighter did not come to the hand")
    src = e2e.CONFIG / "savestates" / (sid + "-src.fosave")
    before = prepare(r) if prepare else []
    if above:
        before = ["tp %.2f %.2f %.2f 270" % (x, y + above, z)]
    safe = (["set static:Cheats GodMode true", HELD % -1000]) if health else []
    try:
        for _ in range(12):
            e2e.remove([src])   # a second capture of the name would go beside it, as -src-2
            b = g.run(DEATHS, *([HELD % 2000000000] if health else []), *before, "capture %s-src" % sid, HEALTH, DEATHS, *safe, timeout=240)
            b = b[:len(b) - len(safe)]
            if f.number(b[-1]) > f.number(b[0]):
                r.stop("he died during the capture: play the step again")
            if not health or abs(f.number(b[-2]) - health) < 1:
                break
        else:   # hit in the moment before or after the capture: the state may hold another health than it says
            r.stop("no capture at %d health in 12 tries: he was hit in each" % health)
    finally:
        if safe:
            g.run(*safe, errors_ok=True)
    if not src.exists():
        r.stop("the capture %s was not written" % src.name)
    to = e2e.CONFIG / "savestates" / "segments" / (sid + ".fosave")
    to.parent.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(src, to)
    text = f.spot(sid, x, y + above, z, start=start, more="restore  = load" if load else "")
    e2e.segments(r.context(), ends(text) if narrow else text)


# --- step 4: attackers in the wait, lighter and axe after a Full load -------------------------------


def handle(r, block):
    m = re.search(r"#-?\d+", "\n".join(block.lines))
    return m.group(0) if m and not block.error else r.stop("no answer to `%s`: %s" % (block.cmd, block.error or block.lines))


def cannibals(g):
    """[(handle, metres away)] of the live ones near him."""
    found = []
    for line in g.run("type mutantDayCycle 60 max=6")[0].lines:
        m = re.match(r"\s*#(-?\d+)\s.*?([\d.]+) m\b", line)
        if m:
            found.append(("#" + m.group(1), float(m.group(2))))
    return found


def angry(g):
    """Day one's cannibals run off: made to attack, as in tasks/notes/pc-2026-12-24x-tester2 (o_hit.py)."""
    out = []
    for h, _ in cannibals(g):
        out += ["set %s mutantDayCycle.%s" % (h, v) for v in ("aggression 10", "fear 0", "fsmAggresion.Value 10", "fsmFear.Value 0")]
    return out


def nearest(g):
    """Metres to the nearest live cannibal, 99 with none."""
    return min([d for _, d in cannibals(g)] or [99.0])


def attackers(r, f, y):
    """Two cannibals beside the place he stands on who have hit him once, or the step stops. One captured as it
    appears stands still after each restore."""
    g = r.g
    g.run("set player PlayerStats.HealthTarget 100", "set player PlayerStats.Health 100")
    try:
        for _ in range(3):   # the game may send them away before one hits him: then two more
            made = handle(r, g.run("call static:UnityEngine.Resources Load instantMutantSpawner")[0])
            try:
                g.run("set %s spawnMutants.amount_male 2" % made, "set %s Transform.position %.2f,%.2f,%.2f" % (made, f.X - 4, y + 1, f.Z + 2),
                      "call static:UnityEngine.Object Instantiate %s" % made)
            finally:
                g.run("set %s spawnMutants.amount_male 0" % made, errors_ok=True)
            g.run("set static:Cheats GodMode false", "wait 1")
            if hurt(g, 100, 25, near=True) < 99.5 and cannibals(g):
                return
            g.run("set static:Cheats GodMode true", "set player PlayerStats.HealthTarget 100", "set player PlayerStats.Health 100", "tp %.2f %.2f %.2f 270" % (f.X, y + 0.2, f.Z))
        r.stop("no cannibal hit him and stayed in three tries (metres away: %s)" % ([d for _, d in cannibals(g)] or "none there"))
    finally:
        g.run("set static:Cheats GodMode true")


def fight(r, health):
    """A spot captured at this health with attackers beside him: five RESTARTs, no health lost, no death."""
    f, g = first(r), r.g
    sid = "e2e-r5-fight%d" % health
    r.cheats(GodMode=True, NoEnemies=False)
    r.set("deaths", "_choiceCfg.Value", "GameDeath")   # a restart of the spot on death would begin the count below again
    y = on_place(r)

    def prepare(r):
        attackers(r, f, y)
        end = time.time() + 20   # captured beside him, so that they would hit in the wait
        while nearest(g) > BESIDE:
            if time.time() > end:
                r.stop("no cannibal came within %d m of him for the capture (nearest: %g m): play the step again" % (BESIDE, nearest(g)))
            g.run(*angry(g), "wait 0.2", errors_ok=True)
        return ["set static:Cheats GodMode false", "set player PlayerStats.HealthTarget %d" % health, "set player PlayerStats.Health %d" % health]
    make_state(r, sid, (f.X, y, f.Z), prepare=prepare, health=health)
    stand, moved, hits, died, near = [], [], 0, 0, []
    try:
        for n in range(12):
            if n >= 5 and len([d for d in near if d <= BESIDE]) >= 5:   # five waits with one beside him, more only until then
                break
            # deaths since this wait began, by the plugin's own note of the count at its start; between two waits he is
            # free, and safe in god mode: at 40 health one hit there would kill him
            b = g.run("set static:Cheats GodMode false", "restart " + sid, "wait 1", HEALTH, HITS % g.mod("practicerun"), DEATHS,
                      "get %s %s._holdDeaths" % (e2e.PLUGIN, g.mod("practicerun")), timeout=240)
            died += int(f.number(b[5]) - f.number(b[6]))
            b = b[3:5]
            stand.append(f.number(b[0]))
            hits += int(f.number(b[1]))
            near.append(nearest(g))
            b = g.run("axis Vertical 1 0.1", "wait 0.05", HEALTH, "set static:Cheats GodMode true")
            moved.append(f.number(b[-2]))
        r.read("captured at %d health: health while the world stands, %d RESTARTs" % (health, len(stand)), "%d each time" % health, stand,
               lambda v: len(v) >= 5 and all(abs(h - health) < 1 for h in v))
        r.read("captured at %d health: health at the first move" % health, "%d each time" % health, moved,
               lambda v: len(v) >= 5 and all(abs(h - health) < 1 for h in v))
        # without attackers beside him the lines above prove nothing; that these ones hit is seen after the move and with the option off
        beside = len([d for d in near if d <= BESIDE])
        r.read("captured at %d health: waits with a cannibal within %d m (nearest in each: %s)" % (health, BESIDE, ", ".join("%g" % d for d in near)),
               "5 or more", beside if beside >= 5 else None, lambda v: v >= 5)
        r.read("captured at %d health: hits that took health in the %d waits (none lands since T-2513)" % (health, len(stand)), "0", hits, lambda v: v == 0)
        if health == 100:
            g.run("set static:Cheats GodMode false")
            r.read("and he can be hurt again after the first move", "under 100 within 15 s", hurt(g, health), lambda v: v < health)
        r.read("captured at %d health: deaths in the %d waits" % (health, len(stand)), "0", died, lambda v: v == 0)
    finally:
        g.run("set static:Cheats GodMode true")
    return sid


def hurt(g, health, seconds=15, near=False):
    """His health once it fell under `health`, else as it is after the time (`near`: or once no cannibal is left)."""
    end, came, seen = time.time() + seconds, time.time() + 10, False   # they stand there 3 to 4 s after the call
    while True:
        there = near and bool(cannibals(g))
        seen = seen or there
        gone = near and not there and (seen or time.time() > came)
        b = g.run(*angry(g), HEALTH, errors_ok=True)[-1]
        now = float(e2e.parse_value(b.lines[0]).split()[0])
        if now < health - 0.5 or time.time() > end or gone:
            return now
        time.sleep(0.15)


def fights(r):
    sid = fight(r, 100)
    fight(r, 40)
    f, g = first(r), r.g
    old_hold(r)
    low, back = [], 0
    try:
        for _ in range(3):
            g.run("set static:Cheats GodMode false", "restart " + sid, timeout=240)
            low.append(hurt(g, 100, 6))
            g.run("set static:Cheats GodMode true")
            back += int(f.number(g.run(HITS % g.mod("practicerun"))[0]))
    finally:
        g.run("set static:Cheats GodMode true")
        g.run("restart " + sid, timeout=240)   # alive again for the next step, if they killed him
    r.read("option off: the lowest health in 3 waits", "under 100, he is hurt as before", min(low), lambda v: v < 100)
    r.read("option off: hits put back in them", "0", back, lambda v: v == 0)


def old_hold(r):
    """[Runs] HoldFreezesWorld off until the step ends: only he is held. Read once by the plugin on the first wait."""
    r.set("practicerun", "_holdWorldCfg.Value", "false")


def load_wait(r, sid):
    """A RESTART through a Full load: (seconds of the game's own clock from the load's end to the world's stop, None if it
    went on; the hands' line; whether the world stands)."""
    f, mark = first(r), r.mark()
    now, pace = "get static:UnityEngine.Time realtimeSinceStartup", "get static:UnityEngine.Time timeScale"
    b = r.g.run("restart " + sid, *[now, pace, "wait 0.03"] * 140, timeout=300)[1:]
    # about 5.5 s, past the 3 s of the fault, read every 0.04 s; a longer batch does not fit on a command line
    at = [f.number(x) for x in b[::3]]
    still = [t for t, x in zip(at, b[1::3]) if f.number(x) == 0]
    m = re.search(ARMS, r.said(mark))
    return (round(still[0] - at[0], 2) if still else None), (m.group(1).strip() if m else None), bool(still)


def lighter(r):
    f, g = first(r), r.g
    r.cheats(GodMode=True, NoEnemies=False)   # step 4's cannibals are still about; NoEnemies on, with enemies in the state, the world would not wait (pc-2026-12-23-tester-1bl)
    y = on_place(r)
    here = (f.X, y, f.Z)
    make_state(r, "e2e-r5-lit", here, hands=True, lighter=True, load=True)
    for i in range(3):
        gap, line, stood = load_wait(r, "e2e-r5-lit")
        late = re.search(r"came up ([\d.]+) s later", line or "")
        r.read("Full load %d, lighter and axe: the hands' line" % (i + 1), "both named, up within 0.6 s, not 'after 3 s'", line,
               lambda v: "Lighter" in v and "Axe" in v and "after 3 s" not in v and (not late or float(late.group(1)) <= 0.6))
        r.read("Full load %d: the world stops after the load" % (i + 1), "within %g s" % STOPS_LIT, gap, lambda v: v <= STOPS_LIT)
        b = g.run(HAND, LIGHTER_HELD)
        r.read("Full load %d: right hand, left hand in the wait" % (i + 1), "80, 48", ", ".join(str(value(x)) for x in b),
               lambda v: v == "80, 48")
        r.look("Full load %d, in the wait: the lighter in view and burning, the axe in the hand" % (i + 1), r.shot("lit%d" % (i + 1)),
               crop=MIDDLE)
    f.move(g)

    make_state(r, "e2e-r5-axe", here, hands=True, load=True)
    gap, line, stood = load_wait(r, "e2e-r5-axe")
    r.read("only the axe: no stall of 3 s", "'after 3 s' not said, the world stops within %g s" % STOPS,
           [line, gap] if line and gap is not None else None, lambda v: "after 3 s" not in v[0] and v[1] <= STOPS)
    make_state(r, "e2e-r5-empty", here, hands=True, axe=False, load=True)
    if value(g.run(HAND)[0]) in (AXE, LIGHTER):
        r.stop("the hands were not empty for the third state")
    gap, line, stood = load_wait(r, "e2e-r5-empty")
    r.read("empty hands: the world waits, no stall of 3 s", "'after 3 s' not said, the world stops within %g s" % STOPS,
           [line or "no hands' line", gap] if gap is not None else None, lambda v: "after 3 s" not in v[0] and v[1] <= STOPS)

    old_hold(r)
    gap, line, stood = load_wait(r, "e2e-r5-lit")
    g.run("wait 2")
    r.read("option off: the world in the wait", "goes on (no 'the world waits' line, time scale 1)", [stood, f.where(g)[3]],
           lambda v: v == [False, 1.0])
    r.look("option off, in the wait: lighter and axe in the hands", r.shot("litoff"), crop=MIDDLE)


# --- step 7: the EDIT page --------------------------------------------------------------------------


def edit_page(r, sid, row):
    """Practice > LOCAL, the spot picked, EDIT, with a row open: -2 the clock, 0.. a checkpoint, None none."""
    g = r.g
    p = "%s %s" % (e2e.PLUGIN, g.mod("practice"))
    g.run("tab practice", "wait 0.3", "set %s._page Local" % p, "select " + sid, "wait 0.2", "set %s._view Edit" % p, "wait 0.4")
    if row is not None:
        g.run("set %s._edOpen %d" % (p, row), "wait 0.4")
    now = [g.get(e2e.PLUGIN, g.mod("practice") + "." + n) for n in ("_page", "_view", "_edOpen")]
    if now[:2] != ["Local", "Edit"] or (row is not None and now[2] != str(row)):
        r.stop("the EDIT page did not open on that row (page, view, row: %s)" % now)


def words(g, field):
    """The words of a Kind list, as the page draws them."""
    cls = "static:ForestOverlay.Modules.PracticeModule"
    m = re.search(r"\[(\d+)\]", g.get(cls, field))
    return [g.get(cls, "%s[%d].text" % (field, i)) for i in range(int(m.group(1)))] if m else None


def edit_rows(r):
    f, g = first(r), r.g
    y = on_place(r)
    e2e.segments(r.context(), f.spot("e2e-r5-key", f.X, y + 0.1, f.Z, more="check    = manual\nsplit    = Old key") +
                 f.spot("e2e-r5-item", f.X, y + 0.1, f.Z, more="check    = item 80 change\nsplit    = Item"))
    r.window(1024, 768)
    edit_page(r, "e2e-r5-key", None)
    r.look("1024x768, the Clock row: CLOCK, STARTS ON FIRST INPUT beside it, whole", r.shot("clock1024"))
    edit_page(r, "e2e-r5-key", -2)
    r.look("1024x768, the Clock row open: no text cut, the kinds FIRST INPUT, ITEM, EVENT", r.shot("clockopen1024"))
    edit_page(r, "e2e-r5-item", 0)
    r.look("1024x768, a checkpoint open: the kinds ITEM and EVENT only", r.shot("check1024"))
    r.read("the clock's kinds", "FIRST INPUT, ITEM, EVENT", words(g, "ClockKindWords"),
           lambda v: [w.upper() for w in v] == ["FIRST INPUT", "ITEM", "EVENT"])
    r.read("a checkpoint's kinds", "ITEM, EVENT", words(g, "SplitKindWords"), lambda v: [w.upper() for w in v] == ["ITEM", "EVENT"])

    # an old spot with a key checkpoint: the split key (run.manualSplit's own action) still splits it
    g.run("tab close", "select e2e-r5-key", "restart e2e-r5-key", "wait 0.5", timeout=200)
    clock = f.move(g)[2]
    if clock <= 0:
        r.stop("the clock did not start with the first move")
    g.run("call %s %s._timer.ManualAdvance" % (e2e.PLUGIN, g.mod("practicerun")), "wait 0.5")
    r.read("an old spot's key checkpoint after the split key's action: the timer's state", "split 1 (manual)",
           g.get(e2e.PLUGIN, g.mod("practicerun") + "._timer.Status"), lambda v: v == "split 1 (manual)")


# --- with real input, no other game open -------------------------------------------------------------


def clicks(r):
    """RESTART by the mouse on Practice > LOCAL, by the real key with ONLINE open, ESC out of a WATCH."""
    f, g = first(r), r.g
    t = r.context()
    r.window(1920, 1080)
    y = on_place(r)
    here = (f.X, y + 0.1, f.Z)
    e2e.segments(t, f.spot("e2e-r5-click", *here))
    for what, page, send in (("RESTART clicked on LOCAL", "Local", ("click", 0, 1766, 1022)), ("F7 with ONLINE open", "Online", ("key", 0, "41", 0.05))):
        f.finish(t, "e2e-r5-click")
        g.run("tab practice", "wait 0.3", "set %s %s._page %s" % (e2e.PLUGIN, g.mod("practice"), page), "wait 0.4")
        r.shot("before-" + page)
        r.real(*send)
        time.sleep(1.2)
        if not f.holding(g):
            r.look("%s: nothing was restarted. Is the button at (1766, 1022), the restart key F7?" % what, "before-" + page)
            r.stop("%s started no restart" % what)
        man, body, cam, scale = f.where(g)
        r.read("%s, nothing touched: camera, body, player from the spawn, time scale" % what, "0.3 m at the most, 0",
               [round(f.level(p, here), 2) for p in (cam, body, man)] + [scale], lambda v: max(v[:3]) <= f.LEVEL and v[3] == 0)
        r.read("%s: the finish card" % what, "gone", up(f.card(g)), lambda v: v == "gone")
        r.look("%s: the picture 1 s later" % what, r.shot("after-" + page))
    r.real("key", 0, "11", 0.8)
    r.read("W, a real key: the clock", "runs", f.number(g.run("get " + f.path(g, "_timer.Run.Recorder.Elapsed"))[0]), lambda v: v > 0)

    f.finish(t, "e2e-r5-click")
    g.run("call %s %s.WatchFinishedRun" % (e2e.PLUGIN, g.mod("practicerun")), "wait 3")
    on = "get " + f.path(g, "_camOn")
    if value(g.run(on)[0]) != "True":
        r.stop("WATCH of the finished run did not start")
    r.real("key", 0, "01", 0.05)
    time.sleep(1.5)
    r.read("ESC, a real key: the replay", "over", "over" if value(g.run(on)[0]) == "False" else "still on", lambda v: v == "over")
    r.look("after ESC out of WATCH: he stands where he was before it, the finish card as it was", r.shot("watch-esc"))


def in_the_world(r):
    """EDIT IN THE WORLD on the Clock row's zone, the zone behind him: the view turns to it."""
    f, g = first(r), r.g
    r.window(1920, 1080)
    y = on_place(r)
    zone = (f.X - 9, y, f.Z)   # he looks east, the start zone is in the west: open ground, in the east a bush hides it
    e2e.segments(r.context(), f.spot("e2e-r5-zone", f.X, y + 0.1, f.Z, yaw=90, start="zone %.2f %.2f %.2f 3" % zone))
    g.run("select e2e-r5-zone", "go e2e-r5-zone", "wait 1")
    edit_page(r, "e2e-r5-zone", -2)
    r.shot("world-row")
    ed = g.mod("zoneeditor")
    r.undo("call %s %s.Leave \"the round is over\"" % (e2e.PLUGIN, ed))
    r.real("click", 0, 1639, 446)
    time.sleep(1)
    if g.get(e2e.PLUGIN, ed + "._active") != "True":
        r.look("EDIT IN THE WORLD was clicked at (1639, 446) and nothing opened: is the row there?", "world-row")
        r.stop("the zone editor did not open")
    b = g.run("get %s %s._cam.Camera.transform.position" % (e2e.PLUGIN, ed), "get %s %s._cam.Camera.transform.eulerAngles" % (e2e.PLUGIN, ed))
    at, turn = f.vec(b[0]), f.vec(b[1])
    want = math.degrees(math.atan2(zone[0] - at[0], zone[2] - at[2])) % 360
    off = abs((turn[1] - want + 180) % 360 - 180)
    r.read("EDIT IN THE WORLD: the view's angle off the start zone", "15 degrees at the most", round(off, 1), lambda v: v <= 15)
    r.look("the start zone in the middle of the view", r.shot("world"))


def frames(r):
    """The 121 ms frame in the first walk after an edit of the spot file: with zones and without, three times each."""
    f, g = first(r), r.g
    y = on_place(r)
    here = (f.X, y + 0.1, f.Z)
    zones = "".join("check    = box %d %.2f %.2f 1 6 1.2\nsplit    = Z%d\n" % (x, y + 2, z, i)
                    for i, (x, z) in enumerate(((645, f.Z), (642, f.Z + 1.5), (639, f.Z - 1.9))))
    spikes = "call static:ForestOverlay.Game.FrameTimer Spikes"
    worst = {"zones": [], "plain": []}
    said = []
    for i in range(3):
        for kind, more in (("plain", ""), ("zones", zones)):
            sid = "e2e-r5-%s%d" % (kind, i)
            e2e.segments(r.context(), f.spot(sid, *here, end=632, more=more))   # the edit: the list is read again
            g.run("select " + sid, "restart " + sid, "wait 1", timeout=200)
            for walk in (1, 2):
                if walk == 2:
                    g.run("restart " + sid, "wait 1", timeout=200)
                b = g.run(spikes, "get static:UnityEngine.Time frameCount", "axis Vertical 1 5", "wait 5.2", spikes, timeout=60)
                text = " ".join(b[-1].lines)
                if "frame(s) of" not in text:
                    r.stop("the frame list did not answer: %s" % text)
                start = int(f.number(b[1]))
                long = [(int(ms), int(n) - start) for ms, n in re.findall(r"(\d+) ms \(frame (\d+)", text)]
                if walk == 1:
                    worst[kind].append(max([ms for ms, _ in long] or [0]))
                said.append("%s, edit %d, walk %d: %s" % (kind, i + 1, walk, ", ".join("%d ms at frame %d" % l for l in long) or "none"))
    print("\n".join(said))
    for line in said:
        if not line.endswith("none"):
            r.say("         " + line)
    r.read("frames of 25 ms and more in the first walk after an edit: worst with zones, without", "with zones under 50 ms, or no worse than without",
           [worst["zones"], worst["plain"]], lambda v: max(v[0]) < 50 or max(v[0]) <= 1.25 * max(v[1]))


LEFT = {"T-1355": "a start captured on a rope (round 4, step 7r)"}

STEPS = [
    ("3", "RESTART: the picture is at the spawn at once", ["T-1355"], picture, False),
    ("3s", "RESTART with a start state", ["T-1355", "T-1271"], start_states, False),
    # 4 before 4l: after a Full load the spawner gave no cannibal
    ("4", "attackers beside him in the wait", ["T-1271"], fights, False),
    ("4l", "lighter and axe after a Full load", ["T-1418", "T-1271"], lighter, False),
    ("7", "EDIT at 1024x768: the Clock row, the kinds, an old key checkpoint", ["T-1359", "T-1356", "T-1340"], edit_rows, False),
    ("3c", "RESTART by the mouse and the real key, ESC out of WATCH", ["T-1355"], clicks, True),
    ("7w", "EDIT IN THE WORLD with the zone behind him", ["T-1421"], in_the_world, True),
    ("5", "frame times with zones", ["T-1348"], frames, True),
]
