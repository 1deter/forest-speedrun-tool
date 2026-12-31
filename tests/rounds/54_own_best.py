"""Round 54: which saved runs count as a category's own best (T-2545, T-2554 to T-2556; v0.24.513), and what is kept of a
run left for another game (T-2550). Not in the test plan:
the parts of that release that decide what a run is. The run file alone, a local website. The runs it reads are made
here: a copy cut short, one of an older route, one with no route; each faster than a run played can be, so that one
counted by mistake shows. Played by scripts/play-round.py."""
import hashlib
import re
import time

import e2e

NAME = "what counts as a run, and as the own best"
FILES = "run"
START = "title"

_NEW = "difficulty = normal\nversion = 0\nstart = newgame\ncreative = any\nstatus = published\nclock = control\nend = event first-input"
SPOT, SPAWN = "s-00000000aab1", "planecrashPos3"
STATE = (e2e.ROOT / "tests" / "e2e" / "states" / "normal.fosave").read_text(encoding="utf-8")
RESUME = re.search(r"(?m)^resume = (\S+)", STATE).group(1)   # what a run spot's save is known by (SavestateFile.HashedText)
SITE = {"zz-good": "name = ZZ Good\n" + _NEW, "zz-cut": "name = ZZ Cut\n" + _NEW, "zz-older": "name = ZZ Older\n" + _NEW,
        "zz-empty": "name = ZZ Empty\n" + _NEW,
        "zz-run": "name = ZZ Run spot\nversion = 0\nstart = hand\nspot = %s\nstarthash = %s\nstatus = published\nend = event crafted-bomb-timed"
                  % (SPOT, hashlib.sha256(RESUME.encode()).hexdigest())}
SPOTS = {SPOT: "ForestOverlay segment 1\nexported = 2026-12-25 08:00:00\nplugin   = website\n\n[segment]\nid       = %s\nname     = zz run spot\n"
               "spawn    = 895.31 100.30 348.87 0.00 0.00\nstart    = event first-input\nend      = event end-button\n\n[startstate]\n%s\n" % (SPOT, STATE.strip())}
MADE = 0.75      # seconds: no run played here is as fast

T = {}           # category: the time it was played in, for the step after


def run_text(cid, route="", end=True):
    """A finished run as the overlay writes it, three places long; without `end` its last line is missing, as in a copy cut short."""
    head = "anchor|newgame-%s\nrecorded|2026-12-24T09:00:00.0000000Z\nduration|%.3f\nends|1\n" % (cid, MADE)
    walk = "".join("s|%.3f|895.310|100.300|%.3f|0.000\n" % (i * MADE / 2, 348.87 + i) for i in range(3))
    return head + ("route|%s\n" % route if route else "") + walk + ("end\n" if end else "")


def put(cid, text):
    folder = e2e.CONFIG / "runs" / ("newgame-" + cid)
    folder.mkdir(parents=True, exist_ok=True)
    (folder / ("20261224_090000_%.3f.run" % MADE)).write_bytes(text.encode())


def saved():
    """The made runs, where the overlay looks for them."""
    put("zz-good", run_text("zz-good"))
    put("zz-cut", run_text("zz-cut", end=False))
    put("zz-older", run_text("zz-older", route="0123456789abcdef"))


def menus(r):
    return r.shared("01_run_menus")


def run2(r):
    return r.shared("02_clean_run")


def rows(r):
    """{category: its place in the list}, once the site's list is there."""
    m, found = menus(r), {}
    m.call(r, "GoToList")

    def read():
        for i, cid in enumerate(m.many(r, *["_lrows[%d].Cat.Id" % i for i in range(9)])):
            if cid:
                found[cid] = i
        return set(SITE) <= set(found)
    r.until("the five categories in the list", read, 40)
    return {c: found.get(c, 0) for c in SITE}


def bests(r):
    """{category: [its own best, what its row says]}. The list reads one category's runs after another."""
    menus(r).open_runs(r)
    at = rows(r)
    r.g.run("wait 5")
    got = menus(r).many(r, *[f % at[c] for c in SITE for f in ("_lrows[%d].Own.Best", "_lrows[%d].Best")])
    return {c: got[2 * i:2 * i + 2] for i, c in enumerate(SITE)}


def is_time(v, want):
    try:
        return abs(float(v[0]) - want) < 0.01
    except (TypeError, ValueError):
        return False


def line_of(r, cid, mark):
    """The last line of the log on a category's own runs."""
    found = re.findall(r"Runs tab: own runs of %s: ([^\r\n]*)" % re.escape(cid), r.said(mark) or "")
    return found[-1] if found else None


def page_of(r, cid, says):
    m = menus(r)
    m.call(r, "OpenCategory", "@%s::%s" % tuple(m.path(r, "_lrows[%d].Cat" % rows(r)[cid]).split(" ")))
    r.g.run("wait 3")   # its board
    r.look("%s's page: NO RUN TO SHOW and under it '%s'" % (cid, says), r.shot("page-" + cid))
    m.call(r, "GoToList")


