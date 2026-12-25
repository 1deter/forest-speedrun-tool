"""Round 90: the notices beside the code box and the timer's card, and the Runs page's COMPARE TO (T-2552, T-2544, T-2551,
I-1265). Tester's own; places are set as EDIT HUD saves them, not dragged."""
import e2e

NAME = "notices beside the code box and the timer's card; COMPARE TO"
FILES = "run"
START = "title"
NEW = "version = 0\nstart = newgame\ncreative = any\nstatus = published\n"
SITE = {"zz-any": "name = Any%\ndifficulty = any\n" + NEW + "end = event cave-enter",
        "zz-alpha": "name = ZZ Alpha\ndifficulty = any\n" + NEW + "clock = control\nend = event first-input",
        "zz-bravo": "name = ZZ Bravo\ndifficulty = normal\n" + NEW + "clock = control\nend = event first-input",
        "zz-spot": "name = ZZ Spot\nversion = 0\nstart = hand\nspot = s-00000000aaa1\nstarthash = " + "ab" * 32 + "\nstatus = published\nend = event cave-enter"}
SPAWN = "planecrashPos3"




def _boards():
    import importlib.util
    spec = importlib.util.spec_from_file_location("rm", str(e2e.ROOT / "tests" / "rounds" / "01_run_menus.py"))
    m = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(m)
    return m.BOARDS


BOARDS = _boards()


def compare(r):
    m = r.shared("01_run_menus")
    for stand in (6, 0, 3):
        m.a_run(r, "zz-bravo Normal " + SPAWN, stand)
    m.open_runs(r)
    m.page(r, "zz-bravo")
    for kind in ("Last", "Average", "BestSegments", "Best"):
        r.g.run("call %s %s.SelectComparison %s" % (e2e.PLUGIN, r.g.mod("runtimer"), kind), "wait 1")
        r.look("COMPARE TO %s: the own numbers in TOTAL's row" % kind, r.shot("compare-" + kind.lower()))
    r.g.run("tab close", "wait 0.3")


def begin(r):
    two = r.shared("02_clean_run")
    two.free(r)
    r.g.run("newrun zz-any Normal " + SPAWN, timeout=240)
    r.until("the run", lambda: two.is_open(r) and not two.covered(r), 240)


def places(r):
    m = r.shared("01_run_menus")
    begin(r)
    for name, code, card in (("a", 6, 40), ("b", 6, 128), ("c", 950, 40)):
        r.set("runmode", "_codeX.Value", "-1")
        r.set("runmode", "_codeY.Value", code)
        r.set("runtimer", "_panelX.Value", 745)
        r.set("runtimer", "_panelY.Value", card)
        begin(r)
        r.look("%s: ATTEMPT STARTED, three times in a row: clear of the code box (y %d) and the card (y %d), the same place" % (name, code, card),
               *[r.shot("%s-%d" % (name, i)) for i in (1, 2, 3)])
        r.g.run("wait 6", "axis Vertical 1 0.2", "wait 0.5", "press Esc", "wait 1.2")
        m.typed(r, "run zz bravo", enter=True)
        r.look("%s: RUN NOT STARTED in the run" % name, r.shot(name + "-refused"))
        r.g.run("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5")
    r.shared("02_clean_run").free(r)


def over_menu(r):
    m = r.shared("01_run_menus")
    r.window(1366, 768)
    begin(r)
    r.g.run("wait 6")
    for px in (26, 50, 90):
        r.set("runmode", "_codeY.Value", round(px * 1080 / 768.0))
        r.g.run("wait 0.3", "notice 25 ZZ NOTICE ONE stays up twenty-five seconds", "wait 0.6")
        r.shot("d%d-hud" % px)
        m.open_runs(r)
        r.shot("d%d-menu" % px)
        r.g.run("notice 6 ZZ NOTICE TWO made with the menu open", "wait 0.6")
        r.look("code box at y %d of 768: a notice on the HUD, the same with F2 open, a second one made there" % px,
               "d%d-hud" % px, "d%d-menu" % px, r.shot("d%d-menu2" % px))
        r.g.run("tab close", "wait 0.3", "call static:ForestOverlay.Game.MenuClose IfOpen", "wait 25")
    r.shared("02_clean_run").free(r)


LEFT = {}
STEPS = [("1", "the notices beside the box and the card", ["T-2552"], places, False),
         ("2", "the notices over the menu, the box a little lower", ["T-2552"], over_menu, False),
         ("3", "COMPARE TO at last, average and best segments", ["T-2551"], compare, False)]
