"""Round 15 of the test plan (final-test-plan.md): the Practice page with no spots, with nothing picked, with Timing off
and with long names. Played by scripts/play-round.py. The overlay's folder comes back whole."""
import e2e

NAME = "Practice page: lists and empty states"
FILES = "both"
START = "title"
SITE = {}
LONG, PLAIN, LINE, NONE = "e2e-r15-long", "e2e-r15-plain", "e2e-r15-line", "e2e-r15-none"
NAMES = {LONG: "Hanging cave to the sinkhole over the long rope and back up by the ladder", PLAIN: "Yacht to the vault door with the keycard and the rebreather on",
         LINE: "Megan fight from the red elevator without the bow, first phase only"}
SPLITS = ["Rope down past the first camp of cannibals", "Water passage under the collapsed bridge"]
END = "Keycard door at the end of the lower corridor"
WHITE, DIM = [255, 255, 255, 100], [255, 255, 255, 35]


def lib(r):
    return r.shared("practice_page")


def world(r):
    if not e2e.in_game(r.g):
        e2e.load_slot(r.context(), e2e.SLOT)
    r.cheats(GodMode=True, NoEnemies=True)


def empty(r):
    """The title screen with no spot anywhere in the list, nothing picked since the game started."""
    p = lib(r)
    where = p.files(r).SEGMENTS

    def before():
        for path in where.glob("*.txt"):
            path.unlink()
    r.restart_game(before)
    if p.field(r, "_library.All.Count") != "0":
        r.stop("the list of spots is not empty: %s" % p.field(r, "_library.All.Count"))


def none_yet(r):
    p, m = lib(r), r.shared("pages")
    empty(r)
    for where in ("at the title screen", "in a game"):
        if where == "in a game":
            world(r)
        got = m.beside(r, "practice-empty", ["LOCAL", "No spots yet"], (m.BIG, m.NARROW) if where != "in a game" else (m.BIG,), module="practice", scroll=None)
        page = got[m.BIG][0]
        want = WHITE if where == "in a game" else DIM
        r.read("no spots, %s: NEW SPOT HERE as drawn (red, green, blue, %%)" % where, "white" if want == WHITE else "white at 35 %, there is no place to save",
               p.tint(page, "NEW SPOT HERE"), lambda v, want=want: v == want)
        r.read("no spots, %s: upright lines on the page" % where, "one", m.M.column_lines(page), lambda v: len(v) == 1)
        r.look("no spots, %s: a grey 'No spots yet', one line under the search field, NEW SPOT HERE with its key" % where, r.shot("empty-" + where.split()[-1]))
    r.g.run("tab close")


def other_empties(r):
    p, m, f = lib(r), r.shared("pages"), r.load("08_first_move")
    empty(r)
    world(r)
    r.option("features.Timing", "off")
    r.option("features.Online", "off")
    m.typed(r, "open views")
    r.read("Timing and Online off: which of the words WORLD, RUN LINES, REPLAY stand on Views", "none, it has one page",
           [w for w in ("WORLD", "RUN LINES", "REPLAY") if not m.says(m.take(r, "views-one"), w)], lambda v: v == [])
    r.look("Views with one page: its rows moved up, no empty line where the words were", "views-one")
    r.option("features.Timing", "on")
    y = f.ground(r.g, f.X, f.Z)
    e2e.segments(r.context(), f.spot(NONE, f.X, y + 0.1, f.Z, more=p.checkpoints(r, SPLITS, y)))
    r.g.run("tab close", "select " + NONE, "restart " + NONE, "wait 1", timeout=200)
    r.g.run("call %s %s.RestartFromCheckpoint 1" % (e2e.PLUGIN, r.g.mod("practicerun")), "wait 0.5")
    r.read("a restart from checkpoint 2 that has no state: what is said", "Checkpoint 2: and why", r.g.get(e2e.PLUGIN, r.g.mod("practicerun") + "._cpStatus.text").strip('"'),
           lambda v: v.startswith("Checkpoint 2: ") and len(v) > 20)


def nothing_picked(r):
    p = lib(r)
    x = p.files(r)
    empty(r)
    for where in ("at the title screen", "in a game"):
        if where == "in a game":
            world(r)
        r.g.run("tab close", "wait 5")   # an older notice of the same words would answer
        p.call(r, "RestartTarget")
        r.read("nothing picked, F7's own method %s, the menu closed: the notice" % where, "NOT RESTARTED", x.notices(r), lambda v: "NOT RESTARTED" in v)
        r.look("the notice %s says to pick a spot first" % where, r.shot("f7-" + where.split()[-1]), crop=(0.25, 0, 0.75, 0.4))
        r.g.run("wait 11")
        r.shared("pages").typed(r, "open practice local")
        p.call(r, "RestartTarget")
        shown = p.frame(r, "f7-page-" + where.split()[-1])
        r.read("the same %s with the page open: the page's own line, notices" % where, "Pick a spot first., none",
               [[t for t in p.texts(shown) if "pick a spot" in t.lower()], x.notices(r)], lambda v: v == [["Pick a spot first."], []])
        r.undo("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5")


