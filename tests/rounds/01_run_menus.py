"""Round 1 of the test plan (final-test-plan.md): the run menus. Played by scripts/play-round.py, the run file alone, a
local website with made-up boards. Setup and findings: tasks/notes/pc-2026-12-24-tester-1al/round1.md (tester-1)."""
import re
import time

import e2e

NAME = "run menus"
FILES = "run"
START = "title"
PRACTICE = ("4d",)

DAY = 86400000
WHO = "Alpha Bravo Charlie Delta Echo Foxtrot Golf Hotel India Juliet Kilo Lima".split()
MOD = "ZZ Test Mod"
YACHT, POND = "planecrashPos8", "planecrashPos3"
TICKS = ("edit.timer.headings", "edit.results.load", "edit.inputs.names", "hints.zone", "hints.freecam", "game.nostagger", "perf.invcam")
SIZES = (("1080", 1920, 1080, False), ("full", 1920, 1080, True), ("768", 1366, 768, False), ("1024", 1024, 768, False))
DOWN, UP, ENTER, ESC = "E050", "E048", "1C", "01"

_NEW = "version = 0\nstart = newgame\ncreative = any\nstatus = published\n"
SITE = {
    "zz-any": "name = Any%\ndifficulty = any\n" + _NEW + "src = cat1test/val1test\nend = event cave-enter\n"
              "rule = Start a new game and enter a cave.\nrule = No game changes.",
    "zz-alpha": "name = ZZ Alpha\ndifficulty = any\n" + _NEW + "clock = control\nend = event first-input",
    "zz-bravo": "name = ZZ Bravo\ndifficulty = normal\n" + _NEW + "clock = control\nend = event first-input",
    "zz-spot": "name = ZZ Spot\nversion = 0\nstart = hand\nspot = s-00000000aaa1\nstarthash = " + "ab" * 32 + "\nstatus = published\n"
               "end = event cave-enter",
}
FIRST = {"peaceful": 200000, "normal": 300000, "hard": 400000, "": 350000}   # the best time of each difficulty's board, ms


