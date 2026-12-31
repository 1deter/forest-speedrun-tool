"""Round 2 of the test plan (final-test-plan.md): an official run from a new game, from PLAY to its replay. Played by
scripts/play-round.py, the run file alone, a local website; the practice file only for step 7. The run ends when a timed
bomb is crafted, so that everything before it is in one run."""
import re
import shutil
import threading
import time

import e2e

NAME = "a run from a new game"
FILES = "run"
START = "title"
PRACTICE = ("7",)

CAT, OTHER = "zz-two", "zz-door"
_NEW = "difficulty = normal\nversion = 0\nstart = newgame\ncreative = any\nstatus = published\nclock = control\n"
SITE = {CAT: "name = ZZ Two\n" + _NEW + "end = event crafted-bomb-timed",
        OTHER: "name = ZZ Door\n" + _NEW + "end = event cave-enter"}
SPAWN = "planecrashPos3"

ME = "static:TheForest.Utils.LocalPlayer"
HAND = ME + " Inventory.RightHand._itemId"
AXE, ROCK = 80, 53
CRAFTED_AXE, BOMB = (57, 53, 54), (31, 91, 37, 41, 280)   # a stick, a rock, a rope; what a timed bomb takes
MADE = {CRAFTED_AXE: 87, BOMB: 29}
LISTED = (88, 63)                                         # the modern axe and the pedometer, both on the 100% list
F7 = "41"
TOP_LEFT, CODE, BOTTOM_LEFT, MENU_END = (0, 0, 0.4, 0.3), (0.35, 0, 0.65, 0.2), (0, 0.6, 0.4, 1), (0.5, 0.75, 1, 1)
CAPS = (0.31, 0.55, 0.69, 0.95)

T = {}      # what step 3 did, at the run's own times: step 7 looks there


def menus(r):
    return r.shared("01_run_menus")


def mode(r, field):
    return r.g.get(e2e.PLUGIN, r.g.mod("runmode") + "." + field).strip('"')


def is_open(r):
    return mode(r, "_attemptOpen") == "True"


def running(r):
    return is_open(r) and r.g.get(e2e.PLUGIN, r.g.mod("runtimer") + ".Run.Recorder.State") == "Running"


def elapsed(r):
    return float(r.g.get(e2e.PLUGIN, r.g.mod("runtimer") + ".Run.Recorder.Elapsed"))


def attempt(r):
    return int(mode(r, "Ctx.Run.Attempt"))


def covered(r):
    cover = r.g.run(*["get %s %s.Ctx.RunStart.%s" % (e2e.PLUGIN, r.g.mod("runmode"), f) for f in ("CoverNow", "GameLoadingShown")])
    return "True" in [e2e.parse_value(b.lines[0]) for b in cover]


def free(r):
    """No run open: `newrun` picks no category while one is. An abort before the clock runs only arms the run again."""
    if not is_open(r):
        return
    state = lambda: r.g.get(e2e.PLUGIN, r.g.mod("runtimer") + ".Run.Recorder.State")
    if state() != "Running":
        r.g.run("axis Vertical 1 0.3", "wait 0.5")
        r.until("the clock of the run that is open", lambda: state() == "Running", 10)
    r.g.run("call %s %s.AbortRun" % (e2e.PLUGIN, r.g.mod("runtimer")), "wait 0.6")
    r.until("the end of the run that was open", lambda: not is_open(r), 10)


def ask(r, cat=CAT):
    free(r)
    r.g.run("newrun %s Normal %s" % (cat, SPAWN), timeout=240)


def start(r, cat=CAT):
    ask(r, cat)
    r.until("the run of " + cat, lambda: running(r) and not covered(r), 240)


def going(r):
    """The run of the step before, or a new one."""
    if not running(r) or mode(r, "PickedCategory.Id") != CAT:
        start(r)


def facing(r):
    return [float(v) for v in re.findall(r"-?[\d.]+", r.g.get("camera", "Transform.eulerAngles"))[:2]]


def turned(a, b):
    return max(abs((x - y + 180) % 360 - 180) for x, y in zip(a, b))


def told(b):
    """The number a call answered with, or None."""
    m = re.search(r"(-?\d+)\s*$", "\n".join(b.lines))
    return int(m.group(1)) if m else None


def on_mat(r):
    """How many kinds of thing lie on the mat, or None."""
    n = r.g.get(ME, "Inventory._craftingCog.Ingredients.Count")
    return int(n) if re.match(r"\d+$", n or "") else None


