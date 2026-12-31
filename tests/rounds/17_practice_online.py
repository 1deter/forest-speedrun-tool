"""Round 17 of the test plan (final-test-plan.md): Practice > ONLINE against a website of the round's own, which holds
spots of another runner and takes one from here. Played by scripts/play-round.py; the overlay's folder comes back whole."""
import time

import e2e

NAME = "Practice page: ONLINE"
FILES = "both"
SITE = {}
LONG, NEXT, EMPTY, BROKEN, FULL = ("s-00000000ad%02d" % i for i in (1, 2, 3, 4, 5))
MINE, BARE = "e2e-r17-mine", "e2e-r17-bare"
NAMES = {LONG: "Hanging cave to the sinkhole over the long rope and back up by the ladder", NEXT: "Yacht to the vault door", EMPTY: "No times here", BROKEN: "No board here", FULL: "Bridge from far away"}
RUNNER = "Thunderstruck Longbow Of The North Caves"
ONLINE = {sid: (name, RUNNER if sid == LONG else "Tester") for sid, name in NAMES.items()}
SPLITS = ["Rope down past the first camp of cannibals", "Water passage under the collapsed bridge"]
CHANGED = "Rope renamed online"
RUN = 501        # the number of LONG's fastest run on the website
FULL_RUN = 541


def text(sid, first=SPLITS[0]):
    """A shared spot at the rounds' flat place, as the website sends it."""
    checks = "".join("check    = box %d 95.05 -693.00 0.2 20 20\nsplit    = %s\n" % (647 - 4 * i, n) for i, n in enumerate((first, SPLITS[1])))
    return ("ForestOverlay segment 1\nexported = 2026-12-24 08:00:00\nplugin   = website\n\n[segment]\nid       = %s\nname     = %s\ncategory = Website\n"
            "spawn    = 650.00 95.15 -693.00 270 0\nstart    = event first-input\nend      = box 638 95.05 -693.00 3 60 60\n%s" % (sid, NAMES[sid], checks))


SPOTS = {sid: text(sid) for sid in NAMES}


def board(*rows):
    return "forest-board 1\n" + "".join("pb|%d|r-%016x|%g|%g;%g;%g|%s\n" % (n, n, t, t / 4, t / 2, t, name) for n, t, name in rows)


def lib(r):
    return r.shared("practice_page")


def web(r, name):
    return lib(r).files(r).get(r, "community", name).strip('"')


def ready(r):
    """In a game, the spot of this runner here with one run, the website's top times set."""
    p, f = lib(r), r.load("08_first_move")
    if not e2e.in_game(r.g):
        e2e.load_slot(r.context(), e2e.SLOT)
    r.cheats(GodMode=True, NoEnemies=True)
    if f.holding(r.g):
        f.move(r.g)
    y = f.ground(r.g, f.X, f.Z)
    x = p.files(r)
    if not x.in_list(r, MINE):
        e2e.segments(r.context(), f.spot(MINE, f.X, y + 0.1, f.Z, more=p.checkpoints(r, SPLITS, y)))
    if not x.runs(MINE):
        p.on_foot(r, MINE)
    r.site.times.update({LONG: board((RUN, 9.5, RUNNER), (502, 11.25, "Second")), NEXT: board((511, 20.5, "Next one"), (512, 21, "Next two")),
                         EMPTY: board(), BROKEN: None, FULL: board(), MINE: board((521, 8.5, "Other A"), (522, 9.5, "Other B"))})
    r.site.slow = 0
    if not x.runs(MINE):
        return r.stop("no run of %s was kept, so the website has none to send" % MINE)
    r.site.runs[RUN] = x.runs(MINE)[0].read_bytes()   # a real run at the same place


def where(r, sid):
    """The spot's place in the list of the website's spots, None when it is not there."""
    return next((i for i in range(int(web(r, "WebSpots.Count"))) if web(r, "WebSpots[%d].Spot.Id" % i) == sid), None)


