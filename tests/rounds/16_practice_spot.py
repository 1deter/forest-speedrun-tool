"""Round 16 of the test plan (final-test-plan.md): one spot's TIMES and EDIT, what the Practice page asks before it takes
something away, unfinished runs and kept recordings. Played by scripts/play-round.py; the overlay's folder comes back whole."""
import e2e

NAME = "Practice page: one spot's TIMES and EDIT"
FILES = "both"
SITE = {}
MANY, OTHER, PLAIN, GOLDS, BARE, GONE, DEEP, ROWS = ("e2e-r16-" + n for n in ("many", "other", "plain", "golds", "bare", "gone", "deep", "rows"))
SPLITS = ["Rope", "Water"]


def lib(r):
    return r.shared("practice_page")


def ready(r):
    """The game loaded, the round's spots in the list; the ground's height."""
    p, f = lib(r), r.load("08_first_move")
    r.cheats(GodMode=True, NoEnemies=True)
    if f.holding(r.g):
        f.move(r.g)
    y = f.ground(r.g, f.X, f.Z)
    if not p.files(r).in_list(r, MANY):
        checks = p.checkpoints(r, SPLITS, y, "Keycard")
        e2e.segments(r.context(), "".join(f.spot(s, f.X, y + 0.1, f.Z, more=checks) for s in (MANY, OTHER, GOLDS, GONE)) + f.spot(BARE, f.X, y + 0.1, f.Z)
                     + f.spot(DEEP, f.X, y + 0.1, f.Z, more=p.checkpoints(r, ["Part %d" % i for i in range(1, 13)], y))
                     + f.spot(ROWS, f.X, y + 0.1, f.Z, more=checks + "\nautosplit = item-53")
                     + "[segment]\nid       = %s\nname     = %s\ncategory = e2e\nspawn    = 650.00 95.15 -693.00 270 0\n" % (PLAIN, PLAIN))
    return y


def two_pages(r):
    p, m = lib(r), r.shared("pages")
    ready(r)
    if len(p.files(r).runs(MANY)) < 2:
        p.on_foot(r, MANY, 2)
    m.beside(r, "practice-times", ["SPLIT", "ATTEMPT", "CLEAR TIMES"], module="practice", scroll=None, then=lambda: p.turn(r, MANY))
    m.beside(r, "practice-edit", ["DUPLICATE", "TIMED"], module="practice", scroll="_editFrame.S", then=lambda: p.turn(r, MANY, p.EDIT))
    # twelve checkpoints: the right side of EDIT is longer than its frame at 1024x768. Scrolled down, then another spot
    r.window(*m.NARROW)
    p.show(r, DEEP, p.EDIT)
    p.call(r, "_editFrameB.S.Step", "99")
    down = p.field(r, "_editFrameB.S.First")
    if int(down) == 0:
        r.stop("EDIT does not scroll at 1024x768, so nothing can be said about its place")
    p.turn(r, OTHER, p.EDIT)
    r.read("EDIT scrolled to row %s, another spot picked: its first row" % down, "0", int(p.field(r, "_editFrameB.S.First")), lambda v: v == 0)


def untimed(r):
    p, m = lib(r), r.shared("pages")
    ready(r)
    for sid, what in ((MANY, "a spot with checkpoints"), (BARE, "a spot with an end alone")):
        p.show(r, sid, p.EDIT)
        p.call(r, "TickTimed", p.handle(r, "_selected"), "true")
        r.read("TIMED unticked on %s: the box" % what, "Stop timing this spot?, what goes", p.box(r), lambda v: v[0] == "Stop timing this spot?" and len(v[1]) > 10)
        if sid == MANY:
            r.look("the box that asks before a spot is no longer timed", r.shot("untime"))
        p.answer(r, yes=False)
        r.read("BACK: box, is the spot still timed", "none, True", [p.box(r), p.field(r, "_selected.IsTimed")], lambda v: v == ["none", "True"])
    p.show(r, PLAIN, p.TIMES)
    page = p.frame(r, "untimed")
    grey, edit = p.tint(page, "TIMES"), p.tint(page, "EDIT")
    r.read("an untimed spot: the page shown, TIMES and EDIT as drawn (red, green, blue, %)", "EDIT, TIMES the darker", [p.field(r, "_view"), grey, edit],
           lambda v: v[0] == p.EDIT and v[1][0] * v[1][3] < v[2][0] * v[2][3])


