"""Round 56 of the test plan's scripts: the menu on larger screens, the notices, the hold ring, the held key's colours, the
Practice page's times, the timer's looks, a load with no run open. On a website of the round's own; the config and the
overlay's folder come back whole. Played by scripts/play-round.py."""
import re
import threading

import e2e

NAME = "Other sizes and looks"
FILES = "both"
SITE = {}
LARGE, TALL, FOUR_K = (2560, 1440), (2560, 1664), (3840, 2160)
SPOT, FAR = "e2e-r56-dotless", (640.0, -702.0)
VERSION_LINE = 34     # units: UpdateModule.HeadH, the version's line on Updates
RING = (0.4, 0.45, 0.6, 0.7)
W, ENTER, ESC = "11", "1c", "01"
CLOCK = re.compile(r"\d+:\d\d(\.\d+)?$")
AREA = "a long warning that the game gives for an area whose things a start state can't bring back, " * 4


def pages(r):
    return r.shared("pages")


def edit(r):
    return r.shared("edit_hud")


def path(r, module, field):
    return "%s %s.%s" % (e2e.PLUGIN, r.g.mod(module), field)


def get(r, module, field):
    return r.g.get(e2e.PLUGIN, r.g.mod(module) + "." + field).strip('"')


def in_save(r):
    if not e2e.in_game(r.g):
        e2e.load_slot(r.context(), e2e.SLOT)


# --- 1 larger screens ----------------------------------------------------------------------------------------


def larger(r, *sizes):
    in_save(r)
    m = pages(r)
    m.beside(r, "practice-empty", ["LOCAL"], sizes, module="practice", scroll=None)
    m.beside(r, "settings-general", ["RUNNER"], sizes)
    m.beside(r, "settings-deaths", ["ON DEATH"], sizes)
    m.beside(r, "updates-ok", ["Tool"], sizes, module="update", scroll=None)
    for w, h in sizes:
        r.look("the arrows of the lists, the ticks and the x marks at %dx%d, enlarged: crisp, no seam, no blur" % (w, h), "settings-general-%d" % w, "settings-deaths-%d" % w)


def sizes(r):
    larger(r, LARGE, TALL)


def four_k(r):
    larger(r, FOUR_K)


def lines(r):
    """The menu's fixed words at 2560x1664 against 1080p, which round 49 holds against the mocks: the same places, larger."""
    in_save(r)
    m, s, got = pages(r), r.shared("49_screen_sizes"), {}
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5")
    for size in (m.BIG, TALL):
        r.window(*size)
        for page in s.PAGES:
            m.opened(r, page)
            frame = m.take(r, "lines-%s-%d" % (page, size[0]))
            s.in_state(r, m, page, frame)
            if page == "updates-err":
                got[size, "update"] = update_lines(m, frame)
            got[size, page] = {m.M.words(t[0].text): t[0].ink for t in reversed(list(frame.texts())) if m.M.words(t[0].text) in s.fixed(page)}, first_line(m, frame)
            got[size, "k"] = scale(r, size[1])
    k = got[TALL, "k"] / got[m.BIG, "k"] if got[m.BIG, "k"] else 0
    r.read("the menu's scale at 2560x1664 against 1080p", "above 1", round(k, 3) or None, lambda v: v > 1)
    if not k:
        return None
    for page in s.PAGES:
        (one, line1), (two, line2) = got[m.BIG, page], got[TALL, page]
        words, under = s.fixed(page), 0
        if page == "updates-err":
            under = check_line(r, got[m.BIG, "update"], got[TALL, "update"], k, got[TALL, "k"])
            if under is None:
                continue
        off = ["%s is missing" % w for w in words if w not in one or w not in two]
        for w in words:
            if w in one and w in two:
                a, b, foot = one[w], two[w], w in ("ESC", "BACK")
                if w in s.HEIGHT.get(page, ()):     # drawn smaller on a narrow screen: its middle counts
                    a, b = middle(a), middle(b)
                want = (a[1] - 1080) * k + 1664 if foot else a[1] * k
                if w == "TOOL":
                    want += under
                if abs(b[1] - want) > 3 or w != "EDIT HUD" and abs(b[0] - a[0] * k) > 6 and w not in s.SUBS.get(page, ())[1:] + s.HEIGHT.get(page, ()):
                    off.append("%s at %.0f, %.0f and not %.0f, %.0f" % (w, b[0], b[1], a[0] * k, want))
        r.read("%s at 2560x1664: its fixed words that don't stand where 1080p has them, %.2f times as large" % (page, k), "none", off if one and two else None, lambda v: v == [])
        r.read("%s at 2560x1664: lines over the first row, at 1080p and here" % page, "as many", [line1, line2] if one and two else None, lambda v: v[0] == v[1])