def handle(r, sid):
    at = where(r, sid)
    if at is None:
        return r.stop("%s is not in the website's list" % sid) or ""
    return '"@%s::%s.WebSpots[%d]"' % (e2e.PLUGIN, r.g.mod("community"), at)


def online(r, *also):
    """Practice > ONLINE, its list read again."""
    m = r.shared("pages")
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5")
    m.typed(r, "open practice online")
    r.g.run("call %s %s.WebInvalidate" % (e2e.PLUGIN, r.g.mod("community")), "wait 0.5")
    r.until("the website's spots", lambda: web(r, "WebBusy") == "False" and all(where(r, s) is not None for s in list(NAMES) + list(also)), 30)


def pick(r, sid, read=True):
    p = lib(r)
    p.call(r, "PickOnlineSpot", handle(r, sid))
    if read:
        r.until("the times of %s" % sid, lambda: p.field(r, "_onBuiltId") == sid and int(p.field(r, "_onTopCount")) > 0, 30)
        r.g.run("wait 0.3")


def top(r, number):
    """The top time picked (0: none), as a click on its row does."""
    r.g.run("set %s %d" % (lib(r).files(r).practice(r, "_onPickRun"), number), "wait 0.4")
    if lib(r).field(r, "_onPickRun") != str(number):
        r.stop("the top time was not picked: is run %d on the page?" % number)


def at(shown, word):
    """Left edges of the text on the page, rounded."""
    return [round(t.ink[0]) for t in rows_of(shown, word)]


def rows_of(shown, word):
    return [t[0] for t in shown.texts() if t[0].text.strip().upper() == word.upper()]


def offers(shown, *words):
    return [w for w in words if rows_of(shown, w)]


def watched(r, what, sid=LONG):
    """ENTER's method on the picked top time of `sid`, until its replay is on."""
    p, v = lib(r), r.shared("replays")
    v.ends_with_step(r)
    p.call(r, "OnlineEnter")
    end = time.time() + 60
    while not v.on(r):
        if time.time() > end:
            return r.stop("%s: no replay within 60 s; the page says '%s'" % (what, web(r, "WebSpots[%s].Message.text" % where(r, sid))))
        time.sleep(0.5)


# --- step 1 ----------------------------------------------------------------------------------------------


def at_once(r):
    p, m = lib(r), r.shared("pages")
    ready(r)
    if web(r, "_details.Count") != "0":
        r.stop("the times of these spots were read before: play this step first after a start")
    online(r)
    r.site.slow = 2.5
    try:
        one, two = handle(r, LONG), handle(r, NEXT)
        call = "call %s " % p.files(r).practice(r, "PickOnlineSpot")
        r.g.run(call + one, call + two, "wait 0.3")
        page = p.frame(r, "asking")
        r.read("one spot picked and the next at once, the website slow: picked; places its name stands; missing on the page", "%s; 2, its row and the pane; nothing" % NEXT,
               [p.field(r, "_onId"), len(rows_of(page, NAMES[NEXT])), m.says(page, "Asking the website...")], lambda v: v[0] == NEXT and v[1] >= 2 and v[2] == [])
        r.read("'Asking the website...' as drawn: red, green, blue, percent", "a visible grey", p.tint(page, "Asking the website..."),
               lambda v: max(v[:3]) - min(v[:3]) <= 12 and 90 <= max(v[:3]) * v[3] / 100 <= 230)
        r.look("the page while it asks: the second spot's name, one grey line under it, no table", "asking")
        r.until("the times of the second", lambda: int(p.field(r, "_onTopCount")) > 0, 40)
        page = p.frame(r, "answered")
        r.read("its times are there: the names under RUNNER", "Next one, Next two", [p.field(r, "_onTop[%d].B.text" % i) for i in range(2)], lambda v: v == ["Next one", "Next two"])
        r.read("then: '%s' on the page, a runner of the first spot" % RUNNER[:20], "nowhere", [t for t in p.texts(page) if t.startswith(RUNNER[:20])], lambda v: v == [])
    finally:
        r.site.slow = 0