def timing_off(r):
    p, m, f = lib(r), r.shared("pages"), r.load("08_first_move")
    world(r)
    y = f.ground(r.g, f.X, f.Z)
    e2e.segments(r.context(), f.spot(PLAIN, f.X, y + 0.1, f.Z))
    p.files(r).finished(r, PLAIN)
    p.show(r, PLAIN)
    on = [w for w in ("TIMED", "ATTEMPT") if not m.says(p.frame(r, "timing-on"), w)]
    if "ATTEMPT" not in on:
        r.stop("the page of the timed spot shows no attempts with Timing on")
    r.option("features.Timing", "off")
    p.show(r, PLAIN)
    shown = p.frame(r, "timing-off")
    r.read("Timing off, a timed spot picked: TIMED, ATTEMPT, a time in the list", "none of them",
           [w for w in ("TIMED", "ATTEMPT") if not m.says(shown, w)] + [t for t in p.texts(shown) if ":" in t], lambda v: v == [])
    grey = p.tint(shown, "TIMES")
    r.read("the word TIMES there, beside EDIT (red, green, blue, %)", "darker than the picked EDIT", [grey, p.tint(shown, "EDIT")], lambda v: v[0][0] * v[0][3] < v[1][0] * v[1][3])
    r.g.run("tab close", "restart " + PLAIN, "wait 1", timeout=200)
    r.read("RESTART with Timing off: what the timer says", "Timing is off", r.g.get(e2e.PLUGIN, r.g.mod("runtimer") + ".Status").strip('"'), lambda v: v == "Timing is off")
    r.look("after that RESTART: no clock, nothing half shown", r.shot("restart-off"))


def long_names(r):
    p, m, f = lib(r), r.shared("pages"), r.load("08_first_move")
    world(r)
    y = f.ground(r.g, f.X, f.Z)
    text = f.spot(LONG, f.X, y + 0.1, f.Z, more=p.checkpoints(r, SPLITS, y, END)) + f.spot(PLAIN, f.X, y + 0.1, f.Z)
    text += "[segment]\nid       = %s\nname     = %s\ncategory = e2e\nspawn    = 650.00 95.15 -693.00 270 0\n" % (LINE, LINE)   # untimed
    for sid, name in NAMES.items():
        text = text.replace("name     = " + sid, "name     = " + name)
    e2e.segments(r.context(), text.replace("category = e2e", "category = Caves and everything under the ground", 1))
    p.on_foot(r, LONG, 2)
    p.files(r).finished(r, PLAIN)
    for sid, view in ((LONG, p.TIMES), (LONG, p.EDIT), (PLAIN, p.TIMES), (LINE, p.EDIT)):
        what = {LONG: "long names with checkpoints", PLAIN: "a long name", LINE: "a long name, untimed"}[sid] + ", " + view.upper()
        got = m.beside(r, None, ["LOCAL", view], module="practice", scroll="_editFrame.S" if view == p.EDIT else None,
                       then=lambda sid=sid, view=view: p.turn(r, sid, view), what=(what, "open practice local"))
        page = got[m.BIG][0]
        r.read(what + ": the upright lines' width, the level ones'", "one width", sorted({round(min(x.ink[2:]), 1) for x in page.rows if x.kind == "fill" and min(x.ink[2:]) <= 3 and max(x.ink[2:]) > 300}),
               lambda v: len(v) == 1)
        shown = {t for part in got[m.BIG] for t in p.texts(part)}
        r.read(what + ": the word IMPORT", "nowhere", [t for t in shown if "IMPORT" in t.upper()], lambda v: v == [])


def pointed(r):
    """The mouse lines of steps 1 and 4 with a real mouse."""
    p, m, f = lib(r), r.shared("pages"), r.load("08_first_move")
    empty(r)
    world(r)
    r.window(*m.BIG)
    m.typed(r, "open practice local")
    p.hovered(r, "NEW SPOT HERE", "hint-hover")
    r.look("the empty page: every key hint white; the second picture, the mouse on NEW SPOT HERE: cap and word gold together, no other hint", "hint-hover-before", "hint-hover")
    y = f.ground(r.g, f.X, f.Z)
    e2e.segments(r.context(), f.spot(PLAIN, f.X, y + 0.1, f.Z))
    r.option("features.Timing", "off")
    p.show(r, PLAIN)
    shown = p.hovered(r, "TIMES", "times-hover")
    r.read("Timing off, the mouse on the grey TIMES: the hint", "Timing is off - Settings > GENERAL", [t for t in p.texts(shown) if "timing is off" in t.lower()],
           lambda v: v == ["Timing is off - Settings > GENERAL"])
    r.look("the hint stands by the grey TIMES, whole, over nothing it hides", "times-hover")


LEFT = {"T-0985": "the BY line under a title: it needs a website spot (round 17)",
        "T-0307": "an import: the page has no import view any more, close it as gone if no line of step 5 found the word",
        "T-1049": "the first-start box at 1024x768 (round 44)", "T-0988": "the online list's line (round 17)", "T-0826": "the online page's empty lines (round 17)"}

STEPS = [
    ("1", "no spots, at the title and in a game", ["T-0936", "T-0989", "T-0826", "T-1410", "T-0884", "T-0898"], none_yet, False),
    ("2", "F7 with nothing picked", ["T-0822", "T-0829"], nothing_picked, False),
    ("3", "one page on Views, a checkpoint with no state", ["T-1410"], other_empties, False),
    ("4", "Timing off", ["T-0821"], timing_off, False),
    ("5", "long names at both sizes", ["T-0985", "T-0988", "T-0942", "T-0927", "T-1049", "T-0307", "T-0898"], long_names, False),
    ("1m", "the mouse on a key hint and on the grey TIMES", ["T-0936", "T-1410", "T-0884", "T-0898", "T-0821"], pointed, True),
]