def middle(ink):
    return ink[0], ink[1] + ink[3] / 2.0


def update_lines(m, frame):
    """The middles of UPDATES' version line and of CHECK FOR UPDATES, in px from the top."""
    under = [(t[0].text, middle(t[0].ink)[1]) for t in frame.texts() if t[0].ink[1] > 160 * frame.h / 1080.0]
    version = [y for text, y in under if re.match(r"V\d+\.\d", text, re.I)]
    check = [y for text, y in under if m.M.words(text) == "CHECK FOR UPDATES"]
    return version[0] if version else None, check[0] if check else None


def check_line(r, one, two, k, units):
    """How much lower the Tool row stands at 2560x1664: a line, when the narrower column puts CHECK FOR UPDATES under the version (UpdateModule.DrawLeft)."""
    if None in one + two:
        r.read("updates-err: the version's line and CHECK FOR UPDATES", "both found at both sizes", None)
        return None
    line = VERSION_LINE * units
    low = [one[1] - one[0], two[1] - two[0]]
    r.read("updates-err: px from the middle of the version's line down to CHECK FOR UPDATES, at 1080p and at 2560x1664", "0 (the same line), then 0 or %.0f (the line under it), 6 more or less" % line,
           [round(v) for v in low], lambda v: abs(v[0]) <= 6 and min(abs(v[1]), abs(v[1] - line)) <= 6)
    return line if low[1] > line / 2 else 0


def scale(r, height):
    said = r.g.run("call static:ForestOverlay.Data.MenuFrame Scale %d" % height)[0]
    found = re.search(r"returned ([\d.]+)", "\n".join(said.lines))
    return 0 if said.error or not found else float(found.group(1))


def first_line(m, frame):
    """How many level hairlines stand between the page row and the first row's text."""
    top = 205 * frame.h / 1080.0
    first = min([t[0].ink[1] for t in frame.texts() if t[0].ink[1] > top] or [0])
    return len([f for f in frame.rows if f.kind == "fill" and f.alpha > m.M.SEEN and f.ink[3] <= 4 and f.ink[2] > 200 and top < f.ink[1] < first])


# --- 2 notices -----------------------------------------------------------------------------------------------


def say(r, how, *args):
    r.g.run("call %s %s" % (path(r, "practice", "Ctx.Notice." + how), " ".join(a if re.match(r"^[A-Za-z]+$", a) and a in ("Happened", "NotDone", "Waits") else '"%s"' % a for a in args)))


def free(frame, strip):
    """Px between a strip's last letter or cap and its right end."""
    x, y, w, h = strip
    ends = [f.ink[0] + f.ink[2] for f in [t[0] for t in frame.texts()] + [f for f in frame.rows if f.kind == "fill" and f.ink[3] < h - 6] if y <= f.ink[1] + f.ink[3] / 2 <= y + h and x <= f.ink[0] and f.ink[0] + f.ink[2] <= x + w]
    return round(x + w - max(ends)) if ends else None


def strips(frame):
    """The dark strips of the notices, top first: (x, y, w, h)."""
    k = frame.h / 1080.0
    return sorted({tuple(round(v) for v in f.ink) for f in frame.rows if f.kind == "fill" and f.ink[3] >= 40 * k and 100 * k < f.ink[2] <= 1200 * k and f.ink[1] < frame.h * 0.5}, key=lambda s: s[1])