def judge(r, when, want):
    got = bests(r)
    r.look("the list %s" % when, r.shot("list-" + re.sub(r"\W+", "-", when)))
    for cid, v in want.items():
        if isinstance(v, str):
            r.read("%s: %s" % (when, cid), v, got[cid][1], lambda x, v=v: x == v)
        else:
            r.read("%s: %s, the own best" % (when, cid), "%.3f" % v, got[cid], lambda x, v=v: is_time(x, v))


def from_disk(r):
    r.restart_game(saved)
    mark = r.mark()
    judge(r, "none played yet", {"zz-good": MADE, "zz-cut": "NOT READ", "zz-older": "OLDER VERSION", "zz-empty": "NO RUN YET", "zz-run": "NO RUN YET"})
    r.read("the log on zz-cut", "1 saved, 1 not read", line_of(r, "zz-cut", mark), lambda v: "1 saved" in v and "1 not read" in v and "best none" in v)
    r.read("the log names the cut file's fault", "a run cut short", "a run cut short" in (r.said(mark) or ""), lambda v: v is True)
    r.read("the log on zz-older", "1 on an older route, best none", line_of(r, "zz-older", mark), lambda v: "1 on an older route" in v and "best none" in v)
    page_of(r, "zz-cut", "Saved runs not all read: the log names them.")
    page_of(r, "zz-older", "Runs from an older version of this category do not count here.")
    r.g.run("tab close", "wait 0.3")


def played(r):
    """Each category's list row while the timer holds it, and once another one is held."""
    r.restart_game(saved)
    T.clear()
    run2(r).free(r)
    r.g.run("newrun zz-cut Normal " + SPAWN, timeout=240)   # held by the timer, no run of it finished (T-2556)
    r.until("the run of zz-cut", lambda: run2(r).running(r) and not run2(r).covered(r), 240)
    run2(r).free(r)
    judge(r, "zz-cut started and given up", {"zz-cut": "NOT READ", "zz-older": "OLDER VERSION", "zz-good": MADE})
    page_of(r, "zz-cut", "Saved runs not all read: the log names them.")
    r.g.run("tab close", "wait 0.3")
    during(r)
    for cid in ("zz-cut", "zz-older", "zz-good"):
        run2(r).free(r)
        t = menus(r).a_run(r, "%s Normal %s" % (cid, SPAWN), 2)
        T[cid] = min(t, MADE) if cid == "zz-good" else min(t, T.get(cid, t))
        judge(r, "%s played in %.3f" % (cid, t), dict(T))
        r.g.run("tab close", "wait 0.3")
    spot_run(r)
    judge(r, "the run spot's category played in %.3f" % T["zz-run"], dict(T))
    r.g.run("tab close", "wait 0.3")
    r.restart_game()
    mark = r.mark()   # a new log
    judge(r, "the game started again", dict(T, **{"zz-empty": "NO RUN YET"}))
    r.read("the log on the run spot's category", "1 saved, 1 the runner's, 1 finished, its time", line_of(r, "zz-run", mark),
           lambda v: v.startswith("1 saved, 1 the runner's, 1 finished, best ") and is_time([v.split("best ")[1].split(",")[0].rstrip(".")], T["zz-run"]))
    r.g.run("tab close", "wait 0.3")


def during(r):
    """F2 in the run itself, before one is finished. Its end is the first input: should the pause menu's Esc be one, the run
    is over and its time the best."""
    two = run2(r)
    two.free(r)
    r.g.run("newrun zz-cut Normal " + SPAWN, timeout=240)
    r.until("the run of zz-cut", lambda: two.running(r) and not two.covered(r), 240)
    menus(r).open_runs(r)
    if two.running(r):
        judge(r, "in a run of zz-cut", {"zz-cut": "NOT READ"})
        r.g.run("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5")
        two.free(r)
    else:
        T["zz-cut"] = float(r.g.get(e2e.PLUGIN, r.g.mod("runresults") + "._result.Final"))
        r.by_hand("F2 in a run of a category whose only saved run is cut short: NOT READ (here the pause menu's key ended the run)")
    r.g.run("tab close", "wait 0.3")


def spot_run(r):
    """An official run of the category with a run spot: its save loaded, from the first input to a crafted bomb."""
    two = run2(r)
    two.free(r)
    r.g.run("newrun zz-run", timeout=240)
    r.until("the run spot's game", lambda: two.is_open(r) and not two.covered(r) and e2e.in_game(r.g), 240)
    r.g.run("wait 2", "axis Vertical 1 0.3", "wait 0.5")
    r.until("its clock", lambda: two.running(r), 10)
    two.craft(r, two.BOMB)
    r.until("the run's end", lambda: r.g.get(e2e.PLUGIN, r.g.mod("runresults") + "._resultsOpen") == "True", 20)
    T["zz-run"] = float(r.g.get(e2e.PLUGIN, r.g.mod("runresults") + "._result.Final"))
    time.sleep(2)   # the run on the disk


