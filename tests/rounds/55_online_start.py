"""Round 55: WATCH of an online run whose spot, or that version of it, is not on this PC (T-2662, T-2663), against a
website of the round's own that can keep silent or send slowly. Played by scripts/play-round.py; nothing goes to the
live site and the overlay's folder comes back whole."""
import hashlib
import re
import time

import e2e

NAME = "online runs of spots not here"
FILES = "both"
SITE = {}
WEB, NAME_ON_SITE = "s-00000000ae01", "Not on this PC"
MINE = "e2e-r55-mine"
ONLINE = {WEB: NAME_ON_SITE}
SPOTS = {}          # the round's own spot, once it is made: source()
SPLITS, OTHER = ["Site one", "Site two"], ["Here one"]
RUN = 551
NOTICE = "SPOT'S START NOT FETCHED"
FETCHED, SHOWN_ON = "its start fetched for the replay", "shown on the website's version of"
QUIET, MOST = 5, 8  # seconds WATCH waits for a silent site; the most until the replay is on, the asking and the bridge in it


def page(r):
    """Round 17's helpers, for this round's spot."""
    m = r.shared("17_practice_online")
    m.NAMES = ONLINE
    return m


def run_get(r, name):
    return r.shared("replays").get(r, name)


def source(r):
    """A spot of this runner with checkpoints, a start state and a run; the website then has it all under another id."""
    f, x, v = r.load("08_first_move"), r.shared("files"), r.shared("replays")
    y = v.calm(r)
    if r.site.runs.get(RUN):
        return y
    v.clock(r).make_state(r, MINE, (f.X, y, f.Z))
    state = (x.STATES / (MINE + ".fosave")).read_text(encoding="utf-8-sig")
    data = re.search(r"(?m)^data = (.*)$", state)
    if not data:
        r.stop("the captured start has no data line")
        return y
    more = "startstate = %s\n%s" % (hashlib.sha256(data.group(1).strip().encode()).hexdigest(), r.shared("practice_page").checkpoints(r, SPLITS, y))
    e2e.segments(r.context(), f.spot(MINE, f.X, y, f.Z, more=more))
    r.g.run("release all", "tab close", "select " + MINE, "restart " + MINE, timeout=300)
    r.until("the wait for the first move", lambda: f.holding(r.g), 60)
    r.g.run("wait 0.5", "axis Vertical 1 3", "wait 3.2", "release all")
    r.until("the run on disk", lambda: len(x.runs(MINE)) > 0, 15)
    r.g.run("call %s %s.CloseResults" % (e2e.PLUGIN, r.g.mod("runresults")), "tab close")
    if not x.runs(MINE):
        r.stop("no run was kept, so the website has none to send")
        return y
    r.site.spots[WEB] = ("ForestOverlay segment 1\nexported = 2026-12-30 08:00:00\nplugin   = website\n\n" +
                         f.spot(WEB, f.X, y, f.Z, more=more).strip().replace("name     = " + WEB, "name     = " + NAME_ON_SITE) + "\n\n[startstate]\n" + state)
    r.site.times[WEB] = page(r).board((RUN, 9.5, "Other runner"))
    r.site.runs[RUN] = x.runs(MINE)[0].read_bytes()
    return y


def ready(r, here=False):
    """In a game 15 m from the spot, the run picked on Practice > ONLINE, no start of it held or refused yet."""
    f, m = r.load("08_first_move"), page(r)
    if not e2e.in_game(r.g):
        e2e.load_slot(r.context(), e2e.SLOT)
    r.site.start_wait = r.site.start_over = 0
    y = source(r)
    if not here and r.shared("files").in_list(r, WEB):
        r.stop("the website's spot is on this PC already: play the round from its start")
    r.g.run("tab close", "tp %.2f %.2f %.2f 270" % (f.X + 15, y + 0.3, f.Z), "wait 1.5")
    forget(r)
    picked(r)


def forget(r):
    r.g.run('set %s %s._lentHash ""' % (e2e.PLUGIN, r.g.mod("savestates")), 'set %s %s._noStartFor ""' % (e2e.PLUGIN, r.g.mod("practicerun")))


def picked(r):
    m = page(r)
    m.online(r)
    m.pick(r, WEB)
    m.top(r, RUN)


def words(r):
    m = page(r)
    return m.web(r, "WebSpots[%s].Message.text" % m.where(r, WEB))


def enter(r, most=60):
    """ENTER's method on the picked run: (seconds until its replay is on, the page's words on the way)."""
    v, said = r.shared("replays"), []
    v.ends_with_step(r)
    began = time.time()
    r.g.run("call " + r.shared("files").practice(r, "OnlineEnter"))
    while not v.on(r):
        now = words(r)
        if now and now not in said[-1:]:
            said.append(now)
        if time.time() - began > most:
            r.stop("no replay within %d s; the page says '%s'" % (most, now))
            break
        time.sleep(0.2)
    return round(time.time() - began, 1), said