def notices(r):
    in_save(r)
    m, x = pages(r), r.shared("files")
    r.window(*m.BIG)

    def quiet():     # a long text stands up to 29 s
        r.g.run("tab close")
        r.until("a screen without notices", lambda: not x.notices(r), 45)
    quiet()
    for tag, sent, what in (
            ("happened", [("Show", "Happened", "RUN ABORTED", "back at the title screen, kept as unfinished")], "white capitals, then grey, no edge"),
            ("not", [("Show", "NotDone", "RUN NOT STARTED", "pick a difficulty first")], "a red edge, white capitals, then grey"),
            ("waits", [("ShowKey", "Waits", "V0.24.470 AVAILABLE", "", "F2", "UPDATES")], "a yellow edge, a key's cap and its word"),
            ("pinned", [("Pin", "Waiting for the first move")], "a yellow edge, WAITING FOR THE FIRST MOVE in white capitals, no grey part"),
            ("long", [("Show", "Happened", "CAPTURED", AREA)], "CAPTURED over a long warning: the grey part in several lines, whole"),
            ("failed", [("Show", "NotDone", "START STATE NOT RESTORED", "teleported only, " + AREA)], "START STATE NOT RESTORED with a long reason, whole"),
            ("three", [("Show", "Happened", "COMPARE TO", "personal best"), ("Show", "Happened", "CATEGORIES UPDATED", "from the next attempt"),
                       ("ShowKey", "Waits", "2 PROBLEM REPORTS WAITING", "", "F2", "SETTINGS")], "three at once, the newest lowest, each centred")):
        if tag == "pinned":
            r.undo('call %s "Waiting for the first move"' % path(r, "practice", "Ctx.Notice.Clear"))
        for one in sent:
            say(r, *one)
        r.g.run("wait 0.6")
        frame = m.take(r, "notice-" + tag, 1)
        words = [m.M.words(t[0].text) for t in frame.texts()]
        r.read("notice %s: which of its first words are missing" % tag, "none", [w for w in (s[1] if s[0] == "Pin" else s[2] for s in sent) if m.M.words(w) not in words] if words else None, lambda v: v == [])
        m.judge(r, "notice-" + tag, frame, "notice " + tag)
        got = strips(frame)
        r.read("notice %s: how high its strips are, px" % tag, "44 each, as the mock" if tag not in ("long", "failed") else "over 44, no wider than 1200", [(s[2], s[3]) for s in got] or None,
               lambda v, n=len(sent), tall=tag in ("long", "failed"): len(v) == n and all((h > 44 and w <= 1200) if tall else h == 44 for w, h in v))
        r.read("notice %s: px its middle is off the screen's" % tag, "1 at most", [abs(s[0] + s[2] / 2.0 - 960) for s in got] or None, lambda v: max(v) <= 1)
        if tag not in ("long", "failed"):
            r.read("notice %s: px left free behind the last letter of each" % tag, "20 each, 5 more or less", [free(frame, s) for s in got] or None, lambda v: None not in v and all(15 <= x <= 25 for x in v))
        if tag == "pinned":
            say(r, "Clear", "Waiting for the first move")
        if tag == "three":
            r.read("three notices: px between them", "6 each", [b[1] - a[1] - a[3] for a, b in zip(got, got[1:])] or None, lambda v: v == [6, 6])
            say(r, "Show", "Happened", "COMPARE TO", "the record")
            r.g.run("wait 0.3")
            r.read("the first one sent again with another text: the notices", "three, COMPARE TO once", x.notices(r), lambda v: len(v) == 3 and v.count("COMPARE TO") == 1)
            say(r, "Show", "NotDone", "RUN NOT STARTED", "restart the game")
            r.g.run("wait 0.3")
            r.read("a fourth one: the notices", "three, the yellow one still there, a plain one gone", x.notices(r), lambda v: len(v) == 3 and "2 PROBLEM REPORTS WAITING" in v and "RUN NOT STARTED" in v)
            r.shot("notice-fourth")
        r.look("notice %s: %s" % (tag, what), "notice-" + tag)
        if tag != "three":
            quiet()
    quiet()


def title_line(r):
    """T-1053: the window's key made of two, long names."""
    in_save(r)
    m = pages(r)
    r.window(*m.BIG)
    six = r.shared("06_timer")
    r.set("mainwindow", six.binding(r, "panel.main") + ".Entry.Value", "RightControl + ScrollLock")
    e2e.to_title(r.context())
    r.g.run("wait 1", "notice 5 round 56 measures", "wait 0.3")
    frame = m.take(r, "title-keys", 1)
    shown = [t[0].text for t in frame.texts() if "SCROLL" in t[0].text.upper()]
    r.read("the title, the window on a pair of keys: the text that names them", "one, both keys whole", shown, lambda v: len(v) == 1 and re.search(r"(CTRL|CONTROL) ?\+ ?SCROLL ?(LOCK|LK)", v[0].upper()))
    m.judge(r, "title-keys", frame, "the title with a pair of keys")
    r.look("the title: the line with the two keys on one line, as large as the rest", "title-keys")