def clear_mat(r):
    """What the last craft made still lies on the mat: back into the bag with it."""
    cog = "call %s Inventory._craftingCog." % ME
    r.g.run(cog + "Close")
    if on_mat(r):
        r.g.run(cog + "IngredientCleanUp", "wait 0.4", errors_ok=True)


def craft(r, items, room=False):
    """`room`: one of what is made leaves a full bag first, since a bag that is full of it may be why the
    game takes no recipe (round 26 on 2026-12-31: the second bomb; not proved)."""
    cog, made = "call %s Inventory._craftingCog." % ME, MADE.get(items)
    clear_mat(r)
    left = on_mat(r)
    bag = lambda: [told(b) for b in r.g.run("call %s Inventory.AmountOf %d false" % (ME, made), "call %s Inventory.GetMaxAmountOf %d" % (ME, made))] if made else None
    had = bag()
    if room and had and None not in had and had[0] >= had[1]:
        r.g.run("call %s Inventory.RemoveItem %d 1 true false" % (ME, made), "wait 0.3")
        had = bag()
    given = r.g.run(*["call %s Inventory.AddItem %d 1 true false null" % (ME, i) for i in items], "wait 0.3")
    r.g.run(*[cog + "Add %d 1 null" % i for i in items], cog + "CheckForValidRecipe")
    if r.g.get(ME, "Inventory._craftingCog.CanCraft") != "True":
        lies = on_mat(r)
        clear_mat(r)   # nothing of it stays for the next craft: not on the mat, and not in the bag either
        r.g.run(*["call %s Inventory.RemoveItem %d 1 true false" % (ME, i) for i, b in zip(items, given) if "\n".join(b.lines).rstrip().endswith("True")], "wait 0.3")
        return r.stop("the mat does not take %s as a recipe: %s kind(s) on it before, %s with them; in the bag and at most of what it makes: %s" % (items, left, lies, had))
    at = elapsed(r) if running(r) else None   # the moment of the craft: laying the things out takes over a second
    r.g.run(cog + "DoCraft", "wait 0.8")
    return at


# --- the start -------------------------------------------------------------------------------------


def cover(r):
    ask(r)
    r.until("the cover", lambda: covered(r), 20)
    shots, end = [], time.time() + 240
    while covered(r):
        if time.time() > end:
            r.stop("the cover is still up after 240 s")
        if len(shots) < 30:
            shots.append(r.shot("cover%02d" % len(shots)))
        time.sleep(1)
    r.until("the run", lambda: running(r), 60)
    after = r.shot("control")
    if len(shots) < 3:
        r.stop("only %d picture(s) of the cover" % len(shots))
    some = [shots[int(i * (len(shots) - 1) / 4)] for i in range(5)]
    r.look("the start in five pictures, first to last, then control: one steady loading screen, its logo fuller each time, none black",
           *(list(dict.fromkeys(some)) + [after]))


def first_minute(r):
    going(r)
    r.g.run("wait 6")   # ATTEMPT n STARTED lies over the code box until then
    r.look("top left: FOREST OVERLAY in its fixed look, the version readable", r.shot("title"), crop=TOP_LEFT)
    r.look("the code box, top centre: under the code NOT VALID, for the bridge is on (a clean run shows the code alone)", "title", crop=CODE)
    r.look("bottom left: no orange RUN MODE line", r.shot("messages"), crop=BOTTOM_LEFT)
    count = lambda: int(re.search(r"returned (\d+)", "\n".join(
        r.g.run("call %s %s.FoundNow" % (e2e.PLUGIN, r.g.mod("collectibles")))[0].lines)).group(1))
    r.g.run("wait 1.5")
    before = count()
    T["taken"] = elapsed(r)
    r.g.run(*["call %s Inventory.AddItem %d 1 true false null" % (ME, i) for i in LISTED], "wait 0.7")
    r.shot("taken")
    r.g.run("wait 2")
    r.read("the 100% list after two items of it", "two more than %d" % before, count(), lambda v: v == before + 2)


# --- what the run records ----------------------------------------------------------------------------


