"""Round 4 of the test plan (final-test-plan.md): run spots, saves and deaths. Played by scripts/play-round.py: the run
file alone on a local website that hands out a run spot of the suite's own save (tests/e2e/states/normal.fosave); the
practice file for the last steps, with round 5's start state captured on a rope (T-1355)."""
import contextlib
import hashlib
import re
import shutil
import time
from pathlib import Path

import e2e

NAME = "run spots, saves and deaths"
FILES = "run"
START = "title"
PRACTICE = ("4p", "7r")

STATE = (Path(__file__).resolve().parents[1] / "e2e" / "states" / "normal.fosave").read_text(encoding="utf-8")
HASH = hashlib.sha256(re.search(r"(?m)^resume = (.*)$", STATE).group(1).strip().encode()).hexdigest()
PLACE = tuple(float(v) for v in re.search(r"(?m)^position = (.*)$", STATE).group(1).split())
END = "end = event crafted-bomb-timed"
_SAVE = "version = 0\nstart = hand\nspot = %s\nstarthash = " + HASH + "\nstatus = published\ndifficulty = any\ncreative = any\n" + END
SITE = {"zz-save": "name = ZZ Save\n" + _SAVE % "s-00000000aaa5",
        "zz-hund": "name = ZZ Hundred\n" + _SAVE % "s-00000000aaa5" + "\nrequires = 100-percent",
        "zz-two": "name = ZZ Two\nversion = 0\nstart = newgame\ndifficulty = normal\ncreative = any\nstatus = published\nclock = control\n" + END}
SPOTS = {"s-00000000aaa5": "ForestOverlay segment 1\nexported = 2026-12-24 08:00:00\nplugin   = website\n\n[segment]\nid       = s-00000000aaa5\n"
                           "name     = zz run save\ncategory = Website\nspawn    = %.2f %.2f %.2f 0.00 0.00\nstart    = event first-input\nend      = event end-button\n"
                           "startstate = %s\n\n[startstate]\n%s" % (PLACE + (HASH, STATE))}
SPAWN = "planecrashPos3"
KILL = "call player PlayerStats.Hit 500 true Physical"
SPOT = "e2e-r4-deaths"
ROPE, ROPE_TOP, ON_IT = "e2e-r4-rope", (489, 57.5, -86), (488.97, 35, -84.92)   # Cave10RopeSection (tasks/notes/T-0065.md)
OFF_ROPE = "call static:TheForest.Utils.LocalPlayer AnimControl.exitClimbMode"
ON_ROPE = "static:TheForest.Utils.LocalPlayer AnimControl.onRope"


def run2(r):
    return r.shared("02_clean_run")


def shared(r):
    return r.shared("run_report")


def clock(r):
    return r.g.get(e2e.PLUGIN, r.g.mod("runtimer") + ".Run.Recorder.State")


def here(r):
    return e2e.parse_vec(r.g.get("player", "Transform.position"))


def ready(r, above, seconds=240):
    """An attempt numbered higher than `above` stands ready at the save's place."""
    r.until("the attempt after %d" % above, lambda: run2(r).attempt(r) > above and run2(r).is_open(r) and e2e.in_game(r.g) and
            not run2(r).loading(r), seconds)
    r.g.run("wait 1.5")


def play(r, cat="zz-save"):
    run2(r).free(r)
    n = run2(r).attempt(r)
    r.g.run("newrun " + cat, timeout=240)
    ready(r, n)
    return run2(r).mode(r, "_attemptId")


def finish(r):
    run2(r).craft(r, run2(r).BOMB)
    r.until("the run's end", lambda: r.g.get(e2e.PLUGIN, r.g.mod("runresults") + "._resultsOpen") == "True", 20)


def events(text, kind):
    """How many such things that happened an attempt's log holds: event|real ms|timer ms|kind|x|y|z|..."""
    return len(re.findall(r"(?m)^event\|[^|]*\|[^|]*\|%s\|" % kind, text))


# --- a run spot -------------------------------------------------------------------------------------