# --- 3 colours -----------------------------------------------------------------------------------------------


def dotless(r):
    """T-1052: PAINT with a spot that has no dots."""
    in_save(r)
    m, p = pages(r), r.shared("practice_page")
    f, y = r.load("08_first_move"), r.shared("replays").calm(r)
    r.window(*m.BIG)
    e2e.segments(r.context(), f.spot(SPOT, f.X, y + 0.1, f.Z))
    m.typed(r, "open practice local")
    p.turn(r, SPOT)
    m.typed(r, "open settings paint")
    r.g.run("wait 0.5")
    frame = m.take(r, "paint-dotless")
    said = [t[0].text for t in frame.texts() if "dots" in t[0].text.lower()]
    r.read("PAINT with a spot picked that has no paint: the line on its dots", "one that says no dots and names the spot", said, lambda v: len(v) == 1 and v[0].lower().startswith("no dots") and "r56" in v[0].lower())
    r.look("PAINT: MARKS says which spot has no dots, no CLEAR beside it", "paint-dotless")


def held_colours(r):
    """T-0993, T-1052: the held key in each colour at 1440p, by a real W."""
    in_save(r)
    m, h = pages(r), edit(r)
    r.shared("replays").calm(r)
    r.window(*LARGE)
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5")
    r.set("inputs", "_colourCfg.Value", 0)
    r.set("inputs", "_namesCfg.Value", "false")
    if get(r, "inputs", "ElementOn") != "True":
        r.undo("call %s false" % path(r, "inputs", "SetElementOn"))
        r.g.run("call %s true" % path(r, "inputs", "SetElementOn"))
    r.g.run("tab close", "wait 1")
    for n, (colour, dark) in enumerate((("White", True), ("Yellow", True), ("Green", True), ("Red", True), ("Blue", True))):
        r.g.run("set %s %d" % (path(r, "inputs", "_colourCfg.Value"), n), "wait 0.3")
        r.shared("replays").calm(r)     # back where he stood: W walks him
        hold = threading.Thread(target=lambda: r.real("key", 0, W, 8))
        hold.start()
        r.g.run("wait 1")
        tag = "held-" + colour.lower()
        frame = m.take(r, tag, 1)
        still = hold.is_alive()
        hold.join()
        if not still:
            r.stop("W was up before the picture was taken")
        ink = [tuple(int(c) for c in t[0].color) for t in frame.texts() if t[0].text.strip().upper() == "W"]
        r.read("W held, the colour %s: its letter (red, green, blue)" % colour, "one, dark", ink, lambda v: len(v) == 1 and max(v[0]) < 80)
    r.look("the keys at 1440p with W held, white, yellow, green, red, blue: the letter readable on each, every other key's edge as thick as the next one's", *["held-" + c for c in ("white", "yellow", "green", "red", "blue")])


def ring(r):
    """T-0905: the hold ring's colours by the pixel, each key held for real and let go before it fires."""
    in_save(r)
    six, t, five = r.shared("06_timer"), r.shared("20_typed_line"), r.shared("46_switched_off")
    r.window(*pages(r).BIG)
    six.make(r)
    r.set("mainwindow", "Host.Hotkeys.HoldSeconds.Value", 5)     # the longest it takes
    r.set("mainwindow", "Host.Hotkeys.HoldAfterSeconds.Value", 0)
    key = t.free_key(r, pressed=True)
    for name, colour, where in (("practice.goToSpot", (227, 195, 0), "yellow"), ("run.abort", (230, 64, 64), "red")):
        at = six.binding(r, name) + ".Entry.Value"
        r.set("mainwindow", at, key)
        six.place(r, six.FIVE)
        r.g.run("axis Vertical 1 0.8", "wait 1", "release all")
        r.shot("ring-none-" + where)
        hold = threading.Thread(target=lambda: r.real("key", 0, t.SCAN[key], 4.2))
        hold.start()
        r.g.run("wait 1.4")
        tag = "ring-" + where
        r.shot(tag)
        still = hold.is_alive()
        hold.join()
        if not still:
            r.stop("the key was up before the picture was taken")
        r.read("%s held: pixels of exactly %s without the ring, with it" % (name, colour), "over 100 more", [five.exactly(r, "ring-none-" + where, colour), five.exactly(r, tag, colour)],
               lambda v: "" not in v and v[1] - v[0] > 100)
        r.look("the ring round the key's name under the middle of the screen, %s, part of it filled" % where, tag, crop=RING)
        r.g.run("set %s None" % path(r, "mainwindow", at), "wait 0.5")
        six.abort(r)