def rows(r):
    """The split names on the timer as drawn, capitals."""
    get = lambda name: r.shared("replays").get(r, name, "runtimer")
    n = int(get("_shownRows") or 0)
    return [get("_rowNames[%d].text" % i).strip('"') for i in range(min(n, 8))]


def lines(r, mark, text):
    return len([t for t in r.said(mark).splitlines() if text in t])


def site_rows(v):
    return v[:2] == [s.upper() for s in SPLITS] and len(v) == 3


def not_here(r):
    v, x = r.shared("replays"), r.shared("files")
    ready(r)
    before = v.here(r)
    mark = r.mark()
    took, said = enter(r)
    r.g.run("wait 1")
    r.read("a run of a spot that is not here: its start fetched, the start loaded, shown on the website's version (lines of the log)", "1, 1 or more, 1",
           [lines(r, mark, FETCHED), lines(r, mark, "start restored"), lines(r, mark, SHOWN_ON)], lambda n: n[0] == 1 and n[1] >= 1 and n[2] == 1)
    r.read("the timer's splits", "SITE ONE, SITE TWO and the finish", rows(r), site_rows)
    r.look("the replay from the spot's start, the website's splits in the timer, its clock under them", r.shot("not-here"))
    v.leave(r)
    after = v.here(r)
    r.read("after it: metres from where he stood; the spot in the list here", "under 2, not there", [round(v.flat(before, after), 1), x.in_list(r, WEB)],
           lambda n: n[0] < 2 and n[1] == [])
    picked(r)
    mark = r.mark()
    enter(r)
    r.g.run("wait 1")
    r.read("watched again: starts fetched, starts loaded", "0, 1 or more", [lines(r, mark, FETCHED), lines(r, mark, "start restored")], lambda n: n[0] == 0 and n[1] >= 1)
    v.leave(r)


def silent(r):
    v, x = r.shared("replays"), r.shared("files")
    ready(r)
    r.site.start_wait = 60
    try:
        took, said = enter(r)
        shown = x.notice(r, NOTICE)
        r.read("the website silent about the start: seconds from ENTER to the replay; the notice", "%d to %d, shown" % (QUIET - 1, MOST), [took, shown],
               lambda n: QUIET - 1 <= n[0] <= MOST and n[1])
        r.read("the page's words meanwhile", "... Fetching the spot's start...", said, lambda n: any("Fetching the spot's start" in s for s in n))
        r.look("the replay in the world as it is, the notice on it", r.shot("silent"))
        r.read("the timer's splits all the same", "SITE ONE, SITE TWO and the finish", rows(r), site_rows)
        v.leave(r)
        r.until("the first notice to go", lambda: NOTICE not in x.notices(r), 20)
        picked(r)
        took, said = enter(r)
        r.read("watched again within 5 minutes: seconds, the notice", "under 3, shown", [took, x.notice(r, NOTICE)], lambda n: n[0] < 3 and n[1])
        v.leave(r)
    finally:
        r.site.start_wait = 0


def slowly(r):
    v, x = r.shared("replays"), r.shared("files")
    ready(r)
    r.site.start_over = 12
    try:
        mark = r.mark()
        took, said = enter(r, 90)
        r.read("the start sent over 12 s, a piece each second: seconds to the replay, the notice, starts fetched, starts loaded", "over 10, not shown, 1, 1 or more",
               [took, x.notice(r, NOTICE, 1), lines(r, mark, FETCHED), lines(r, mark, "start restored")], lambda n: n[0] > 10 and not n[1] and n[2] == 1 and n[3] >= 1)
        r.read("the page's last words before it", "Fetching the spot's start...", said[-1:], lambda n: len(n) == 1 and "Fetching the spot's start" in n[0])
        v.leave(r)
    finally:
        r.site.start_over = 0


def closed_meanwhile(r):
    v = r.shared("replays")
    ready(r)
    r.site.start_over = 6
    try:
        mark = r.mark()
        r.g.run("call " + r.shared("files").practice(r, "OnlineEnter"), "wait 1.5", "tab close")
        r.until("the end of the fetch", lambda: "the overlay was closed" in r.said(mark), 30)
        r.g.run("wait 2")
        r.read("the overlay closed while the start came: a replay", "off", "on" if v.on(r) else "off", lambda n: n == "off")
    finally:
        r.site.start_over = 0
    picked(r)
    mark = r.mark()
    took, said = enter(r)
    r.g.run("wait 1")
    r.read("then WATCH: starts fetched once more, starts loaded", "0, 1 or more", [lines(r, mark, FETCHED), lines(r, mark, "start restored")], lambda n: n[0] == 0 and n[1] >= 1)
    v.leave(r)