def spot_run(r):
    shared(r).sending(r)
    for n, what in ((1, "PLAY"), (2, "PLAY again after the finish")):
        attempt = play(r)
        r.read(what + ": metres from the save's own place", "under 1.5", e2e.dist(here(r), PLACE), lambda v: v < 1.5)
        r.g.run("wait 1.5")
        r.read(what + ": the clock before the first move", "not running", clock(r), lambda v: v != "Running")
        r.g.run("axis Vertical 1 0.3", "wait 0.4")
        r.read(what + ": the clock after it", "Running", clock(r), lambda v: v == "Running")
        finish(r)
        page = shared(r).on_site(r, attempt)
        checks = page.get("checks")
        r.read(what + ": the site on the category's own rules (its spot and its save)", "nothing broken", None if checks is None else page.get("offRule"),
               lambda v: v == [])
        r.read(what + ": the attempt's spot on the site", "s-00000000aaa5", page.get("spot"), lambda v: v == "s-00000000aaa5")


def no_hold(r):
    play(r)
    r.read("before the first move with the run file alone: the clock, the time scale (only the practice file holds the world)", "not running, 1",
           [clock(r), r.g.get("static:UnityEngine.Time", "timeScale")], lambda v: v[0] != "Running" and float(v[1]) == 1)
    r.by_hand("practice file, if the way is short: a spot that starts on a zipline, in an elevator, at a keypad door, each waiting and then going on (T-1179's verify 5; the rope is 7r)")


def deaths_in_run(r):
    r.set("deaths", "_choiceCfg.Value", "ReloadSave")
    r.cheats(GodMode=False, NoEnemies=True)
    for skip in (True, False):
        r.set("deaths", "_skipMenuCfg.Value", str(skip).lower())
        what = "Skip the title screen %s" % ("on" if skip else "off")
        play(r)
        n = run2(r).attempt(r)
        r.g.run("axis Vertical 1 0.3", "wait 1")
        if clock(r) != "Running":
            r.stop("the clock did not start")
        mark = r.mark()
        r.g.run(KILL)
        ready(r, n)
        said = r.said(mark)
        r.read(what + ", a death: the attempt", "ended by it, the next one open", [bool(re.search(r"attempt %d ended" % n, said)), run2(r).attempt(r)],
               lambda v: v[0] and v[1] == n + 1)
        r.read(what + ": the clock, metres from the save's place", "not running, under 1.5", [clock(r), round(e2e.dist(here(r), PLACE), 2)],
               lambda v: v[0] != "Running" and v[1] < 1.5)
        r.read(what + ": a slot loaded, in the log", "none", len(re.findall(r"Quick-load(?: without|: loading slot)", said)), lambda v: v == 0)


def hunt(r):
    """T-1380's two steps that were left and T-1392's one (tasks/notes/bug-hunt-in-game.md)."""
    g, count = r.g, lambda: int(re.search(r"returned (\d+)", "\n".join(r.g.run("call %s %s.FoundNow" % (e2e.PLUGIN, r.g.mod("collectibles")))[0].lines)).group(1))
    me = shared(r).ME
    shared(r).sending(r)
    r.set("deaths", "_choiceCfg.Value", "ReloadSave")
    r.cheats(GodMode=False, NoEnemies=True)
    run2(r).ask(r, "zz-two")
    r.until("the run", lambda: run2(r).running(r) and not run2(r).covered(r), 240)
    g.run("wait 2")
    fresh = count()
    g.run("call %s Inventory.AddItem 88 1 true false null" % me, "call %s Inventory.AddItem 63 1 true false null" % me, "wait 2")
    taken = count()
    n = run2(r).attempt(r)
    run2(r).ask(r, "zz-two")
    r.until("the next run", lambda: run2(r).attempt(r) > n and run2(r).running(r) and not run2(r).covered(r), 240)
    g.run("wait 2")
    r.read("the 100% list: a new run, two items taken in it, the run after it", "%d, %d, %d" % (fresh, fresh + 2, fresh), [fresh, taken, count()],
           lambda v: v[1] == v[0] + 2 and v[2] == v[0])
    attempt = play(r, "zz-hund")
    g.run("axis Vertical 1 0.3", "wait 0.6")
    finish(r)
    shared(r).on_site(r, attempt)
    code, text = r.site.http("GET", "/api/attempts/%s/log" % attempt, admin=True)
    r.read("a 100% run from a run save: 'hundred' lines in its log", "1", events(text, "hundred") if code == 200 else None, lambda v: v == 1)
    e2e.to_title(r.context())
    # F7 while a death's reload loads (T-1392, T-1560), by the key's own method
    e2e.load_slot(r.context(), e2e.SLOT)
    r.cheats(GodMode=False, NoEnemies=True)
    g.run("wait 6")
    mark, n = r.mark(), run2(r).attempt(r)
    g.run(KILL)
    r.until("the reload of the death", lambda: g.get(e2e.PLUGIN, g.mod("deaths") + ".ReloadPending") == "True", 15)
    r.g.run("call %s %s.StartNewGameKey" % (e2e.PLUGIN, g.mod("runmode")))
    ready(r, n)
    g.run("wait 6")
    r.read("the start key while a death's save loads: the reload gives way, the attempt 6 s later", "in the log, open",
           ["gives way to the run start" in r.said(mark), run2(r).is_open(r)], lambda v: v == [True, True])