# --- 4 the timer ---------------------------------------------------------------------------------------------


def page_times(r):
    """T-0922: the Practice page's times follow the timer's Decimals."""
    in_save(r)
    six, p, m = r.shared("06_timer"), r.shared("practice_page"), pages(r)
    r.window(*m.BIG)
    six.make(r)
    for stall in (1.0, 0, 0):
        six.ride(r, six.FIVE, stall)
    r.g.run("call " + path(r, "runresults", "CloseResults"), "tab close")
    p.show(r, six.FIVE)
    for n in (0, 1, 2, 3):
        r.option("edit.timer.decimals", n)
        r.g.run("wait 0.6")
        frame = m.take(r, "times-%d" % n)
        clocks = [t for t in (x.strip() for x in p.texts(frame)) if CLOCK.match(t)]
        r.read("the TIMES page with %d decimals: which of its %d times have another number" % (n, len(clocks)), "none of 8 or more", [t for t in clocks if len(t.partition(".")[2]) != n] if len(clocks) >= 8 else None, lambda v: v == [])
        zero = [t for t in p.texts(frame) if re.match(r"^[-+\u2212\u00b1]0+(\.0+)?$", t.strip())]
        r.read("the same: differences of zero with a sign", "none", zero if clocks else None, lambda v: v == [])
    r.look("the TIMES page with 0, 1, 2 and 3 decimals: straight columns, a zero difference grey", "times-0", "times-1", "times-2", "times-3")


def looks(r):
    """T-1073: COMPACT's own backdrop beside PANEL's over a profile switch and a restart; a profile that still says Transparent."""
    in_save(r)
    x, h = r.shared("13_settings_files"), edit(r)
    r.window(*pages(r).BIG)
    drops = lambda: [round(float(get(r, "runtimer", f + ".Value") or -1), 2) for f in ("_panelOpacity", "_compactOpacity")]
    look = lambda: get(r, "runtimer", "_lookCfg.Value")
    r.g.run("setting edit.timer.look Panel", "setting edit.timer.backdrop 70", "wait 0.3", "setting edit.timer.look Compact", "setting edit.timer.backdrop 40", "wait 2.5")
    r.read("PANEL at 70 %, COMPACT at 40 %: each one's own", "0.7, 0.4", drops(), lambda v: v == [0.7, 0.4])
    first = get(r, "mainwindow", h.HUD + "._activeCfg.Value")
    r.undo("call " + h.path(r, h.HUD + ".StopEditing"))
    r.g.run("call " + h.path(r, "BeginHudEdit"), "wait 0.8", "call " + h.path(r, h.HUD + ".NewProfile"), "call " + h.path(r, h.HUD + ".LeaveLevel"), "wait 1")
    other, there = get(r, "mainwindow", h.HUD + "._activeCfg.Value"), drops()
    r.g.run('call %s "%s"' % (h.path(r, h.HUD + ".SwitchTo"), first), "wait 1")
    h.close(r)
    r.read("a new profile, then the first one again: another name; the two backdrops there and back here", "another, others, 0.7 and 0.4", [other != first, there, drops()] if other else None, lambda v: v[0] and v[1] != v[2] and v[2] == [0.7, 0.4])
    r.g.run("wait 2")
    r.restart_game()
    r.read("the game started again: the look, the two backdrops", "Compact, 0.7, 0.4", [look()] + drops(), lambda v: v == ["Compact", 0.7, 0.4])
    file = x.profile(r)

    def older():
        text = file.read_text(encoding="utf-8-sig")
        file.write_text(re.sub(r"(?m)^@Splits\.Look = .*$", "@Splits.Look = Transparent", text), encoding="utf-8")
        if "@Splits.Look = Transparent" not in file.read_text(encoding="utf-8"):
            r.stop("the profile has no line for the timer's look")
    r.restart_game(older)
    r.read("a profile saved with the look Transparent, the game started: the look, PANEL's backdrop", "Panel, 0", [look()] + drops()[:1], lambda v: v == ["Panel", 0.0])
    r.flush()
    said = re.findall(r"HUD profile: .* - the Transparent timer is now the panel with its backdrop at 0%", e2e.LOG.read_text(encoding="utf-8", errors="replace"))
    r.read("what the log says of it", "once", len(said), lambda v: v == 1)
    six = r.shared("06_timer")
    in_save(r)
    six.make(r)
    six.ride(r, six.FIVE)
    six.ride(r, six.FIVE, 0.6, to_end=False)
    r.look("the timer of that profile in a run: the panel's rows, no box behind them", r.shot("transparent"), crop=six.TIMER)
    six.abort(r)