def looks(r):
    p, m = lib(r), r.shared("pages")
    ready(r)
    online(r)
    got = m.beside(r, "practice-online", ["ONLINE", "SPLIT", "RUNNER"], module="practice", scroll=None, then=lambda: pick(r, LONG))
    page = got[m.BIG][0]
    r.read("ONLINE: the upright lines' width, the level ones'", "one width",
           sorted({round(min(x.ink[2:]), 1) for x in page.rows if x.kind == "fill" and min(x.ink[2:]) <= 3 and max(x.ink[2:]) > 300}), lambda v: len(v) == 1)
    r.window(*m.BIG)
    online(r)
    pick(r, LONG)
    copy = p.files(r).in_list(r, LONG)
    if copy:
        r.stop("the spot is downloaded already, so there is no DOWNLOAD to look at: play the round from its start")
    top(r, 0)
    before = p.frame(r, "footer-spot")
    top(r, RUN)
    after = p.frame(r, "footer-time")
    r.read("DOWNLOAD's left edge with no top time picked, with one; the words beside it then", "the same place, WATCH", [at(before, "DOWNLOAD"), at(after, "DOWNLOAD"), offers(after, "WATCH")],
           lambda v: len(v[0]) == 1 and v[0] == v[1] and v[2] == ["WATCH"])
    r.look("the foot of the page: DOWNLOAD alone, then ENTER WATCH beside it and DOWNLOAD where it was", "footer-spot", "footer-time", crop=(0.3, 0.88, 1.0, 1.0))
    top(r, 0)
    for sid, want in ((EMPTY, "No times on the website for this spot yet."), (BROKEN, "Could not read the top times (answer 404).")):
        pick(r, sid, read=False)
        r.g.run("wait 3")
        shown = p.frame(r, "says-" + ("none" if sid == EMPTY else "failed"))
        r.read("%s: its line on the page" % ("a spot with no times" if sid == EMPTY else "a spot whose times can't be read"), want,
               [t for t in p.texts(shown) if "times" in t.lower() and t.endswith(".")], lambda v, want=want: v == [want])


def watch(r):
    p, v = lib(r), r.shared("replays")
    ready(r)
    r.window(1920, 1080)
    online(r)
    pick(r, LONG)
    top(r, RUN)
    before = p.frame(r, "watch-before")
    held = p.files(r).get(r, "practicerun", "_onlineRuns.Count") != "0"
    r.site.slow = 3
    mark = r.mark()
    try:
        if not held:
            v.ends_with_step(r)
            p.call(r, "OnlineEnter")
            page = p.frame(r, "fetching")
            r.read("ENTER's method on a top time, the website slow: its line; RUNNER's height before, now", "Fetching the run..., the same",
                   [offers(page, "Fetching the run..."), [round(t.ink[1]) for t in rows_of(before, "RUNNER")], [round(t.ink[1]) for t in rows_of(page, "RUNNER")]],
                   lambda v: len(v[0]) == 1 and len(v[1]) == 1 and v[1] == v[2])
            r.look("the line stands at the pane's foot and moves nothing", "fetching")
            r.until("the replay of the online run", lambda: v.on(r), 60)
        else:
            r.look("the run was fetched before in this start: its line can't be seen again")
            watched(r, "the online run")
    finally:
        r.site.slow = 0
    if not held:
        r.read("the log of the fetched run", "Site run %d, with its samples" % RUN, [t for t in r.said(mark).splitlines() if "Site run %d" % RUN in t and "samples - to watch" in t][:1], lambda v: len(v) == 1)
    r.g.run("wait 1")
    r.look("the online run plays as a replay of one's own does, its bar below", r.shot("online-replay"))
    v.leave(r)
    online(r)
    r.read("the page opened again: the run still picked", str(RUN), p.field(r, "_onPickRun"), lambda v: v == str(RUN))
    watched(r, "ENTER on the run still picked")
    r.read("ENTER's method on it, the page opened again: a replay", "on", "on" if v.on(r) else "off", lambda v: v == "on")
    v.leave(r)