def gone(r):
    p, m = lib(r), r.shared("pages")
    x = p.files(r)
    ready(r)
    if not (x.runs_folder(MANY) / "unfinished.txt").exists():
        p.left(r, MANY)
    route = (x.runs_folder(MANY) / "unfinished.txt").read_text(encoding="utf-8-sig").split("\t")[1]   # the same triggers, the same route
    x.runs_folder(GOLDS).mkdir(parents=True, exist_ok=True)
    gold = x.runs_folder(GOLDS) / "checkpoint-segments.txt"
    gold.write_text("".join("20261224T1000%02dZ\t%s\t%d\t%.3f\n" % (i, route, i, 1.5 + i) for i in (0, 1)), encoding="utf-8")
    p.show(r, GOLDS)
    page = p.frame(r, "golds")
    r.read("golds and no attempts: which of GOLD, No attempts, No times yet stand there", "GOLD, No attempts", [t for t in p.texts(page) if t in ("GOLD", "No attempts") or t.startswith("No times yet")],
           lambda v: sorted(v) == ["GOLD", "No attempts"])
    r.look("a spot with golds alone: a GOLD column, 'No attempts' at the right", "golds")
    p.call(r, "AskClearTimes", p.handle(r, "_selected"))
    r.read("CLEAR TIMES there: the box", "Clear the times?, The golds.", p.box(r), lambda v: v == ["Clear the times?", "The golds."])
    p.answer(r)
    r.g.run("wait 1.5")
    page = p.frame(r, "bare")
    r.read("answered: the golds' file, the page", "gone, No times yet. Restart the spot and run it.", ["there" if gold.exists() else "gone", [t for t in p.texts(page) if "No times yet" in t]],
           lambda v: v == ["gone", ["No times yet. Restart the spot and run it."]])
    p.on_foot(r, GONE)
    p.left(r, GONE)
    n = len(x.runs(GONE))
    p.show(r, GONE)
    p.call(r, "AskClearTimes", p.handle(r, "_selected"))
    r.read("a spot with a run and an unfinished one, CLEAR TIMES: the box", "Clear the times?, 2 attempts ... and the golds.", p.box(r),
           lambda v: v[0] == "Clear the times?" and v[1].startswith("2 attempts") and "golds" in v[1])
    p.answer(r)
    r.read("answered: runs on disk (%d before), unfinished.txt, checkpoint-segments.txt" % n, "0, gone, gone",
           [len(x.runs(GONE))] + ["there" if (x.runs_folder(GONE) / t).exists() else "gone" for t in ("unfinished.txt", "checkpoint-segments.txt")], lambda v: v == [0, "gone", "gone"] and n > 0)
    p.on_foot(r, GONE)
    p.show(r, GONE, p.EDIT)
    p.call(r, "AskDelete", p.handle(r, "_selected"))
    r.read("DELETE on it with one run: the box", "Delete this spot?, ... with its 1 attempt and golds.", p.box(r), lambda v: v[0] == "Delete this spot?" and "with its 1 attempt and golds" in v[1])
    r.look("the box before a spot is deleted", r.shot("delete"))
    p.answer(r)
    r.g.run("wait 1")
    r.read("answered: the spot in the list, its folder of runs", "0, gone", [len(x.in_list(r, GONE) or []), "there" if x.runs_folder(GONE).exists() else "gone"], lambda v: v == [0, "gone"])


def still_there(times, late):
    """Which recordings are left after these runs, one after the other, the first one pinned: the pinned, the best of the
    others, the last five beside them, and the run each finish was compared with (the best before it, `late`: with it)."""
    left = []
    for k in range(len(times)):
        left.append(k)
        others = [i for i in left if i > 0]
        best = min(others, key=lambda i: times[i]) if others else 0
        compared = min(range(k + 1 if late else max(k, 1)), key=lambda i: times[i])
        left = sorted({0, best} | set([i for i in others if i != best][-5:]) | ({compared} & set(left)))
    return left