def record(r):
    going(r)
    g = r.g

    def at(name, *lines):
        b = g.run("get %s %s.Run.Recorder.Elapsed" % (e2e.PLUGIN, g.mod("runtimer")), *lines)   # in one go: the key goes down in the next frame
        T[name] = float(e2e.parse_value(b[0].lines[0]))
    at("walk", "axis Vertical 1 1.5", "press Run 60", "wait 1.6")
    at("jump", "press Jump 60", "wait 1.4")   # held, so a picture of the replay can meet it
    at("crouch", "press Crouch 60", "wait 1.4")
    g.run("call %s Inventory.Equip %d false" % (ME, AXE), "wait 1.2")
    at("swing", "press Fire1 60", "wait 1.5")
    # a rock on key 2: the bag's own writer, for an item of an array can't be set (game-notes.md, quick-select slots)
    g.run("call %s Inventory.AddItem %d 1 true false null" % (ME, ROCK))
    mats = re.findall(r"(?m)^(#-?\d+)", "\n".join(g.run("type QuickSelectCombine all")[0].lines))
    mats = [m for m in mats if g.get(m, "QuickSelectCombine._isCraft") == "False"]
    if not mats:
        r.stop("the bag's quick select mat was not found")
    g.run("set %s QuickSelectCombine._combiningItemId %d" % (mats[0], ROCK), "call %s QuickSelectCombine.SetItemAsQuickSlot 1" % mats[0], "wait 0.5")
    r.read("key 2 of the quick slots after a rock was put on it", str(ROCK), g.get(ME, "Inventory._quickSelectItemIds[1]"), lambda v: v == str(ROCK))
    at("slot", "press ItemSlot2 60", "wait 1.2")
    r.read("its key pressed: the hand", str(ROCK), g.get(*HAND.split(" ")), lambda v: v == str(ROCK))
    at("pause", "press Esc", "wait 1")
    r.read("the pause menu", "open", str(menus(r).paused(r)), lambda v: v == "True")
    g.run("wait 4", "call static:ForestOverlay.Game.MenuClose IfOpen", "wait 1")
    T["craft"] = craft(r, CRAFTED_AXE)
    r.shot("crafted")
    g.run("wait 2")


def number(text, what):
    m = re.search(r"([\d.]+) " + what, text)
    return float(m.group(1)) if m else None


def finish(r):
    going(r)
    if "craft" not in T:
        record(r)
    kept = e2e.CONFIG / "runs" / ("newgame-" + CAT)
    before = set(kept.glob("*")) if kept.exists() else set()
    mark = r.mark()
    craft(r, BOMB)
    r.until("the run's end", lambda: r.g.get(e2e.PLUGIN, r.g.mod("runresults") + "._resultsOpen") == "True", 20)
    r.g.run("wait 1.5")
    r.look("the finish screen of an official run: HIDE with a thin light edge round its key, no RESTART", r.shot("finish"), crop=(0.32, 0.12, 0.68, 0.42))
    said = r.said(mark)
    keys = [number(said, w) for w in (r"key change\(s\)", r"quick slot change\(s\)", r"thing\(s\) that happened")]
    r.read("what the run recorded: key changes, quick slots, things that happened", "all above 0", None if None in keys else keys, lambda v: min(v) > 0)
    r.read("the longest reading in a frame, ms", "under 1", number(said, "ms at the most"), lambda v: v < 1)
    new = lambda: [p for p in kept.glob("*") if p not in before and p.suffix in (".run", ".fpk")] if kept.exists() else []
    r.until("the run's file", new, 15)
    file = max(new(), key=lambda p: p.stat().st_mtime)
    shutil.copy2(file, r.folder / ("watched" + file.suffix))
    e2e.to_title(r.context())
    r.g.run("wait 2")
    r.look("the title screen: the overlay's version beside BUILD ID, bottom right", r.shot("build"), crop=MENU_END)
    r.look("the title screen after a finished run: no title line, code or timer, the version alone", "build")


# --- between runs, a load -----------------------------------------------------------------------------