def board(cat):
    """A board with 12 runners, one time that rounds up to a whole minute, on Any% speedrun.com rows and a tool run too."""
    def answer(difficulty, view):
        k, now, rows = FIRST.get(difficulty.lower(), 350000), int(time.time() * 1000), []
        cut = lambda t: ";".join(str(int(t * f)) for f in ((1,) if cat == "zz-bravo" else (.2, .45, .7, 1)))   # its page names them all END
        for i, name in enumerate(WHO):
            t = (k // 60000 + 1) * 60000 - 4 if i == 3 else k + i * 4321   # ....996 s: never "0:60.00"
            rows.append((t, "run|%%d|a-%016x|r-%016x|%d|%d|%%d|green|%s|%s" % (0x100 + i, 0x4000 + i, t, now - (i + 1) * DAY, cut(t), name)))
        if cat == "zz-any":
            rows += [(k + 2500, "src|%%d|-|%d|2026-11-03|y0000001|https://www.speedrun.com/theforest/run/y0000001|Srcrunner" % (k + 2500)),
                     (k + 9000, "src|%%d|r-0000000000004005|%d|2026-10-12|y0000002|https://www.speedrun.com/theforest/run/y0000002|Foxtrot src\n"
                                "tool|-|a-00000000000000f5|r-0000000000004005|%d|%d|-|green|%s|Foxtrot" % (k + 9000, k + 41000, now - 9 * DAY, cut(k + 41000)))]
        rows = [] if view == "mine" else sorted(rows)
        out = [row % ((n,) * row.count("%d")) for n, (t, row) in enumerate(rows, 1)]
        if cat == "zz-alpha" and view != "mine":
            out.insert(0, "you|14|a-0000000000000fff|r-0000000000004fff|%d|%d|14|green|%s|Me" % (k + 90000, now - DAY, cut(k + 90000)))
        return "forest-category-board 1\nboard|%s|%s|%s|%d|-\n%s\n" % (cat, difficulty or "-", view, len(rows), "\n".join(out))
    return answer


BOARDS = {c: board(c) for c in ("zz-any", "zz-alpha", "zz-bravo")}


# --- the Runs tab ----------------------------------------------------------------------------------


def path(r, field):
    return "%s %s.%s" % (e2e.PLUGIN, r.g.mod("runstab"), field)


def tab(r, field):
    return r.g.get(*path(r, field).split(" ")).strip('"')


def many(r, *fields):
    """Several fields in one call; None for one that is not there."""
    return [None if b.error or not b.lines else e2e.parse_value(b.lines[0]).strip('"')
            for b in r.g.run(*["get " + path(r, f) for f in fields], errors_ok=True)]


def call(r, method, *args):
    r.g.run("call " + " ".join((path(r, method),) + args), "wait 0.3")


def in_play(r):
    return e2e.in_game(r.g)


def paused(r):
    return "returned True" in "\n".join(r.g.run("call static:ForestOverlay.Game.MenuClose PauseMenuOpen")[0].lines)


def open_runs(r):
    """F2 > Runs; in play over the pause menu, the only place where the run file opens a window."""
    if in_play(r):
        for _ in range(6):   # right after a load, or while an item comes to the hand, the game takes no Esc
            if paused(r):
                break
            r.g.run("press Esc", "wait 1.2")
        if not paused(r):
            r.stop("the pause menu did not open")
    r.g.run("tab Runs", "wait 0.8")
    if tab(r, "_board") == "" and tab(r, "_nav") == "":
        r.stop("the Runs tab did not open")


def rows(r):
    """{category id: its place in the list}, once the site's list is there."""
    call(r, "GoToList")
    found = {}

    def read():
        for i, cid in enumerate(many(r, *["_lrows[%d].Cat.Id" % i for i in range(8)])):
            if cid:
                found[cid] = i
        return set(SITE) <= set(found)
    r.until("the four categories in the list", read, 40)
    return found


def page(r, cid):
    """The category's page, with its board."""
    at = rows(r)[cid]
    call(r, "OpenCategory", "@%s::%s" % tuple(path(r, "_lrows[%d].Cat" % at).split(" ")))
    if tab(r, "_nav.OnList") != "False":
        r.stop("the page of %s did not open" % cid)
    if cid != "zz-spot":
        r.until("the board of " + cid, lambda: int(tab(r, "_mCount") or 0) > 0 and tab(r, "_board.CategoryId") == cid, 30)


def picked(r):
    return r.g.get(e2e.PLUGIN, r.g.mod("runmode") + ".PickedCategory.Id").strip('"')


def lit_spawn(r):
    """(what the map names, the lit row of the open list)."""
    row = tab(r, "_ddSpawn._pick.Cursor")
    b = r.g.run("call %s %s" % (path(r, "_ddSpawn._pick.ItemOfRow"), row))[0]
    at = re.search(r"returned (-?\d+)", "\n".join(b.lines))
    name, item = many(r, "_mapName.text", "_ddSpawn._pick.Items[%s].Text" % (at.group(1) if at else 0))
    return [name, (item or "").upper()]


def other_mod(r, on):
    """Another mod's name in the overlay's flag, or what stood there before; back at the step's end."""
    practice = r.g.mod("runstab") + ".Ctx.Practice"
    found = r.g.run("get %s %s.Mods" % (e2e.PLUGIN, practice))[0]
    name = e2e.parse_value(found.lines[0]).strip('"') if found.lines else ""
    if name and name != MOD:
        r.stop("another mod is loaded (%s): this can't be tried beside it" % name)
    r.undo('call %s %s.SetMods ""' % (e2e.PLUGIN, practice))
    r.g.run('call %s %s.SetMods "%s"' % (e2e.PLUGIN, practice, MOD if on else ""))


def undo_all(r):
    """Whatever a step leaves open in the tab is closed after it."""
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5")
    r.undo("call static:ForestOverlay.Core.Dropdown CloseAll")


def pages(r):
    undo_all(r)
    open_runs(r)
    page(r, "zz-any")
    for name, w, h, full in SIZES:
        r.window(w, h, full)
        size = "%dx%d%s" % (w, h, " fullscreen" if full else "")
        open_runs(r)
        call(r, "GoToList")
        r.look(size + ", the list: groups, records, rows on one left edge, icons and tabs crisp", r.shot("list" + name))
        page(r, "zz-any")
        r.look(size + ", a page: title beside RULES, PLAY bottom right, SRC tags, nothing over BACK", r.shot("page" + name))
        call(r, "_ddSpawn.Open")
        for _ in range(3):
            r.g.run("call static:ForestOverlay.Core.Dropdown PadStep Down", "wait 0.1")
        r.g.run("wait 0.3")
        r.read(size + ", three down in PLANE SPAWN: the map's name, the lit row", "the same, not empty", lit_spawn(r), lambda v: v[0] and v[0] == v[1])
        r.look(size + ", the open list: the lit row and its dot on the map, the picked row bold", r.shot("spawn" + name))
        r.g.run("call static:ForestOverlay.Core.Dropdown CloseAll", "wait 0.2")
        r.g.run("set %s true" % path(r, "_nav.RulesOpen"), "wait 0.4")
        r.look(size + ", RULES: its box's edges whole, the rules inside", r.shot("rules" + name))
        r.g.run("set %s false" % path(r, "_nav.RulesOpen"))
        other_mod(r, True)
        call(r, "PlayNow", "round")
        why = " ".join(v for v in many(r, *["_warnWhy[%d].text" % i for i in range(4)]) if v)
        r.read(size + ", PLAY with another mod's flag up: box, its reason", "open, names the mod", [tab(r, "_nav.WarnOpen"), why],
               lambda v: v[0] == "True" and MOD.lower() in v[1].lower())
        r.look(size + ", the warning box: edges as RULES', whole", r.shot("warn" + name))
        call(r, "KeyBack")
        r.read(size + ", back out of the box: still on the page", "closed, page", [tab(r, "_nav.WarnOpen"), tab(r, "_nav.OnList")], lambda v: v == ["False", "False"])
        other_mod(r, False)


# --- the board -------------------------------------------------------------------------------------


def boards(r):
    undo_all(r)
    open_runs(r)
    page(r, "zz-alpha")
    mode = r.g.mod("runmode")
    for name in ("Peaceful", "Normal", "Hard"):
        r.g.run("call %s %s.SetDifficulty %s" % (e2e.PLUGIN, mode, name), "wait 0.5")
        with_it = lambda: tab(r, "_board.Difficulty").lower() == name.lower() and int(tab(r, "_mCount") or 0) > 0
        r.until("the board of " + name, with_it, 30)
        r.g.run("wait 0.5")
        ms = FIRST[name.lower()]
        r.read("ZZ Alpha on %s: the board's first time" % name, "%d:%05.2f" % (ms // 60000, ms % 60000 / 1000), tab(r, "_mTime[0]"),
               lambda v, ms=ms: v.startswith("%d:%05.2f" % (ms // 60000, ms % 60000 / 1000)))
        times = [t for t in many(r, *["_mTime[%d]" % i for i in range(13)]) if t]
        r.read("no time on it reads :60", "none of %d" % len(times), len([t for t in times if ":60" in t]), lambda v: v == 0 and len(times) >= 12)
    r.look("ZZ Alpha: the own row (14, Me) in its place or stuck at the edge", r.shot("alpha"))
    page(r, "zz-any")
    was = tab(r, "_mTime[0]")
    r.g.run("call %s %s.SetDifficulty Peaceful" % (e2e.PLUGIN, mode), "wait 1.5")
    r.read("Any%, tied to speedrun.com: its board after another difficulty is picked", "the same one", tab(r, "_mTime[0]"), lambda v: v == was)
    srcs = many(r, *["_mRun[%d].Src" % i for i in range(14)])
    at = srcs.index("True") if "True" in srcs else r.stop("no speedrun.com row on Any%'s board")
    click_run(r, at)
    r.look("a grey SRC row picked: its final time and OPEN ON SPEEDRUN.COM, no splits", r.shot("src"))
    r.set("runstab", "Ctx.Network.Refresh.Value", "false")
    page(r, "zz-bravo")
    for name, w, h, full in SIZES[:1] + SIZES[2:]:
        r.window(w, h, full)
        open_runs(r)
        r.look("%dx%d, lists not refreshed by themselves: CHECK NOW whole above BACK" % (w, h), r.shot("check" + name), crop=(0, 0.6, 0.6, 1))


def click_run(r, at):
    """What a click on a board's row does."""
    one, two = path(r, "_mRun[%d]" % at).split(" "), path(r, "_board").split(" ")
    call(r, "ClickRun", "@%s::%s" % tuple(one), "false", "@%s::%s" % tuple(two))


def rules(r):
    """T-0988: every long line of the Runs tab, upright and level, is one pixel of the screen, at two sizes."""
    m = r.shared("pages")
    undo_all(r)

    def widths(name):
        thin = [x.ink for x in m.take(r, name).rows if x.kind == "fill" and x.alpha > 0.05 and min(x.ink[2:]) <= 5 and max(x.ink[2:]) > 200]
        return [sorted({round(w, 1) for _, _, w, h in thin if h > w}), sorted({round(h, 1) for _, _, w, h in thin if w > h})]
    for w, h in (m.BIG, (1366, 768)):
        r.window(w, h)
        open_runs(r)
        rows(r)
        r.g.run("wait 0.4")
        r.read("Runs at %dx%d, the list: how wide its level lines are, px" % (w, h), "1", widths("rules-list-%d" % w)[1], lambda v: v == [1.0])
        page(r, "zz-any")
        click_run(r, 0)   # a run of the tool: its splits and TOTAL have lines too
        r.g.run("wait 0.4")
        r.read("a category's page: how wide its upright lines are, its level ones, px", "1, 1", widths("rules-page-%d" % w), lambda v: v == [[1.0], [1.0]])
        r.look("Runs at %dx%d, the list and a page: the line between the board and the picked run as thin as the level ones" % (w, h), "rules-list-%d" % w, "rules-page-%d" % w)


# --- the command line ------------------------------------------------------------------------------


PRACTICE_WORDS = ("noclip", "freecam", "fullbright", "show", "god", "spot", "restart", "goto", "savespot", "watch", "give", "speed", "time", "heal", "enemies", "spawn", "game")


def typed(r, text, enter=False):
    """The command line with `text` in it: rows, faults, whether it can run, its hint. `enter`: Enter pressed."""
    line = r.g.mod("commandline")
    r.g.run("call %s %s.TogglePanel" % (e2e.PLUGIN, line), "wait 0.4", 'call %s %s._s.Type "%s"' % (e2e.PLUGIN, line, text), "wait 0.4")
    get = ["get %s %s._s.%s" % (e2e.PLUGIN, line, f) for f in ("Faults.Count", "CanRun", "Hint[0].Text")]
    get += ["get %s %s._s.Rows[%d].%s" % (e2e.PLUGIN, line, i, f) for i in range(14) for f in ("Label", "Info")]
    v = [None if b.error or not b.lines else e2e.parse_value(b.lines[0]).strip('"') for b in r.g.run(*get, errors_ok=True)]
    out = {"faults": int(v[0] or 0), "runs": v[1] == "True", "hint": v[2] or "", "rows": [(v[i], v[i + 1] or "") for i in range(3, len(v), 2) if v[i]]}
    if enter:
        r.g.run("call %s %s.Enter false" % (e2e.PLUGIN, line), "wait 0.8")
    if r.g.get(e2e.PLUGIN, line + ".PanelOpen") == "True":
        r.g.run("call %s %s.TogglePanel" % (e2e.PLUGIN, line), "wait 0.3")
    return out


def picks(r):
    mode = r.g.mod("runmode")
    return [picked(r)] + [r.g.get(e2e.PLUGIN, "%s.%s" % (mode, f)).strip('"') for f in ("Difficulty", "Spawn")]


def commands(r):
    """The bridge's own flag keeps a run from starting: the warning box opens instead, the picks are taken."""
    undo_all(r)
    r.g.run("tab close", "wait 0.3")
    s = typed(r, "run any% ")
    r.read("`run any%` and a space: the difficulties, one marked NOW", "Peaceful, Normal, Hard ..., one NOW",
           ["%s %s" % x for x in s["rows"]], lambda v: any("hard" in x.lower() for x in v) and sum("NOW" in x for x in v) == 1)

    def said(text, want):
        typed(r, text, enter=True)
        r.read("`%s`: category, difficulty, spawn; the page opened" % text, ", ".join(want), picks(r) + [tab(r, "_nav.WarnOpen")],
               lambda v: v[:3] == want and v[3] == "True")
        call(r, "KeyBack")
        r.g.run("tab close", "wait 0.3")
    said("run any% hard yacht", ["zz-any", "Hard", YACHT])
    said("run any% normal", ["zz-any", "Normal", YACHT])
    said("run any% yacht hard", ["zz-any", "Hard", YACHT])
    said("run any%", ["zz-any", "Hard", YACHT])
    s = typed(r, "run zz bravo ")
    r.read("a category with one difficulty: only the crash sites", "Yacht there, no Hard", [x[0] for x in s["rows"]],
           lambda v: any("yacht" in x.lower() for x in v) and not any(x.lower() == "hard" for x in v))
    s = typed(r, "run zz spot hard")
    r.read("a category from a saved spot, a word after it: faults, can run", "1 or more, no", [s["faults"], s["runs"]], lambda v: v[0] > 0 and not v[1])
    was = picks(r)
    s = typed(r, "run any% nowhere", enter=True)
    r.read("`run any% nowhere`: faults, can run; the picks after Enter", "1 or more, no, unchanged", [s["faults"], s["runs"], picks(r)],
           lambda v: v[0] > 0 and not v[1] and v[2] == was)


# --- runs ------------------------------------------------------------------------------------------


def a_run(r, what, stand=0.0, mod=False):
    """An official new-game run of the category that ends on the first input, `stand` seconds after control. Its time."""
    g, mode, timer = r.g, r.g.mod("runmode"), r.g.mod("runtimer")
    g.run("newrun " + what, timeout=240)
    r.until("the run of %s" % what, lambda: g.get(e2e.PLUGIN, mode + "._attemptOpen") == "True" and
            g.get(e2e.PLUGIN, timer + ".Run.Recorder.State") == "Running", 240)
    if mod:
        other_mod(r, True)
        g.run("wait 6")   # the ATTEMPT STARTED notice lies over the box until then
        r.read("a run with another mod's flag: the code box's reason", "MODS LOADED", g.get(e2e.PLUGIN, mode + "._codeWhyFull"),
               lambda v: "mods loaded" in v.lower())
        r.look("the run's code box: NOT VALID, the reason under it in red, the box no wider", r.shot("code"), crop=(0.35, 0, 0.65, 0.2))
    g.run("wait %.1f" % (stand + 1), "axis Vertical 1 0.2")
    r.until("the run's end", lambda: g.get(e2e.PLUGIN, g.mod("runresults") + "._resultsOpen") == "True", 20)
    return float(g.get(e2e.PLUGIN, g.mod("runresults") + "._result.Final"))


def best_shown(r, cid):
    open_runs(r)
    r.g.run("wait 2.5")   # the list looks again every second or two
    v = tab(r, "_lrows[%d].Own.Best" % rows(r)[cid])
    return float(v) if v and v != "NaN" else None


def runs(r):
    undo_all(r)
    open_runs(r)   # the site's categories are there once the tab has been open (this step played by itself)
    r.until("the site's categories", lambda: "zz-bravo" in rows(r), 20)
    r.g.run("tab close", "wait 0.3")
    done = []
    for n, stand in ((1, 6), (2, 0), (3, 3)):
        done.append(a_run(r, "zz-bravo", stand))
        r.read("run %d of ZZ Bravo (%s): the own best in the list, at once" % (n, ", ".join("%.2f" % d for d in done)), "%.2f" % min(done),
               best_shown(r, "zz-bravo"), lambda v: abs(v - min(done)) < 0.01)
    page(r, "zz-bravo")
    r.look("ZZ Bravo's page after three runs: DELTA against your own best; under the picked run TOTAL has the own best and no SPLIT row holds it", r.shot("delta"))
    call(r, "GoToList")
    at = rows(r)
    fields = ["_lrows[%d].Best" % i for i in at.values()]
    seen = {tuple(many(r, *fields)) for _ in range(40)}
    r.read("the own bests in the list over 40 reads", "one and the same, ZZ Bravo's in it", sorted(map(str, seen)),
           lambda v: len(v) == 1 and re.search(r"\d", next(iter(seen))[list(at).index("zz-bravo")] or ""))
    r.g.run("tab close", "wait 0.3")
    a_run(r, "zz-alpha", mod=True)
    reasons = r.g.run(*["get %s %s._resReasons[%d].text" % (e2e.PLUGIN, r.g.mod("runresults"), i) for i in range(3)], errors_ok=True)
    said = " ".join(e2e.parse_value(b.lines[0]) for b in reasons if not b.error and b.lines)
    r.read("its finish screen: the reason", "names the mod", said, lambda v: MOD.lower() in v.lower())
    r.look("the finish screen of a run that is not valid", r.shot("notvalid"), crop=(0.25, 0, 0.75, 1))
    other_mod(r, False)
    open_runs(r)
    page(r, "zz-alpha")
    call(r, "GoToList")
    r.g.run("wait 2.5")
    r.read("the list: ZZ Alpha's rank beside the own best", "#14", tab(r, "_lrows[%d].Rank" % rows(r)["zz-alpha"]), lambda v: v == "#14")
    r.g.run("tab close", "wait 0.3")
    # abort, then another category at once (T-0694); a command in a run is refused (T-2194 step 8)
    mode = r.g.mod("runmode")
    r.g.run("newrun zz-any", timeout=240)
    r.until("the run of Any%", lambda: r.g.get(e2e.PLUGIN, mode + "._attemptOpen") == "True" and in_play(r) and
            not r.g.run("axis Vertical 1 0.1", "wait 0.3")[0].error and   # its clock starts on the first input
            r.g.get(e2e.PLUGIN, r.g.mod("runtimer") + ".Run.Recorder.State") == "Running", 240)   # not before: an abort arms it again
    was = picks(r)
    r.g.run("press Esc", "wait 1")
    typed(r, "run zz bravo", enter=True)
    r.read("`run` in a run, over the pause menu: a run open, the picks unchanged", "both", [r.g.get(e2e.PLUGIN, mode + "._attemptOpen"), picks(r) == was],
           lambda v: v == ["True", True])
    r.look("RUN NOT STARTED: a run is on, end it first; the run goes on", r.shot("refused"))
    r.g.run("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5", "call %s %s.AbortRun" % (e2e.PLUGIN, r.g.mod("runtimer")), "wait 1")
    r.read("aborted: an attempt still open", "False", r.g.get(e2e.PLUGIN, mode + "._attemptOpen"), lambda v: v == "False")
    t = a_run(r, "zz-bravo")
    r.read("another category right after the abort: it ran to its end", "a time", t, lambda v: v > 0)
    r.g.run("tab close", "wait 0.3")
    e2e.to_title(r.context())


# --- settings over a restart, the log ---------------------------------------------------------------


def run_file_words(r):
    """T-1441.md 16, T-1442.md 12: the run file's command line knows no practice word, and says why a line on a key is not done."""
    undo_all(r)
    r.g.run("tab close", "wait 0.3")
    l = r.shared("line")
    r.read("`help`'s names in the run file: of open, set, run, do, bind those missing; practice words there", "none, none",
           (lambda have: [[n for n in ("open", "set", "run", "do", "bind") if n not in have], [n for n in PRACTICE_WORDS if n in have]] if have else "")([t for t, _ in l.listed(r, "help ")]),
           lambda v: v == [[], []])
    found = {n: [t for t, _ in l.listed(r, n, 14) if t.split(" ")[0] in PRACTICE_WORDS] for n in PRACTICE_WORDS}
    r.read("each of %d practice words typed: rows of such a command" % len(PRACTICE_WORDS), "none", {n: f for n, f in found.items() if f} or "none", lambda v: v == "none" and bool(l.listed(r, "o")))
    said = r.log.mark()
    r.g.run('call %s "god on" false' % l.path(r, "Execute"), "wait 0.5")
    r.read("a practice line as from its key: the log", "not done, no command god", " ".join(re.findall(r"Command line: ([^\r\n]*god on[^\r\n]*)", r.said(said))), lambda v: v.startswith("not done") and "No command" in v)


def run_file_general(r):
    """T-0748, T-0960, T-0963: with the run file alone GENERAL splits its groups in two too (decisions.md, #49, after T-0960's text)."""
    undo_all(r)
    m = r.shared("pages")
    got = m.beside(r, "settings-general", ["RUNNER"], (m.BIG, m.NARROW))
    shown = m.texts_of(got[m.BIG])
    r.read("GENERAL in the run file at 1920x1080: OVERLAY FEATURES, a Refresh row, upright lines", "none, none, one between its two columns",
           [[t for t in sorted(shown) if t == "OVERLAY FEATURES" or t.startswith("REFRESH")], m.M.column_lines(got[m.BIG][0])] if shown else "", lambda v: v[0] == [] and len(v[1]) == 1)


def restart(r):
    text = r.log.since(0)
    bad = [l for l in text.splitlines() if "Exception" in l and re.search("RunsTabModule|SettingsRegistry|UiKit", l)]
    r.read("exceptions in the log that name the Runs tab, the settings or the kit", "0", len(bad), lambda v: v == 0)
    if not r.launched:
        r.stop("the rest starts the game again: close the game first, the round then starts it itself")
    ids = [l.split(" = ")[0] for l in r.g.run("setting")[0].lines if "(Tick" in l and "not shown" not in l]
    ids = [i for i in TICKS if i in ids]
    if len(ids) < 3:
        r.stop("too few ticks to try")
    was = {i: "\n".join(r.g.run("setting " + i)[0].lines).split(" = ")[1].split(" ")[0].lower() for i in ids}
    turned = {i: "off" if v in ("on", "true") else "on" for i, v in was.items()}
    r.g.run(*["setting %s %s" % x for x in turned.items()], "wait 1.5")
    r.undo(*["setting %s %s" % (i, "on" if v in ("on", "true") else "off") for i, v in was.items()])
    r.restart_game()
    now = {i: "\n".join(r.g.run("setting " + i)[0].lines).split(" = ")[1].split(" ")[0].lower() for i in ids}
    kept = [i for i in ids if ("on" if now[i] in ("on", "true") else "off") == turned[i]]
    r.read("ticks turned over before a restart of the game (%s)" % ", ".join(ids), "all %d kept" % len(ids), len(kept), lambda v: v == len(ids))
    for name in ("general", "deaths"):   # no GAME page with the run file alone
        typed(r, "open settings " + name, enter=True)
        r.look("Settings > %s: ticks and lists drawn" % name.upper(), r.shot("settings-" + name))


# --- real mouse and keys ---------------------------------------------------------------------------


def at(r, x, y):
    """A place of the tab, in the menu's units, as a pixel of the picture."""
    k = float(r.g.get("static:UnityEngine.Screen", "height")) / 800
    return int((72 + x) * k), int((126 + y) * k)


def click(r, x, y):
    r.real("click", 0, *at(r, x, y))
    r.g.run("wait 0.5")


def key(r, code, times=1):
    for _ in range(times):
        r.real("key", 0, code, 0.08)
        r.g.run("wait 0.25")


def middle(r, field):
    """The middle of a Rect the tab keeps."""
    x, y, w, h = [float(v) for v in many(r, *[field + "." + f for f in ("x", "y", "width", "height")])]
    return x + w / 2, y + h / 2


def keys(r):
    undo_all(r)
    for name, w, h, full in SIZES:
        r.window(w, h, full)
        size = "%dx%d%s" % (w, h, " fullscreen" if full else "")
        open_runs(r)
        order = {v: k for k, v in rows(r).items()}
        r.real("hover", 0, *at(r, 500, -40))
        r.g.run("set %s 0" % path(r, "_nav.Focus"), "wait 0.2")
        key(r, DOWN)
        r.read(size + ", Down in the list, no click before: the lit row", "1", tab(r, "_nav.Focus"), lambda v: v == "1")
        key(r, ENTER)
        r.read(size + ", ENTER: page, category", "open, " + order[1], [tab(r, "_nav.OnList"), picked(r)], lambda v: v == ["False", order[1]])
        page(r, "zz-any")
        r.real("hover", 0, *at(r, 500, -40))
        click(r, *middle(r, "_ddSpawn._rowRect"))
        r.read(size + ", a click on PLANE SPAWN: its list", "open", "open" if tab(r, "_ddSpawn.IsOpen") == "True" else "closed", lambda v: v == "open")
        r.real("hover", 0, *at(r, 500, -40))
        key(r, DOWN, 2)
        r.read(size + ", two down with the pointer away: the map's name, the lit row", "the same, not empty", lit_spawn(r), lambda v: v[0] and v[0] == v[1])
        want = lit_spawn(r)[1]
        r.pair("caret%s-1" % name, "caret%s-2" % name, 1.59)   # three half blinks of 0.53 s apart
        r.look(size + ", the open list twice: the caret blinks", "caret%s-1" % name, "caret%s-2" % name, crop=(0, 0.1, 0.7, 0.75))
        key(r, ENTER)
        r.read(size + ", ENTER: the row's value", want, tab(r, "_ddSpawn._value.text").upper(), lambda v: want in v or v in want)
        key(r, ESC)
        r.read(size + ", ESC: back on the list", "True", tab(r, "_nav.OnList"), lambda v: v == "True")
        key(r, DOWN, 2)
        lit = int(tab(r, "_nav.Focus"))
        key(r, ENTER)
        r.read(size + ", Down, Down, ENTER with no click: page, category", "open, " + order.get(lit, "?"), [tab(r, "_nav.OnList"), picked(r)],
               lambda v: v == ["False", order.get(lit)])
        key(r, ESC)
        i = rows(r)["zz-alpha"]
        click(r, 200, float(tab(r, "_lrows[%d].Top" % i)) - 38 * int(tab(r, "_listFirst")) + 19)
        r.read(size + ", a click on ZZ Alpha", "its page", [tab(r, "_nav.OnList"), picked(r)], lambda v: v == ["False", "zz-alpha"])


def outside(r):
    undo_all(r)
    for name, w, h, full in SIZES:
        r.window(w, h, full)
        size = "%dx%d%s" % (w, h, " fullscreen" if full else "")
        open_runs(r)
        page(r, "zz-any")
        click(r, *middle(r, "_ddSpawn._rowRect"))
        if tab(r, "_ddSpawn.IsOpen") != "True":
            r.stop(size + ": the list did not open by a click")
        click(r, -40, 330)
        r.read(size + ", a click left of the open list: list, page", "closed, still open", [tab(r, "_ddSpawn.IsOpen"), tab(r, "_nav.OnList")],
               lambda v: v == ["False", "False"])


def board_clicks(r):
    undo_all(r)
    for name, w, h, full in SIZES[:1] + SIZES[2:3]:
        r.window(w, h, full)
        size = "%dx%d" % (w, h)
        open_runs(r)
        page(r, "zz-bravo")   # its spawn first: with none picked "Pick a spawn first." stands where the line comes
        r.g.run("call %s %s.SetSpawn %s" % (e2e.PLUGIN, r.g.mod("runmode"), YACHT), "wait 0.3")
        if r.g.get(e2e.PLUGIN, r.g.mod("runmode") + ".Spawn").strip('"') != YACHT:
            r.stop("ZZ Bravo did not take the spawn")
        page(r, "zz-alpha")
        wide = float(tab(r, "_pageW"))
        lw = round(wide * 0.47) if wide < 1100 else round((wide - 40) / 2)
        b = r.g.run("call static:ForestOverlay.Data.RunsBoard MenuRows 440.5 30 22 false")[0]
        vis = int(re.search(r"returned (\d+)", "\n".join(b.lines)).group(1)) + 1
        for i in (1, 2, 4):
            click(r, 200, 148 + 62 + i * 30 + 15)
            r.read(size + ", a click on row %d of the board: the picked run" % (i + 1), "that row's", [tab(r, "_pickedRun.AttemptId"), tab(r, "_mRun[%d].AttemptId" % i)],
                   lambda v: v[0] == v[1])
        r.look(size + ", the split table on the right is that run's", r.shot("picked" + name))
        under = 148 + 62 + vis * 30 + 14 + 12
        click(r, lw + 40 + 30, under)
        r.read(size + ", COMPARE: the run raced", "the picked one", [r.g.get(e2e.PLUGIN, r.g.mod("runtimer") + ".BoardComparisonNow.AttemptId").strip('"'), tab(r, "_pickedRun.AttemptId")],
               lambda v: v[0] and v[0] == v[1])
        r.look(size + ", COMPARING and its line", r.shot("comparing" + name))
        page(r, "zz-bravo")
        r.read(size + ", another category: the line", "Back to Best: ...", r.g.get(e2e.PLUGIN, r.g.mod("runtimer") + ".BoardComparisonNote").strip('"'),
               lambda v: v.startswith("Back to Best: "))
        r.look(size + ", 'Back to Best' said once on the page", r.shot("back" + name))
        r.g.run("tab close", "wait 0.5")
        open_runs(r)
        r.read(size + ", F2 closed and opened: that line", "gone", r.g.get(e2e.PLUGIN, r.g.mod("runtimer") + ".BoardComparisonNote").strip('"') or "gone", lambda v: v == "gone")
        r.set("runstab", "Ctx.Network.Refresh.Value", "false")
        r.g.run("tab close", "wait 0.3")
        open_runs(r)
        page(r, "zz-bravo")
        n = len(r.site.asked)
        click(r, 45, 148 + 62 + vis * 30 + 14 + 28 + 11)
        r.g.run("wait 1.5")
        r.read(size + ", CHECK NOW: board requests it made", "1 or more", len([a for a in r.site.asked[n:] if "board.txt" in a]), lambda v: v > 0)
        r.g.run("set %s true" % path(r, "Ctx.Network.Refresh.Value"))


def box_clicks(r):
    undo_all(r)
    open_runs(r)
    page(r, "zz-any")
    other_mod(r, True)
    call(r, "PlayNow", "round")
    wide = float(tab(r, "_pageW"))
    before = [tab(r, "_pickedId"), tab(r, "_view"), tab(r, "_ddSpawn.IsOpen")]
    for x in (0.4, 0.5, 0.6):
        click(r, wide * x, 64 + 45)
    r.read("three clicks inside the warning box: box, page behind", "open, unchanged",
           [tab(r, "_nav.WarnOpen"), [tab(r, "_pickedId"), tab(r, "_view"), tab(r, "_ddSpawn.IsOpen")] == before], lambda v: v == ["True", True])
    click(r, 200, 148 + 62 + 5 * 30 + 15)
    r.read("a click outside it, on a board row: box, page behind", "closed, unchanged",
           [tab(r, "_nav.WarnOpen"), [tab(r, "_pickedId"), tab(r, "_view"), tab(r, "_ddSpawn.IsOpen")] == before], lambda v: v == ["False", True])


def through(r):
    """Clicks on the menu over a game, the axe in the hand (T-1016 step 2)."""
    undo_all(r)
    e2e.load_slot(r.context(), e2e.SLOT)
    axe = "80"
    hand = lambda: r.g.get("static:TheForest.Utils.LocalPlayer", "Inventory.RightHand._itemId")
    r.g.run("wait 4")
    for again in range(3):   # right after a load the game can put it away again
        r.g.run("call static:TheForest.Utils.LocalPlayer Inventory.Equip %s false" % axe, "wait 2")
        if hand() == axe:
            break
    if hand() != axe:
        r.stop("the plane axe did not come to the hand")
    open_runs(r)
    if not paused(r):
        r.stop("the pause menu closed as Runs opened over it")
    page(r, "zz-any")
    wide = float(tab(r, "_pageW"))
    for i in range(10):
        click(r, wide * (0.3 + 0.06 * i), 560)
    r.g.run("set %s true" % path(r, "_nav.RulesOpen"), "wait 0.3")
    r.read("ten clicks on empty places and RULES: the pause menu", "still open", str(paused(r)), lambda v: v == "True")
    r.look("the menu after the clicks", r.shot("through"))
    r.g.run("set %s false" % path(r, "_nav.RulesOpen"), "tab close", "wait 0.3", "call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.25")
    r.shot("swing1")
    r.g.run("wait 0.3")
    r.shot("swing2")
    r.read("the hand after it", axe, hand(), lambda v: v == axe)
    r.look("the game right after, twice: the axe in the hand, no swing, no pointer left", "swing1", "swing2")
    e2e.to_title(r.context())


def death(r):
    """T-1016 step 1: a death with the command line open (the game runs on under it): the pointer stays where it was."""
    undo_all(r)
    e2e.load_slot(r.context(), e2e.SLOT)
    line = r.g.mod("commandline")
    r.cheats(GodMode=False)
    r.set("deaths", "_choiceCfg.Value", "GameDeath")
    r.g.run("call %s %s.TogglePanel" % (e2e.PLUGIN, line), "wait 0.5")
    if r.g.get(e2e.PLUGIN, line + ".PanelOpen") != "True":
        r.stop("the command line did not open in play")
    r.real("hover", 0, 60, 60)
    r.g.run("wait 0.3")
    deaths = "static:ForestOverlay.Game.DeathHooks"
    n = int(r.g.get(deaths, "Deaths"))
    r.g.run("call player PlayerStats.Hit 1000 true Physical", "wait 6")
    died = int(r.g.get(deaths, "Deaths")) - n
    if died != 1:
        r.stop("%d deaths, not one: the pointer says nothing" % died)
    where = [e2e.parse_value(b.lines[0]) for b in r.g.run("get static:UnityEngine.Input mousePosition", "get static:UnityEngine.Cursor visible",
                                                            "get static:UnityEngine.Cursor lockState")]
    high = float(r.g.get("static:UnityEngine.Screen", "height"))

    def corner(v):
        x, y = [float(n) for n in re.findall(r"-?[\d.]+", v[0])[:2]]
        return abs(x - 60) < 25 and abs(high - y - 60) < 25 and v[1] == "True" and v[2] == "None"
    r.read("6 s after a death with the command line open, the pointer put at 60, 60: place (from below), seen, lock", "there, True, None", where, corner)
    r.look("the pointer in the corner, the command line still open", r.shot("death"))
    r.g.run("call %s %s.TogglePanel" % (e2e.PLUGIN, line), "wait 1", errors_ok=True)
    e2e.to_title(r.context())
    r.by_hand("the same death with On death = Reload save, then one that ends at the title: SINGLE PLAYER opens by a click")


LEFT = {"T-0748": "the page with both files (round 44)", "T-0960": "two columns with both files (round 44)", "T-0963": "KEYS and both files (rounds 44, 53)", "T-0593": "1440p, 4K and the other tabs", "T-1052": "PAINT with a dotless spot, a pressed key in Red and Blue",
        "T-1394": "ADD KEY that ends with its page", "T-1441": "its other steps (round 20)", "T-1442": "its other steps (round 20), a line on a key during a run",
        "T-2193": "Settings > GAME (round 45 step 6), the QA tab (round 45 step 7), another palette (T-2193.md 7 to 9)"}

STEPS = [
    ("1", "list, page, spawn list, RULES and the warning box at four sizes", ["T-0593", "T-0594", "T-1012", "T-1013", "T-1015", "T-0605", "T-0740", "T-1052"], pages, False),
    ("3", "the board: difficulties, speedrun.com rows, CHECK NOW", ["T-0738", "T-1394", "T-0867", "T-2193"], boards, False),
    ("3w", "the lines' width on the list and a page", ["T-0988"], rules, False),
    ("5", "`run` with difficulty and spawn", ["T-2194"], commands, False),
    ("5s", "GENERAL in the run file", ["T-0748", "T-0960", "T-0963"], run_file_general, False),
    ("5r", "the run file's command line: no practice word", ["T-1441", "T-1442"], run_file_words, False),
    ("1r", "five runs: the own best at once, NOT VALID with its reason, abort and the next", ["T-2503", "T-2551", "T-1394", "T-0694", "T-0740", "T-2194"], runs, False),
    ("6", "settings over a restart of the game, the log", ["T-2193"], restart, False),
    ("1k", "arrows, ENTER, ESC and clicks at four sizes", ["T-0594", "T-0694", "T-0696", "T-0605", "T-1013"], keys, True),
    ("2k", "a click outside the open list", ["T-1013"], outside, True),
    ("3k", "three runs, COMPARE and CHECK NOW by the mouse", ["T-2193", "T-0867", "T-2503"], board_clicks, True),
    ("4k", "clicks in and beside the warning box", ["T-0740", "T-1052"], box_clicks, True),
    ("4s", "clicks on the menu over a game, the axe in the hand", ["T-1016"], through, True),
    ("4d", "a death with the command line open", ["T-1016"], death, True),
]