def free_and_spot(r):
    """T-0749: the timer's show / hide key steps the free timer; a timed spot hides it and has the key back."""
    in_save(r)
    six, t = r.shared("06_timer"), r.shared("20_typed_line")
    six.make(r)
    six.untimed(r)
    key = t.free_key(r, pressed=True)
    r.set("mainwindow", six.binding(r, "run.showTimer") + ".Entry.Value", key)
    r.undo("call " + path(r, "runtimer", "Free.Reset"))
    r.g.run("call " + path(r, "runtimer", "Free.Reset"), "tab close", "wait 0.3")
    now = lambda: get(r, "runtimer", "Free.Now")

    def press():
        t.key(r, t.SCAN[key], wait=0.6)
        return now()
    r.read("no spot timed, the show / hide key four times: the free timer", "Running, Stopped, Hidden, Running", [press() for _ in range(4)], lambda v: v == ["Running", "Stopped", "Hidden", "Running"])
    mark = r.mark()
    r.g.run("select " + six.FIVE, "restart " + six.FIVE, "wait 1", timeout=200)
    r.read("a timed spot restarted while it ran: the free timer; the log", "Hidden, says so", [now(), "Free timer: hidden, a run or spot is timed now." in r.said(mark)], lambda v: v == ["Hidden", True])
    shown = lambda: get(r, "runtimer", "ElementOn")
    before = shown()
    r.undo("call %s %s" % (path(r, "runtimer", "SetElementOn"), before.lower() or "true"))
    after = [press(), shown()]
    r.read("the key with the spot timed: the free timer; the splits before, after", "Hidden; the other way round", [after[0], before, after[1]], lambda v: v[0] == "Hidden" and v[1] != v[2] and "" not in v)
    if shown() != before:
        press()
    six.abort(r)


# --- 5 loads -------------------------------------------------------------------------------------------------


def loads(r):
    """T-0779: a load with no run open shows nothing of the HUD; T-0839: the modules' ticks in three loads."""
    in_save(r)
    two = r.shared("02_clean_run")
    r.window(*pages(r).BIG)
    r.set("mainwindow", "Host.MeasureModules", "true")
    r.g.run("tab close", "wait 0.5")
    if two.is_open(r):
        return r.stop("a run is open")
    mark = r.mark()
    again = "call " + path(r, "mainwindow", "Host._nextSlowReport.Clear")     # the log names a module's slow tick once in 10 s: a small one would hide a long one
    r.g.run(again)

    def loaded():
        r.g.run(again)
        return not two.loading(r) and e2e.in_game(r.g)
    for i in range(3):
        r.g.run("set static:TheForest.Utils.GameSetup Slot %d" % e2e.SLOT)
        said = "\n".join(r.g.run("call %s" % path(r, "deaths", "_loader.LoadSlotWithoutMenu"))[0].lines)
        if "returned" in said and "null" not in said:
            return r.stop("the save did not load: " + said[-160:])
        r.until("the loading screen", lambda: two.loading(r), 15)
        if i == 0:
            r.g.run("wait 1")
            r.shot("load-alone")
            if not two.loading(r):
                return r.stop("the picture is not of a load")
            r.look("a save loading with no run open: the game's loading screen and nothing of the overlay but its version", "load-alone")
        r.until("the end of the load", loaded, 120)
        r.g.run(*["wait 0.5", again] * 10)
    said = r.said(mark)
    slow = re.findall(r"Slow tick: '(\w+)' took ([\d.]+) ms( - a garbage collection)?", said)
    print("slow ticks:", slow)
    r.read("three loads: ticks of the 100% list of 10 ms and more, without a collection in them", "none (the log names each over 5)", [s[1] for s in slow if s[0] == "collectibles" and float(s[1]) >= 10 and not s[2]] if said else None, lambda v: v == [])