def aborts(r):
    timer = r.g.mod("runtimer")
    abort = "call %s %s.AbortRun" % (e2e.PLUGIN, timer)
    r.set("mainwindow", (r.shared("06_timer").binding(r, "run.startNewGame") or "") + ".Entry.Value", "F7")   # a runner's own install may have it elsewhere
    start(r)
    r.g.run("wait 1", abort, "wait 0.6")
    r.read("aborted: a run open, the line under the code", "False, F7 STARTS A NEW RUN", [mode(r, "_attemptOpen"), mode(r, "_codeSub.text")],
           lambda v: v == ["False", "F7 STARTS A NEW RUN"])
    r.look("the notice of the abort", r.shot("aborted"))
    r.g.run("wait 6")
    r.look("the code box between two runs, the notice gone", r.shot("between"), crop=CODE)
    mark = r.mark()
    r.g.run(abort, "wait 0.6")
    r.look("aborted once more: RUN OVER", r.shot("over"))
    r.read("what the timer says then", "The run is over ...", r.g.get(e2e.PLUGIN, timer + ".Status").strip('"'), lambda v: v.startswith("The run is over"))
    r.read("'aborted by the runner' in the log for it", "none", "aborted by the runner" in r.said(mark), lambda v: v is False)
    start(r)
    m = menus(r)
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5")
    m.open_runs(r)
    if m.tab(r, "_nav.OnList") == "True":   # F2 opens on the list: from there to the run's own page
        m.call(r, "OpenCategory", "@%s::%s" % (e2e.PLUGIN, r.g.mod("runmode") + ".PickedCategory"))
    if m.tab(r, "_nav.OnList") != "False" or not is_open(r):
        r.stop("the run's page is not up in an open run")
    r.look("bottom right RESTART RUN, no ENTER key beside it", r.shot("restart"), crop=MENU_END)


def loading(r):
    return r.g.get("static:ForestOverlay.Game.GameLoading", "Now") == "True"


def load_save(r, name):
    """The save put on by the deaths' own loader, from inside a game; ends with the picture `name` of its loading screen. The
    slot list was looked at before, at the title screen."""
    r.g.run("set static:TheForest.Utils.GameSetup Slot %d" % e2e.SLOT)
    said = "\n".join(r.g.run("call %s %s._loader.LoadSlotWithoutMenu" % (e2e.PLUGIN, r.g.mod("deaths")))[0].lines)
    if "returned" in said and "null" not in said:
        r.stop("the save did not load: " + said[-160:])
    r.until("the loading screen", lambda: loading(r), 15)
    # the first moment still shows the old game's last frame: the picture that counts is of the loading screen
    r.g.run("wait 1.5")
    r.shot(name)
    if not loading(r):
        r.stop("the picture is not of a load: it was over before")


def look_first(r):
    free(r)
    if e2e.in_game(r.g):
        e2e.to_title(r.context())
    e2e.look_first(r.g)


def load_inside(r):
    """A save loaded while a run is open: the one load an attempt stays open over. A death's own reload can't show it, the
    attempt ends at the death (T-0554). The tool ends the run once the save is in (a game loaded outside the run)."""
    look_first(r)
    r.set("inputs", "_onlyPressed.Value", "false")   # the keys not held too
    inputs = "%s.%s" % (r.g.mod("inputs"), "ElementOn")
    if r.g.get(e2e.PLUGIN, inputs) != "True":     # one more piece of the HUD, to see it go
        r.undo("call %s %s.SetElementOn false" % (e2e.PLUGIN, r.g.mod("inputs")))
        r.g.run("call %s %s.SetElementOn true" % (e2e.PLUGIN, r.g.mod("inputs")))
    start(r, OTHER)
    r.g.run("wait 8")     # the notice of the start is gone
    r.look("the run before the load: the title line, the code, the timer and the INPUTS piece", r.shot("load-before"))
    load_save(r, "load")
    if not is_open(r):
        r.stop("the run ended before the picture")
    r.look("a save loading in an open run: the game's logo and LOADING, over it the title line, the code and the timer, not INPUTS and nothing else", "load")
    r.until("the end of the load", lambda: not loading(r) and e2e.in_game(r.g), 120)
    r.g.run("wait 2")
    r.look("after the load, the save's game: is a code or a timer still up", r.shot("loaded"))
    r.read("after it: a run open", "False (the save is not the run's game)", str(is_open(r)), lambda v: v == "False")
    e2e.to_title(r.context())
    r.g.run("wait 1")
    r.look("the title screen, no run open: neither code nor timer", r.shot("title-none"))


def load_after(r):
    """A finished run, then a save loaded, then the title screen: the run is over, so nothing of the HUD on either."""
    look_first(r)
    start(r)
    craft(r, BOMB)
    r.until("the run's end", lambda: r.g.get(e2e.PLUGIN, r.g.mod("runresults") + "._resultsOpen") == "True", 20)
    r.g.run("wait 1.5")
    r.read("the run finished: a run open", "False", str(is_open(r)), lambda v: v == "False")
    r.shot("finished")
    load_save(r, "load-finished")
    r.look("a run finished, then a save loading: over the game's logo and LOADING no title line, code, timer or finish screen", "finished", "load-finished")
    r.until("the end of the load", lambda: not loading(r) and e2e.in_game(r.g), 120)
    e2e.to_title(r.context())