def far_start(r):
    """T-1284, T-1251: Views off, a top time of a spot whose start is a Full load, watched from another spot."""
    p, v, f = lib(r), r.shared("replays"), r.load("08_first_move")
    ready(r)
    r.window(1920, 1080)
    x = p.files(r)
    if not x.runs(FULL):
        y = v.calm(r)
        r.shared("05_clock_start").make_state(r, FULL, (f.X, y, f.Z), load=True)
        e2e.segments(r.context(), f.spot(FULL, f.X, y, f.Z, more="restore  = load\n" + p.checkpoints(r, SPLITS, y)))
        p.on_foot(r, FULL)
    r.site.times[FULL] = board((FULL_RUN, 9.5, RUNNER))
    kept = x.runs(FULL)
    if not kept:
        r.stop("no run of %s was kept, so the website has none to send" % FULL)
    for one in kept[:1]:
        r.site.runs[FULL_RUN] = one.read_bytes()
    r.option("features.Views", "false")
    r.g.run("call %s %s.CloseResults" % (e2e.PLUGIN, r.g.mod("runresults")), "tab close", "select " + MINE, "go " + MINE, "wait 2")
    own = lambda: v.get(r, "Segment.Id", "runtimer").strip('"')
    if own() != MINE:
        r.stop("the timer has %s, not %s" % (own(), MINE))
    state = lambda: v.get(r, "Run.Recorder.State", "runtimer")
    armed = state()
    if armed != "Armed":
        r.stop("%s is %s, not armed" % (MINE, armed))
    online(r)
    pick(r, FULL)
    top(r, FULL_RUN)
    stood, mark = v.here(r), r.mark()
    watched(r, "the online run with a Full load start", FULL)
    r.g.run("wait 1")
    r.read("Views off, a top time watched from another spot: the spot the timer shows; why ACTIONS can't be shown; the replay's bar", "%s, nothing, drawn" % FULL,
           [v.get(r, "ViewSpot.Id", "runtimer").strip('"'), v.get(r, "ActionsBlockedNow").strip('"'), v.get(r, "BarShowing")], lambda v: v[0] == FULL and v[1] in ("", "null", "(null)") and v[2] == "True")
    r.read("the same: does its start load the level", "True", v.get(r, "_watchSpot.StartRestoreWithLoad"), lambda v: v == "True")
    r.g.run("wait 2")
    r.look("the timer names '%s', its two splits have times; the bar names it too" % FULL, r.shot("far-replay"))
    r.g.run("call %s %s.SetView Free" % (e2e.PLUGIN, r.g.mod("practicerun")), "wait 0.5")
    r.look("FREE CAM, the bar and the key row there", r.shot("far-free"))
    v.leave(r)
    r.g.run("wait 1")
    said = r.said(mark)
    r.read("the log: the website's run; that spot's start restored", "each once", [said.count("Site run %d (" % FULL_RUN), said.count("Replay camera: start restored,")], lambda v: v == [1, 1])
    r.read("after ESC's method: the timer's spot, its state; metres from where he stood; metres walked", "%s, %s, under 0.5, above 0.3" % (MINE, armed), [own(), state(), round(e2e.dist(stood, v.here(r)), 1), v.free(r)],
           lambda v: v[0] == MINE and v[1] == "Armed" and v[2] < 0.5 and v[3] > 0.3)
    r.look("the timer shows %s again" % MINE, r.shot("far-after"))


# --- step 2 ----------------------------------------------------------------------------------------------


def downloaded(r, sid=LONG):
    """A copy of the spot here, by DOWNLOAD's own method."""
    p = lib(r)
    online(r)
    pick(r, sid)
    top(r, 0)
    if not p.files(r).in_list(r, sid):
        p.call(r, "OnlineDownload")
        r.until("the copy of " + sid, lambda: p.files(r).in_list(r, sid) and web(r, "WebBusy") == "False", 30)
        r.g.run("wait 0.5")