def kept(r):
    p = lib(r)
    x, sid = p.files(r), OTHER
    ready(r)
    p.left(r, sid, 3)
    p.show(r, sid)
    r.g.run("wait 1.5")
    page = p.frame(r, "unfinished")
    r.read("three runs aborted: the attempts' list, the foot", "one line '3 unfinished'; 3 attempts, 0 finished", [t for t in p.texts(page) if "unfinished" in t or "attempts" in t],
           lambda v: v == ["3 unfinished", "3 attempts, 0 finished"])
    r.look("three aborted runs folded in one grey line", "unfinished")
    p.on_foot(r, sid)
    p.show(r, sid)
    r.g.run("wait 1.5")
    if p.field(r, "_timesAttempts[0].Completed") != "True":   # the finished ones come first, then the aborted
        r.stop("the finished run is not the first of the page's attempts")
    p.call(r, "PickAttempt", p.handle(r, "_timesAttempts[0]"))
    p.call(r, "PinPicked")
    if not (x.runs_folder(sid) / "pinned.txt").exists():
        r.stop("the first run could not be pinned")
    p.on_foot(r, sid, 8)
    p.show(r, sid)
    r.g.run("wait 2")
    n = int(p.field(r, "_timesAttempts.Count"))
    rows = []
    for i in range(n):
        done, samples, took = (p.field(r, "_timesAttempts[%d].%s" % (i, k)) for k in ("Completed", "Samples.Count", "Duration"))
        if done == "True":
            rows.append((int(samples) >= 2, float(took), p.field(r, "_tPinned[%d]" % i) == "True"))
    print("finished runs, oldest first (recording, time, pinned):", rows)
    if len(rows) != 9:
        r.stop("%d finished runs listed, 9 were run" % len(rows))
    marks = lambda kept: "".join("x" if i in kept else "." for i in range(9))
    want = [marks(still_there([took for _, took, _ in rows], late)) for late in (False, True)]
    r.read("nine finished runs, the first one pinned: which still have their recording, oldest first",
           "the pinned, the best, five more: " + " or ".join(sorted(set(want))), marks([i for i, v in enumerate(rows) if v[0]]), lambda v: rows[0][2] and v in want)
    page = p.frame(r, "kept-all")
    r.read("the foot of the list", "12 attempts, 9 finished", [t for t in p.texts(page) if "attempts" in t], lambda v: v == ["12 attempts, 9 finished"])
    r.look("ALL: a ring where a recording is kept, a yellow dot on the pinned one, none on the others", "kept-all")
    r.g.run("set %s true" % x.practice(r, "_keptView"), "set %s true" % x.practice(r, "_colsStale"), "wait 0.6")
    page = p.frame(r, "kept-kept")
    r.read("KEPT: its bands", "PINNED first, LAST FIVE last", [t for t in p.texts(page) if t in ("PINNED", "BEST", "LAST FIVE")][-3:], lambda v: v[0] == "PINNED" and v[-1] == "LAST FIVE")


def click(r):
    """T-0848 with a real mouse: the right end of DELETE answers, the row under the box stays shut."""
    p, m = lib(r), r.shared("pages")
    ready(r)
    r.window(*m.BIG)
    x = p.files(r)
    if not (x.runs_folder(MANY) / "unfinished.txt").exists():
        p.left(r, MANY)
    shut = lambda: r.g.get("static:ForestOverlay.Core.Dropdown", "AnyOpen")

    def press(word, dx):
        """A real click `dx` px right of the word's end (the last one drawn: the box's)."""
        drawn = [t[0] for t in p.frame(r, "box-" + word.lower()).texts() if t[0].text.upper() in ("BACK", "DELETE")]
        yes = [t for t in drawn if t.text.upper() == "DELETE"][-1:]   # the box is drawn last; its BACK stands level with it, the menu's own at the foot
        at = [t for t in drawn if t.text.upper() == word and yes and abs(t.ink[1] - yes[0].ink[1]) < 10]
        if not at:
            return r.stop("the word %s of the box is not on the screen" % word)
        ink = at[-1].ink
        r.real("click", 0, int(ink[0] + ink[2] + dx), int(ink[1] + ink[3] / 2))
        r.g.run("wait 0.6")
    p.show(r, MANY, p.EDIT)
    p.call(r, "AskClearTimes", p.handle(r, "_selected"))
    press("BACK", -4)
    r.read("a real click on BACK of the CLEAR TIMES box: box, a list under it open, unfinished.txt", "none, False, there",
           [p.box(r), shut(), "there" if (x.runs_folder(MANY) / "unfinished.txt").exists() else "gone"], lambda v: v == ["none", "False", "there"])
    p.call(r, "AskClearTimes", p.handle(r, "_selected"))
    press("DELETE", 12)
    r.read("a real click right of DELETE's last letter, inside the box: box, a list under it open, unfinished.txt", "none, False, gone",
           [p.box(r), shut(), "there" if (x.runs_folder(MANY) / "unfinished.txt").exists() else "gone"], lambda v: v == ["none", "False", "gone"])
    p.turn(r, OTHER, p.EDIT)
    p.call(r, "AskDelete", p.handle(r, "_selected"))
    press("DELETE", 12)
    r.read("the same on the box of DELETE: box, a list under it open, the spot in the list", "none, False, 0", [p.box(r), shut(), len(x.in_list(r, OTHER) or [])],
           lambda v: v == ["none", "False", 0])
    r.by_hand("Settings > KEYS, RESET ALL KEYS: a click on the right end of the box's action answers it, nothing under the box opens")


def pointed(r):
    """T-0925 with a real mouse."""
    p = lib(r)
    ready(r)
    r.window(*r.shared("pages").BIG)
    p.show(r, PLAIN, p.EDIT)
    shown = p.hovered(r, "TIMES", "untimed-hover")
    r.read("an untimed spot, the mouse on the grey TIMES: the hint", "Not timed - tick TIMED on EDIT", [t for t in p.texts(shown) if "not timed" in t.lower()],
           lambda v: v == ["Not timed - tick TIMED on EDIT"])
    r.look("the hint stands by the grey TIMES, whole", "untimed-hover")