# --- real mouse and keys ---------------------------------------------------------------------------


def mouse(r):
    start(r)
    still = facing(r)
    ask(r)
    r.until("the cover", lambda: covered(r), 20)
    moves = 0
    while covered(r) and moves < 200:
        r.real("move", 0, 20, 25 if moves % 4 < 3 else -10, 6, 0.01)
        moves += 1
    r.until("the run", lambda: running(r), 60)
    now = facing(r)
    r.read("the camera at control, the mouse moved %d times under the cover: pitch, yaw against a start without it" % moves,
           "%.0f, %.0f, 2 degrees at the most" % tuple(still), now, lambda v: moves > 3 and turned(v, still) <= 2)


def restart_key(r):
    """T-0516: a tap restarts before 30 s, does nothing after it, a hold does."""
    keys = r.g.mod("mainwindow") + ".Host.Hotkeys."
    after = float(r.g.get(e2e.PLUGIN, keys + "HoldAfterSeconds.Value"))
    start(r)
    free(r)   # the key starts the picked spawn: `newrun` picks none, and none can be picked in an open run
    r.g.run("call %s %s.SetSpawn %s" % (e2e.PLUGIN, r.g.mod("runmode"), SPAWN), "wait 0.3")
    start(r)
    n = attempt(r)
    if elapsed(r) > after - 5:
        r.stop("the clock is past the limit of %.0f s already" % after)
    r.real("key", 0, F7, 0.08)
    r.until("the next run after a tap", lambda: attempt(r) > n and running(r), 240)
    r.read("a tap before %.0f s: the run's number" % after, "above %d" % n, attempt(r), lambda v: v > n)
    n = attempt(r)
    r.g.run("wait %.1f" % max(0.0, after - elapsed(r) + 2))
    r.real("key", 0, F7, 0.08)
    r.g.run("wait 2")
    r.read("a tap after %.0f s: the run's number, still running" % after, "%d, True" % n, [attempt(r), running(r)], lambda v: v == [n, True])
    r.set("mainwindow", "Host.Hotkeys.HoldSeconds.Value", 2)   # long enough for a picture of the fill
    pressed = []

    def press():
        try:
            r.real("key", 0, F7, 3)
        except Exception as e:   # said by the step, not lost in the thread
            pressed.append(e)
    hold = threading.Thread(target=press)
    hold.start()
    time.sleep(1)
    r.shot("fill")
    hold.join()
    if pressed:
        raise pressed[0]
    r.look("the key held after %.0f s: the fill" % after, "fill")
    r.until("the next run after the hold", lambda: attempt(r) > n, 60)
    r.read("held: the run's number", "above %d" % n, attempt(r), lambda v: v > n)


# --- the replay ------------------------------------------------------------------------------------