def between(r):
    """T-0866's other wording: a run of the run spot aborted, and what the restart key does next."""
    two = run2(r)
    two.free(r)
    r.set("mainwindow", (r.shared("06_timer").binding(r, "run.startNewGame") or "") + ".Entry.Value", "F7")
    r.g.run("newrun zz-run", timeout=240)
    r.until("the run spot's game", lambda: two.is_open(r) and not two.covered(r) and e2e.in_game(r.g), 240)
    two.free(r)
    r.shot("spot-aborted")
    r.read("a run of a run spot aborted: a run open, the line under the code", "False, F7 RESTARTS THE RUN", [two.mode(r, "_attemptOpen"), two.mode(r, "_codeSub.text")],
           lambda v: v == ["False", "F7 RESTARTS THE RUN"])
    r.read("what the timer says of the next run (the notice's words)", "at the spot again, no new game", r.g.get(e2e.PLUGIN, r.g.mod("runtimer") + ".Status").strip('"'),
           lambda v: v == "Run aborted. The next run starts at the spot again.")
    r.look("the notice of the abort: RUN ABORTED, the next run starts at the spot again", "spot-aborted", crop=(0.25, 0, 0.75, 0.25))
    r.g.run("wait 6")     # the notice of the abort is gone
    r.look("the code box between two runs of a run spot: F7 RESTARTS THE RUN under it, whole", r.shot("between"), crop=two.CODE)


def left_for_a_save(r):
    """A save loaded in an open run (round 2's 3l has the pictures): the attempt ends there, nothing of that game is in its log."""
    two, report = run2(r), r.shared("run_report")
    report.sending(r)
    two.free(r)
    two.look_first(r)
    r.g.run("newrun zz-older Normal " + SPAWN, timeout=240)
    r.until("the run", lambda: two.running(r) and not two.covered(r), 240)
    r.g.run("wait 5")   # some steps of its own
    place = lambda: e2e.parse_vec(r.g.get("player", "Transform.position"))
    mark, ours, stood = r.mark(), two.mode(r, "_attemptId"), place()
    ended = lambda: re.findall(r"attempt \d+ ended - ([^;\r\n]*)", r.said(mark) or "")
    r.g.run("set static:TheForest.Utils.GameSetup Slot %d" % e2e.SLOT)
    r.g.run("call %s %s._loader.LoadSlotWithoutMenu" % (e2e.PLUGIN, r.g.mod("deaths")))
    r.until("the loading screen", lambda: two.loading(r), 15)
    r.until("the save's game", lambda: not two.loading(r) and e2e.in_game(r.g), 120)
    r.g.run("wait 5")
    away = e2e.dist(place(), stood)
    r.read("the log: why the attempt ended", "once, a game was loaded outside the run", ended(), lambda v: len(v) == 1 and "a game was loaded outside the run" in v[0])
    page = report.on_site(r, ours)
    r.read("its page: why it ended", "another game loaded", page.get("endReason"), lambda v: v == "another game loaded")
    code, text = r.site.http("GET", "/api/attempts/%s/log" % ours, admin=True)
    steps = re.findall(r"(?m)^step\|\d+\|\d+\|[^|]*\|(-?\d+)\|(-?\d+)\|(-?\d+)", text) if code == 200 else []
    far = [s for s in steps if e2e.dist([int(n) / 100.0 for n in s], stood) > 40]
    if away < 80:
        r.stop("the save's player stands %.0f m from the run's place: its steps can't be told apart" % away)
    r.read("its steps with a place, how many of them in the save's game (%.0f m off)" % away, "some, none", [len(steps), len(far)], lambda v: v[0] > 0 and v[1] == 0)
    e2e.to_title(r.context())
    r.g.run("wait 2")
    r.read("the title screen ends nothing a second time", "still once", len(ended()), lambda v: v == 1)
    r.g.run("newrun zz-older Normal " + SPAWN, timeout=240)
    r.until("the next run", lambda: two.running(r) and not two.covered(r), 240)
    r.read("START RUN after it: a new attempt with codes", "another id", two.mode(r, "_attemptId"), lambda v: v.startswith("a-") and v != ours)
    two.free(r)
    r.g.run("wait 1")
    e2e.to_title(r.context())


LEFT = {"T-2550": "a reload on death and RESTART RUN in a run, as before (rounds 4 and 2 --alone)",
        "T-2545": "a run sent to the site reads there (round 3 step 3, its page)"}

STEPS = [
    ("1", "runs on disk: one good, one cut short, one of an older route, none", ["T-2545", "T-2554"], from_disk, False),
    ("2", "each played, then the run spot's; the same bests after a restart", ["T-2554", "T-2555", "T-2556"], played, False),
    ("4", "the restart key's line between two runs of a run spot", ["T-0866"], between, False),
    ("3", "a run left for a save: ended there, nothing of the other game in its log", ["T-2550"], left_for_a_save, False),
]