def other_version(r):
    f, v, x = r.load("08_first_move"), r.shared("replays"), r.shared("files")
    ready(r)
    y = f.ground(r.g, f.X, f.Z)
    own = x.STATES / (WEB + ".fosave")
    path = x.SEGMENTS / "e2e.txt"
    try:
        own.write_bytes((x.STATES / (MINE + ".fosave")).read_bytes())
        was = own.stat().st_mtime_ns
        e2e.segments(r.context(), f.spot(WEB, f.X, y, f.Z, more=r.shared("practice_page").checkpoints(r, OTHER, y)))
        # the timer shows the spot last started: picking it in the list is not enough
        r.g.run("tab close", "restart " + WEB, timeout=300)
        r.until("the wait for the first move at the spot here", lambda: f.holding(r.g), 60)
        r.g.run("wait 0.5")
        mine = [OTHER[0].upper()]
        r.read("another version of the spot here, picked: the timer's splits", "HERE ONE and the finish", rows(r), lambda n: n[:1] == mine and len(n) == 2)
        picked(r)
        mark = r.mark()
        enter(r)
        r.g.run("wait 1")
        r.read("WATCH of the website's run: the timer's splits", "SITE ONE, SITE TWO and the finish", rows(r), site_rows)
        r.read("its start: fetched, loaded; the words 'the one here is another version'", "1, 1 or more, 1",
               [lines(r, mark, FETCHED), lines(r, mark, "start restored"), lines(r, mark, "the one here is another version")], lambda n: n[0] == 1 and n[1] >= 1 and n[2] == 1)
        r.look("the website's two splits, no times of one's own beside them", r.shot("other-version"))
        v.leave(r)
        r.g.run("tab close", "wait 0.5")
        r.read("after it: the timer's splits; the start kept here, written again", "HERE ONE and the finish, no", [rows(r), own.stat().st_mtime_ns != was],
               lambda n: n[0][:1] == mine and len(n[0]) == 2 and not n[1])
    finally:
        if own.exists():
            own.unlink()
        if path.exists():
            path.write_text(e2e.without_spots(path.read_text(encoding="utf-8"), {WEB}), encoding="utf-8")
        r.g.run("call %s %s.Reload" % (e2e.PLUGIN, r.g.mod("practice")))


def same_version(r):
    v, x, m = r.shared("replays"), r.shared("files"), page(r)
    ready(r, here=True)
    m.downloaded(r, WEB)
    forget(r)
    picked(r)
    mark = r.mark()
    enter(r)
    r.g.run("wait 1")
    r.read("the spot downloaded, the same version: starts fetched, 'shown on' lines, starts loaded", "0, 0, 1 or more",
           [lines(r, mark, FETCHED), lines(r, mark, SHOWN_ON), lines(r, mark, "start restored")], lambda n: n[:2] == [0, 0] and n[2] >= 1)
    r.read("the timer's splits", "SITE ONE, SITE TWO and the finish", rows(r), site_rows)
    v.leave(r)


def from_title(r):
    v = r.shared("replays")
    ready(r)
    r.g.run("tab close")
    r.restart_game()
    picked(r)
    mark = r.mark()
    enter(r, 240)
    r.g.run("wait 1")
    r.read("WATCH at the title screen: the start fetched; the scene", "1, the game", [lines(r, mark, FETCHED), r.g.status().get("scene")], lambda n: n[0] == 1 and n[1] not in (None, "", "TitleScene"))
    r.look("the replay from the title screen, in the spot's own world", r.shot("from-title"))
    v.leave(r)
    r.read("after it: a run waiting or going", "none", [r.load("08_first_move").holding(r.g), v.running(r)], lambda n: n == [False, False])


def esc_while_loading(r):
    v = r.shared("replays")
    ready(r)
    before = v.here(r)
    v.ends_with_step(r)
    r.g.run("call " + r.shared("files").practice(r, "OnlineEnter"))
    r.until("the start loading", lambda: run_get(r, "_watchPending") == "True" or v.on(r), 30)
    if v.on(r):
        r.stop("the replay was on before ESC could be pressed: play the step again")
    r.real("key", 0, v.ESC, 0.05)
    r.g.run("wait 6")
    r.read("a real ESC while the start loads: a replay; metres from where he stood", "off, under 2", ["on" if v.on(r) else "off", round(v.flat(before, v.here(r)), 1)],
           lambda n: n[0] == "off" and n[1] < 2)


LEFT = {}

STEPS = [
    ("1", "a spot not here: its start fetched, the website's splits", ["T-2662", "T-2663"], not_here, False),
    ("2", "the website silent about the start: 5 s, the notice", ["T-2663"], silent, False),
    ("3", "the start coming slowly", ["T-2663"], slowly, False),
    ("4", "the overlay closed while it comes", ["T-2663"], closed_meanwhile, False),
    ("5", "another version of the spot here", ["T-2662", "T-2663"], other_version, False),
    ("6", "from the title screen", ["T-2663"], from_title, False),
    ("7", "the same version here (last: it downloads the spot)", ["T-2662", "T-2663"], same_version, False),
    ("8", "a real ESC while the start loads", ["T-2663"], esc_while_loading, True),
]