def watch(r):
    """The run of steps 2, 3 and 6 as a recording of its own. The practice file is in, in a loaded save."""
    file = sorted(r.folder.glob("watched.*"))
    if not file or "craft" not in T:
        r.stop("the run of step 6 is not there: play 2, 3, 6 and 7 in one go")
    g, m = r.g, r.g.mod("practicerun")
    e2e.load_slot(r.context(), e2e.SLOT)
    r.cheats(NoEnemies=True)
    r.set("practicerun", "_replayInputsCfg.Value", "true")
    r.set("practicerun", "_replayActionsCfg.Value", "true")
    r.set("practicerun", "_barAutoHideCfg.Value", "false")
    here = "%s %s." % (e2e.PLUGIN, m)
    n = g.get(e2e.PLUGIN, m + "._recFiles.Count")
    r.undo("call %s_recFiles.RemoveAt %s" % (here, n))
    g.run("call %s_recFiles.Add %s" % (here, e2e.quote(str(file[0]).replace("\\", "/"))))
    r.undo('call %sEndReplayCamera round' % here)
    g.run("call %sWatchRecording %s" % (here, n))
    r.until("the replay", lambda: g.get(e2e.PLUGIN, m + "._camOn") == "True", 60)

    def jump(at):
        g.run("set %s_clock.Paused true" % here, "set %s_camSnap true" % here, "set %s_clock.T %.3f" % (here, at), "wait 0.8")

    def go(at, wait):
        jump(at)
        g.run("set %s_clock.Paused false" % here, "wait %.2f" % wait, "set %s_clock.Paused true" % here, "wait 0.2")
    marks = []
    for i in range(int(g.get(e2e.PLUGIN, m + "._actions.Count"))):
        b = g.run("get %s_actions[%d].T" % (here, i), "get %s_actions[%d].Upper" % (here, i))
        marks.append((float(e2e.parse_value(b[0].lines[0])), e2e.parse_value(b[1].lines[0]).strip('"')))
    crafts = [t for t, what in marks if "CRAFTED" in what]
    pauses = [t for t, what in marks if "PAUSE" in what]
    r.read("ACTIONS: the crafted axe's time (%s)" % ", ".join("%.1f %s" % x for x in marks), "%.1f" % T["craft"], crafts[0] if crafts else None,
           lambda v: abs(v - T["craft"]) < 1.5)
    r.read("ACTIONS: the pause's time", "%.1f" % T["pause"], pauses[0] if pauses else None, lambda v: abs(v - T["pause"]) < 1.5)
    hand = "_watchRun.Anim.HeldChanges"
    held = []   # what the run itself holds of the hands: (from, item ids)
    for i in range(int(g.get(e2e.PLUGIN, "%s.%s.Count" % (m, hand)))):
        one = "%s.%s[%d]." % (m, hand, i)
        n = int(g.get(e2e.PLUGIN, one + "Ids.Length"))
        held.append((float(g.get(e2e.PLUGIN, one + "T")), [g.get(e2e.PLUGIN, "%sIds[%d]" % (one, j)) for j in range(n)]))
    rock = next((t for t, ids in held if t > T["slot"] - 0.2 and str(ROCK) in ids), None)
    print("the hands as recorded:", held)
    r.read("the run's record of the hands: the rock from", "within 2.5 s after key 2 at %.1f" % T["slot"], rock if rock is not None else "never", lambda v: v != "never" and v - T["slot"] < 2.5)
    # the axe is put away first: the picture is of a moment after the rock came, and before the pause menu
    in_hand = max(1.0, min((rock or 0) + 0.6, T["pause"] - 0.1) - T["slot"])
    for name, late, what in (("walk", 0.8, "the forward key lit"), ("jump", 0.1, "the jump key lit"), ("swing", 0.1, "the mouse button lit, the axe swung"),
                             ("slot", in_hand, "the rock in the hand, by key 2"), ("pause", 1.0, "PAUSED or its mark"), ("craft", 1.0, "the crafted axe listed")):
        go(max(0.0, T[name] + late - 0.4), 0.4)
        r.look("the replay at %.1f s (%s): %s" % (T[name] + late, name, what), r.shot("replay-" + name))
    if "taken" in T:
        g.run("set %s_barAutoHideCfg.Value true" % here)
        go(max(0.0, T["taken"] - 6), 6.7)   # past the time in which the bar tucks itself away
        r.shot("replay-taken")
        r.look("the game's bottom-left lines, the run and its replay: the same", "taken", "replay-taken", crop=BOTTOM_LEFT)


LEFT = {"T-1603": "the recording's own share of a frame (T-1603.md 9)",
        "T-1358": "a passenger and a drawing ticked on the 100% list", "T-1050": "KEY REMAPS: ENTER takes the marked row",
        "T-0866": "the line with the key rebound (round 3, step 5), a run spot's (round 54, step 4)", "T-0779": "Attempts and a cut name (round 48, 3l)",
        "T-1690": "the same marks on a practice spot, each once (T-1690-in-game.md 4)"}

STEPS = [
    ("1", "PLAY: the start's cover", ["T-0949"], cover, False),
    ("2", "the first minute", ["T-0709", "T-0600", "T-0601", "T-1358"], first_minute, False),
    ("3", "keys, a quick slot, the pause menu, a craft", ["T-1079", "T-1690"], record, False),
    ("6", "the finish, then the title screen", ["T-1045", "T-0602", "T-1690", "T-1079", "T-0779"], finish, False),
    ("5", "abort, abort again, Runs in the next run", ["T-0866", "T-0647", "T-1050"], aborts, False),
    ("3l", "a save loaded in an open run", ["T-0779"], load_inside, False),
    ("3f", "a save loaded after a finish", ["T-0779"], load_after, False),
    ("7", "WATCH that run with the practice file", ["T-1690", "T-1603", "T-1079"], watch, False),
    ("1m", "the mouse moved under the cover", ["T-0947"], mouse, True),
    ("4", "the restart key: a tap, a tap after 30 s, a hold", ["T-0516"], restart_key, True),
]