def download(r):
    p, m = lib(r), r.shared("pages")
    ready(r)
    r.window(*m.BIG)
    r.site.spots[LONG] = text(LONG)
    downloaded(r)
    page = p.frame(r, "copy")
    r.read("after DOWNLOAD: the spot RESTART and DUPLICATE act on", LONG, p.field(r, "_selected.Id"), lambda v: v == LONG)
    r.read("then the page: RESTART, TOP TIMES, ATTEMPTS, SPLIT missing; DOWNLOAD, UPDATE, REPLACE there", "none, none",
           [m.says(page, "RESTART", "TOP TIMES", "ATTEMPTS", "SPLIT"), offers(page, "DOWNLOAD", "UPDATE", "REPLACE")], lambda v: v == [[], []])
    r.read("the word RESTART as drawn (red, green, blue, %)", "white or grey, no gold", p.tint(page, "RESTART"), lambda v: v[0] == v[1] == v[2])
    r.look("a downloaded spot: nothing is gold but the picked row and what is picked", "copy")

    kept = e2e.CONFIG / "segments" / "website.txt"
    held = lambda: kept.read_text(encoding="utf-8-sig") if kept.exists() else ""
    was = held()
    if SPLITS[0] not in was or CHANGED in was:
        r.stop("website.txt does not hold the copy as it was downloaded")
    mark = r.mark()
    r.site.spots[LONG] = text(LONG, CHANGED)
    online(r)
    r.until("the copy to follow the website", lambda: "auto-updated '%s'" % LONG in r.said(mark), 40)
    r.read("a split renamed on the website, nothing pressed: its name in website.txt", CHANGED, CHANGED if CHANGED in held() else "the old one", lambda v: v == CHANGED)
    pick(r, LONG)
    n = len(p.files(r).in_list(r, LONG))
    p.call(r, "Duplicate")
    r.g.run("wait 0.5")
    r.read("DUPLICATE's method on the copy: the spot picked now, is it the website's; the copy still here", "'... (copy)', another id, True",
           [p.field(r, "_selected.Name"), p.field(r, "_selected.Id"), n == 1], lambda v: v[0] == NAMES[LONG] + " (copy)" and v[1] != LONG and v[2])


# --- step 3 ----------------------------------------------------------------------------------------------


def taken_away(r):
    p, m = lib(r), r.shared("pages")
    x = p.files(r)
    ready(r)
    r.window(*m.BIG)
    r.shared("run_report").sending(r)
    r.site.times.pop(MINE)          # its own board, as the site keeps it
    r.g.run("tab close", "select " + MINE, "wait 0.5")
    mark = r.mark()
    p.call(r, "UploadSaved", p.handle(r, "_selected"))
    r.until("the spot of this runner on the website", lambda: " new, " in r.said(mark) or " refused" in r.said(mark), 90)
    online(r, MINE)
    r.g.run("wait 2.5")             # the page asks for its own id every two seconds
    pick(r, MINE)
    page = p.frame(r, "own")
    r.read("a spot of this runner that is online and here: DELETE ONLINE, RESTART missing; DOWNLOAD, UPDATE, REPLACE there", "none, none",
           [m.says(page, "DELETE ONLINE", "RESTART"), offers(page, "DOWNLOAD", "UPDATE", "REPLACE")], lambda v: v == [[], []])
    pick(r, LONG)
    r.read("someone else's: DELETE ONLINE", "not offered", offers(p.frame(r, "others"), "DELETE ONLINE"), lambda v: v == [])

    pick(r, MINE)
    p.call(r, "AskDeleteOnline", handle(r, MINE))
    r.read("DELETE ONLINE's method: the box", "Take it off the website?, what goes and what stays", p.box(r), lambda v: v[0] == "Take it off the website?" and "local spot stays" in v[1])
    r.look("one box over the page, nothing cut in it", r.shot("box-online"))
    p.answer(r, yes=False)
    r.read("BACK: the box; the spot in the website's list", "none, there", [p.box(r), where(r, MINE) is not None], lambda v: v == ["none", True])
    mark = r.mark()
    p.call(r, "AskDeleteOnline", handle(r, MINE))
    p.answer(r)
    r.until("the website's answer", lambda: "Delete: '%s'" % MINE in r.said(mark), 40)
    r.g.run("wait 1")
    page = p.frame(r, "deleted")
    r.read("DELETE: the website's answer, the spot in its list, in the list here", "HTTP 200, gone, still here",
           ["HTTP 200" in r.said(mark), where(r, MINE) is None, x.in_list(r, MINE) == [MINE]], lambda v: v == [True, True, True])
    r.read("lines on the page that say it went", "one at the most", [t for t in p.texts(page) if "off the website" in t.lower()], lambda v: len(v) <= 1)

    downloaded(r)
    p.call(r, "AskRemoveCopy", handle(r, LONG))
    r.read("removing the downloaded copy: the box", "Remove the downloaded copy?, what goes", p.box(r), lambda v: v[0] == "Remove the downloaded copy?" and len(v[1]) > 5)
    p.answer(r)
    r.until("the copy gone", lambda: not x.in_list(r, LONG), 15)
    r.g.run("wait 0.5")
    page = p.frame(r, "removed")
    r.read("the copy gone: DOWNLOAD missing; older answers still on the page", "none, none",
           [m.says(page, "DOWNLOAD"), [t for t in p.texts(page) if t.rstrip(".").lower() in ("now in local", "same as the website's", "already in local", "downloaded")]], lambda v: v == [[], []])