def edit_rows(r):
    """T-0957: each row of EDIT clicked by the real mouse, on a spot of the round's own, so nothing has to go back."""
    p, m, c = lib(r), r.shared("pages"), r.shared("controls")
    ready(r)
    r.window(*m.BIG)
    p.show(r, ROWS, p.EDIT)
    k = c.Clicks(r, "EDIT")
    of = lambda name: lambda: p.field(r, name)
    runs = lambda name: lambda: r.g.get(e2e.PLUGIN, r.g.mod("practicerun") + "." + name)
    row = lambda label: lambda f: c.mark(f, label)
    M, O, D, SPACE, ENTER = "32", "18", "20", "39", "1c"
    k.row("Name: a letter typed", of("_selected.Name"), c.beside("Name"), keys=(M, ENTER))
    k.row("Group: a new one typed", of("_selected.Category"), row("Group"), keys=(M, O, D, ENTER))
    k.row("Start: SAVE HERE", lambda: [p.field(r, "_stripHasState"), p.field(r, "_startStatusLabel.text")], c.word("SAVE HERE"), wait=6)
    p.show(r, ROWS, p.EDIT)     # SAVE HERE closes the menu, by design: a capture is taken in the game, not in its menu
    if k.row("Compare to: its list opens", runs("_cmpDd.IsOpen"), row("Compare to")):
        k.row("Compare to: BEST SEGMENTS", lambda: r.g.get(e2e.PLUGIN, r.g.mod("runtimer") + "._compareCfg.Value"), c.word("Best segments"))     # AVERAGE is the picked one already
    auto = lambda: c.value(r, "edit.spot.autoRestart")
    k.row("Auto-restart", auto, row("Auto-restart"), back=lambda old: r.g.run("setting edit.spot.autoRestart " + old))
    k.row("On the site: it says why not", of("_shareStatus.text"), row("On the site"))
    if k.row("Clock opens", of("_edOpen"), row("Clock")):
        k.row("Clock: ITEM", of("_selected.Start.Kind"), c.word("ITEM"))     # FIRST INPUT is of the kind Event as well
        k.row("Clock shuts", of("_edOpen"), row("Clock"))
    if k.row("a checkpoint opens", of("_edOpen"), row(SPLITS[0])):
        k.row("Hidden in runs", of("_selected.CheckpointHidden.Count"), row("Hidden in runs"))     # its list is empty until one is hidden
        k.row("Order: DOWN", of("_selected.CheckpointNames[0]"), c.word("DOWN", "Order"))
        k.row("the other one opens in its place", of("_edOpen"), row(SPLITS[1]))     # an open one's name stands twice
    k.row("a checkpoint's cross", of("_selected.Checkpoints.Count"), c.beside(SPLITS[0]))
    k.row("+ Checkpoint", of("_selected.Checkpoints.Count"), row("+ Checkpoint"))
    if k.row("the end opens", of("_edOpen"), row("Keycard")):
        k.row("the end shuts", of("_edOpen"), lambda f: min((s[::-1] for s in r.shared("edit_hud").spots(f, "Keycard")), default=())[::-1] or None)     # its split name stands lower
    k.field("Checkpoint states", "practicerun", "_cpCapture.Value", row("Checkpoint states"))
    k.row("Autosplit: a word typed", of("_autoText"), c.beside("Autosplit"), keys=(SPACE, M, O, D, ENTER))
    if k.row("TIMED: it asks", of("_confirm.Open"), c.word("TIMED", "EDIT")):
        p.answer(r, yes=False)
    zones = lambda: r.g.get(e2e.PLUGIN, r.g.mod("zoneeditor") + "._active")
    r.undo('call %s %s.Leave "the step ended"' % (e2e.PLUGIN, r.g.mod("zoneeditor")))
    k.row("Zones: EDIT IN THE WORLD", zones, c.word("EDIT IN THE WORLD"), wait=1)
    k.done()


STEPS = [
    ("1", "TIMES and EDIT beside their mocks", ["T-0762", "T-0896", "T-0825"], two_pages, False),
    ("2", "a spot no longer timed", ["T-0828", "T-0925"], untimed, False),
    ("3", "golds alone, nothing, CLEAR TIMES, DELETE", ["T-0843", "T-0844", "T-0840"], gone, False),
    ("4", "unfinished runs, kept recordings", ["T-1345", "T-0915"], kept, False),
    ("2k", "EDIT's rows by the mouse", ["T-0957"], edit_rows, True),
    ("5", "real clicks on the box", ["T-0848"], click, True),
    ("2m", "the mouse on the grey TIMES", ["T-0828", "T-0925"], pointed, True),
]