def drown(r):
    s, g = shared(r), r.g
    s.sending(r)
    r.set("deaths", "_choiceCfg.Value", "GameDeath")
    r.cheats(GodMode=False, NoEnemies=True)
    run2(r).ask(r, "zz-two")
    r.until("the run", lambda: run2(r).running(r) and not run2(r).covered(r), 240)
    attempt, mark = run2(r).mode(r, "_attemptId"), r.mark()
    g.run("set player Transform.position 690,36,-320", "wait 2", "set %s Stats.AirBreathing.CurrentLungAir 2" % s.ME, "set player PlayerStats.HealthTarget 25",
          "set player PlayerStats.Health 25")
    r.until("the title screen after the drowning", lambda: g.status().get("scene") == "TitleScene", 90)
    g.run("wait 2")
    r.read("a drowning: 'Death (' lines in the log", "1", len(re.findall(r"Death \(", r.said(mark))), lambda v: v == 1)
    page = s.on_site(r, attempt)
    code, text = r.site.http("GET", "/api/attempts/%s/log" % attempt, admin=True)
    r.read("deaths in the run's log on the site; how it ended", "1, death or the title", [events(text, "death"), page.get("endReason")] if code == 200 else None,
           lambda v: v[0] == 1 and v[1] in ("death", "title screen"))


# --- Settings > DEATHS -----------------------------------------------------------------------------


def settings_page(r, name):
    menus = r.shared("01_run_menus")
    menus.undo_all(r)
    for size, w, h in (("1080", 1920, 1080), ("1024", 1024, 768)):
        r.window(w, h)
        menus.typed(r, "open settings deaths", enter=True)
        r.look("Settings > DEATHS (%s) at %dx%d, beside docs/mocks/T-0712-deaths.html: rows, answers, the greyed ones" % (name, w, h), r.shot("deaths-%s-%s" % (name.split()[0], size)))
        r.g.run("tab close", "wait 0.3")


def deaths_run_file(r):
    settings_page(r, "run file")
    menus = r.shared("01_run_menus")
    for answer in ("GameDeath", "ReloadSave"):
        r.set("deaths", "_choiceCfg.Value", answer)
        menus.typed(r, "open settings deaths", enter=True)
        r.look("On death = %s: its row, which others are grey" % ("DEFAULT" if answer == "GameDeath" else "RESTART"), r.shot("deaths-" + answer), crop=(0, 0.1, 0.7, 0.7))
        r.g.run("tab close", "wait 0.3")


def deaths_practice(r):
    g = r.g
    e2e.load_slot(r.context(), e2e.SLOT)
    settings_page(r, "both files")
    first = r.load("08_first_move")
    y = first.ground(g, first.X, first.Z)
    r.shared("05_clock_start").make_state(r, SPOT, (first.X, y, first.Z), axe=False, start="manual")   # Restart spot asks for a start state
    r.cheats(GodMode=False, NoEnemies=True)
    spot, away = (first.X, y, first.Z), (first.X + 25, y + 3, first.Z)

    def die(answer):
        r.set("deaths", "_choiceCfg.Value", answer)
        g.run("restart " + SPOT, "wait 1.5", "tp %.1f %.1f %.1f" % away, "wait 2.5", *shared(r).HEAL)
        mark = r.mark()
        g.run(KILL, "wait 1")
        return mark
    for answer, what in (("RestartSpot", "Restart spot"), ("ReviveAtSpot", "Revive at spot")):
        mark = die(answer)
        g.run("wait 5")
        r.read("On death = %s: metres from the spot, health" % what, "under 3, above 0", [round(e2e.dist(here(r), spot), 1), float(g.get("player", "PlayerStats.Health"))],
               lambda v: v[0] < 3 and v[1] > 0)
        r.read("its line in the log", "one 'Death ('", len(re.findall(r"Death \(", r.said(mark))), lambda v: v == 1)
    mark = die("ReloadSave")
    r.until("the save again", lambda: "Death (" in r.log.since(mark) and e2e.in_game(g) and not run2(r).loading(r), 120)
    g.run("wait 3")
    r.read("On death = Reload save: in a game, health; the log", "True, above 0, Quick-load", [e2e.in_game(g), float(g.get("player", "PlayerStats.Health")), "Quick-load" in r.said(mark)],
           lambda v: v[0] and v[1] > 0 and v[2])
    die("GameDeath")
    r.until("the game's own death: its end at the title, or up again in a cave", lambda: g.status().get("scene") == "TitleScene" or g.get("static:TheForest.Utils.LocalPlayer", "IsInCaves") == "True", 60)
    g.run("wait 8")   # out of the black between the two
    r.look("On death = Default: the game's own death (the first one: up again in a cave; else the title)", r.shot("death-default"))
    e2e.to_title(r.context())