# --- step 4 ----------------------------------------------------------------------------------------------


def switched_off(r):
    p, m = lib(r), r.shared("pages")
    x = p.files(r)
    ready(r)
    r.window(*m.BIG)
    r.g.run("tab close", "select " + MINE, "go " + MINE, "wait 1", "call %s %s.FetchBoard" % (e2e.PLUGIN, r.g.mod("practicerun")))   # step 3 may have read another one
    others = lambda: int(x.get(r, "practicerun", "_others.Count"))
    r.until("the other runners of the spot", lambda: others() > 0, 40)

    def choices():
        r.g.run("call %s %s.CompareNames" % (e2e.PLUGIN, r.g.mod("practicerun")))
        return int(x.get(r, "practicerun", "_cmpItems.Length"))
    r.read("Online on: other runners, the rows of Compare to", "2, 6", [others(), choices()], lambda v: v == [2, 6])
    r.option("features.Online", "off")
    r.g.run("wait 1")
    mark = r.mark()
    r.g.run("select " + MINE, "go " + MINE, "wait 3")
    r.read("Online off: other runners, the rows of Compare to, lines of the log that a board was read", "0, 4, none",
           [others(), choices(), [t for t in r.said(mark).splitlines() if "Site board '" in t]], lambda v: v == [0, 4, []])
    m.typed(r, "open practice local")
    r.set("practice", "_page", "Online")
    r.g.run("wait 0.6")
    page = p.frame(r, "online-off")
    r.read("Online off, the ONLINE page: lines that say so; the website's spots in the list", "one, naming Settings > GENERAL; none",
           [[t for t in p.texts(page) if t.startswith("Online is off")], offers(page, *NAMES.values())], lambda v: len(v[0]) == 1 and "Settings > GENERAL" in v[0][0] and v[1] == [])
    r.look("the empty page: one grey sentence at the right, nothing at the left", "online-off")
    r.option("features.Online", "on")
    r.g.run("tab close", "wait 0.5")
    r.until("the other runners again", lambda: others() > 0, 40)
    r.read("Online on again: other runners, the rows of Compare to", "2, 6", [others(), choices()], lambda v: v == [2, 6])


# --- alone -----------------------------------------------------------------------------------------------