# --- 6 keys in the menu --------------------------------------------------------------------------------------


def menu_keys(r):
    """T-1050: ENTER takes the marked row of a scrolled list; T-1386: ESC while a name is typed puts the old one back."""
    in_save(r)
    five, t, m = r.shared("45_settings"), r.shared("20_typed_line"), pages(r)
    C = five.CONTROLS
    r.window(*m.BIG)
    five.opened(r, "open settings key remaps")
    r.undo("call " + path(r, C, "CancelAdd"))
    five.clicked(r, "remaps-plus", "+", lambda: get(r, C, "_picking"))     # a click, as a runner does: set open over the bridge the list gets no key (I-1281, I-1699)
    r.g.run("set %s 4" % path(r, C, "_pickFirst"), "wait 0.3")
    at = get(r, C, "_pickFirst")
    want = get(r, C, "_picks[%s].Upper.text" % get(r, C, "_shown[4]"))
    r.look("KEY REMAPS, the list of actions scrolled by four: the first row on the screen is the marked one, %s" % want, r.shot("remaps-scrolled"))
    t.key(r, ENTER, wait=0.4)
    got = r.g.run("get " + path(r, C, "_armed.Upper.text"), errors_ok=True)[0]
    r.g.run("call " + path(r, C, "CancelAdd"), "wait 0.3")
    r.read("ENTER on that list: the action it waits for a key for", "%s, the list still at row 4" % want, [e2e.parse_value(got.lines[0]).strip('"') if got.lines and not got.error else "none", at] if want else None, lambda v: v == [want, "4"])

    five.opened(r, "open settings general")
    name = lambda: get(r, "runtimer", "RunnerNameShown")
    old = name()
    r.g.run('call %s 1 "%s"' % (path(r, "settings", "BeginEdit"), old), "wait 0.4")
    if get(r, "settings", "_edit") != "1":
        return r.stop("the runner's name could not be typed: is it an account's?")
    for code in (t.LETTERS["a"], t.LETTERS["b"]):
        t.key(r, code)
    typed = get(r, "settings", "_caret.Text")
    t.key(r, ESC, wait=0.6)
    r.read("two letters typed into the runner's name, then a real ESC: what stood there, the name, typing on, the menu", "two letters more; the old name; ended; open",
           [len(typed) - len(old), name() == old, get(r, "settings", "_edit") != "1", get(r, "mainwindow", "PanelOpen")] if typed else None, lambda v: v == [2, True, True, "True"])
    return None


LEFT = {"T-0922": "the times of Practice > ONLINE and TOP TIMES: by hand", "T-1053": "NEW LOOK beside a second notice: by hand", "T-0593": "4K only where the PC can show a window that large"}

STEPS = [
    ("1", "pages at 1440p and 2560x1664", ["T-0593"], sizes, False),
    ("1f", "the menu's fixed words at 2560x1664", ["T-0880", "T-0881", "T-0900", "T-2207"], lines, False),
    ("2", "the notices", ["T-0761", "T-0815"], notices, False),
    ("3", "PAINT with a spot that has no dots", ["T-1052"], dotless, False),
    ("4", "the Practice page's times", ["T-0922"], page_times, False),
    ("5", "loads with no run open", ["T-0779", "T-0839"], loads, False),
    ("4l", "the timer's looks, profiles, an old profile", ["T-1073"], looks, False),
    ("2t", "the title line with a pair of keys", ["T-1053"], title_line, False),
    ("3k", "the held key's colours at 1440p", ["T-0993", "T-1052"], held_colours, True),
    ("3r", "the hold ring's colours", ["T-0905"], ring, True),
    ("4k", "the free timer on the show / hide key", ["T-0749"], free_and_spot, True),
    ("6k", "ENTER in KEY REMAPS, ESC while typing", ["T-1050", "T-1386"], menu_keys, True),
    ("1k", "pages at 4K", ["T-0593"], four_k, True),
]