# --- T-1355: a start state on a rope -----------------------------------------------------------------


def rope(r):
    g, first = r.g, r.load("08_first_move")
    if not e2e.in_game(g):
        e2e.load_slot(r.context(), e2e.SLOT)
    r.cheats(NoEnemies=True)
    c = r.shared("05_clock_start")
    g.run("tab close", "tp %.1f %.1f %.1f" % ROPE_TOP, "wait 6")
    top = c.handle(r, g.run("find ropeTriggerTop 30")[0])
    does = c.handle(r, g.run("get static:TheForest.Utils.LocalPlayer SpecialActions")[0])
    # the game's own call for E at the top, then down the rope
    g.run("call %s PlayerClimbRopeAction.enterClimbRopeTop %s" % (does, top), "wait 5", "set player Transform.position %.2f,%.2f,%.2f" % ON_IT, "wait 1.5")
    if g.get(*ON_ROPE.split(" ")) != "True":
        r.stop("the rope by %s was not taken" % (ROPE_TOP,))
    at = here(r)
    src = e2e.CONFIG / "savestates" / (ROPE + "-src.fosave")
    e2e.remove([src])
    g.run("capture %s-src" % ROPE, timeout=240)
    r.until("the capture", src.exists, 20)
    to = e2e.CONFIG / "savestates" / "segments" / (ROPE + ".fosave")
    to.parent.mkdir(exist_ok=True)
    shutil.copyfile(src, to)
    e2e.segments(r.context(), first.spot(ROPE, *at))
    g.run(OFF_ROPE, "wait 1", "tp 428 78.5 -4", "wait 3", "restart " + ROPE, timeout=240)
    with contextlib.suppress(Exception):   # it may never stand; the line below says so
        r.until("the wait", lambda: first.holding(g), 8)
    time.sleep(0.5)
    man, body, cam, scale = first.where(g)
    r.read("RESTART to a start on a rope: the runner to the capture's place, camera to the runner, on the rope", "0.5 m, 0.3 m, True",
           [round(e2e.dist(man, at), 2), round(first.level(cam, man), 2), g.get(*ON_ROPE.split(" "))], lambda v: v[0] <= 0.5 and v[1] <= first.LEVEL and v[2] == "True")
    r.look("the wait on the rope: both hands on it", r.shot("rope"))
    y = here(r)[1]
    g.run("axis Vertical 1 1.5", "wait 1.8")
    r.read("after the first move: metres climbed", "above 0.3", here(r)[1] - y, lambda v: v > 0.3)
    g.run("release all", OFF_ROPE, "wait 1", "tp 650 96 -693", "wait 2")


LEFT = {"T-0759": "the page's rows during a run, at 1024x768",
        "T-1355": "RESTART from a list and in the wait (round 5, steps 3, 3s and 3c)"}

STEPS = [
    ("1", "PLAY on a run spot, finish, PLAY again", ["T-0638"], spot_run, False),
    ("6", "no wait for the first move with the run file alone", ["T-1179"], no_hold, False),
    ("2", "deaths in it, the title screen skipped or not", ["T-0552", "T-0554", "T-1380"], deaths_in_run, False),
    ("3", "the check lines left of two hunts", ["T-1380", "T-1392"], hunt, False),
    ("5", "a drowning in a run", ["T-1602"], drown, False),
    ("4", "Settings > DEATHS with the run file alone", ["T-0759"], deaths_run_file, False),
    ("4p", "Settings > DEATHS with both files, a death with each answer", ["T-0759"], deaths_practice, False),
    ("7r", "a start state captured on a rope", ["T-1355"], rope, False),
]