def real_enter(r):
    p, v = lib(r), r.shared("replays")
    ready(r)
    r.window(1920, 1080)
    online(r)
    pick(r, LONG)
    top(r, 0)
    rows = rows_of(p.frame(r, "click-row"), p.field(r, "_onTop[0].C.text"))   # its time: drawn last under TOP TIMES
    if not rows:
        return r.stop("the row of the fastest run was not found on the page")
    x, y, w, h = rows[-1].ink
    r.real("click", 0, int(x + w / 2), int(y + h / 2))
    r.g.run("wait 0.5")
    r.read("a real click on the fastest run's row: the run picked", str(RUN), p.field(r, "_onPickRun"), lambda v: v == str(RUN))
    v.ends_with_step(r)
    for what in ("the page as it was", "the page opened again"):
        r.real("key", 0, "1c", 0.05)
        r.until("a real ENTER, %s: the replay" % what, lambda: v.on(r), 60)
        r.read("a real ENTER on the picked run, %s: a replay" % what, "on", "on" if v.on(r) else "off", lambda v: v == "on")
        v.leave(r)
        online(r)


def by_mouse(r):
    """A word no spot has typed into Find; On the site ticked for a spot with no run. Real clicks and keys."""
    p, m, f = lib(r), r.shared("pages"), r.load("08_first_move")
    ready(r)
    r.window(1920, 1080)

    def click(shown, word):
        found = rows_of(shown, word)
        if not found:
            return r.stop("'%s' was not found on the page" % word)
        x, y, w, h = found[0].ink
        r.real("click", 0.2, round(x + w / 2), round(y + h / 2))
        r.g.run("wait 0.5")

    if not p.files(r).in_list(r, BARE):
        e2e.segments(r.context(), f.spot(BARE, f.X, f.ground(r.g, f.X, f.Z) + 0.1, f.Z))
    p.show(r, BARE, p.EDIT)
    click(p.frame(r, "on-site"), "On the site")
    shown = p.frame(r, "on-site-ticked")
    r.read("On the site clicked for a spot with no run: the line under it; the spot on the website", "Nothing to send yet: finish a timed run first., no",
           [m.says(shown, "Nothing to send yet: finish a timed run first."), where(r, BARE) is not None], lambda v: v == [[], False])
    r.look("EDIT of a spot with no run: On the site has no tick, the line says why", r.shot("on-site-ticked"))

    online(r)
    r.undo('set %s ""' % p.files(r).practice(r, "_filter"))
    click(p.frame(r, "find"), "Find")
    for scan in ("2d", "2c", "10"):     # x, z, q
        r.real("key", 0.1, scan, 0.05, 1, 0.05)
    r.g.run("wait 0.5")
    shown = p.frame(r, "find-nothing")
    r.read("xzq typed into Find: the field; the line on the page; rows left", "xzq, No spot matches., none",
           [p.field(r, "_filter").strip('"'), m.says(shown, "No spot matches."), [n for n in NAMES.values() if rows_of(shown, n)]], lambda v: v[0].lower() == "xzq" and v[1:] == [[], []])
    r.look("ONLINE with a word no spot has: 'No spot matches.' where the rows were", r.shot("find-nothing"))
    r.g.run('set %s ""' % p.files(r).practice(r, "_filter"), "tab close", "wait 0.3")


LEFT = {"T-1101": "the refusal's font on the HUD profile page (round 47), a long split name on TIMES at 1024x768, Compare to and WATCH during a run"}

STEPS = [
    ("1", "one spot picked, the next at once", ["T-0878", "T-0826"], at_once, False),
    ("1b", "the page beside its mock, its foot, its empty lines", ["T-0924", "T-0944", "T-0833", "T-0826", "T-0988"], looks, False),
    ("1c", "an online run watched", ["T-0878", "T-1110"], watch, False),
    ("1f", "an online run with a Full load start, Views off", ["T-1284", "T-1251"], far_start, False),
    ("2", "DOWNLOAD, a change on the website, DUPLICATE", ["T-0833", "T-0983"], download, False),
    ("3", "an own spot and a copy taken away", ["T-1101", "T-0728"], taken_away, False),
    ("4", "Online off and on", ["T-0830", "T-1407"], switched_off, False),
    ("5", "a real click and a real ENTER", ["T-1110", "T-0878"], real_enter, True),
    ("6", "a word no spot has in Find; On the site for a spot with no run", ["T-0833", "T-0728"], by_mouse, True),
]
