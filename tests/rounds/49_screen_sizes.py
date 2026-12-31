"""Round 49 of the test plan (final-test-plan.md): the overlay on screens of other sizes and shapes, a new install's HUD,
the menu's fixed lines against the mocks. Played by scripts/play-round.py."""
import re
import threading

import e2e

NAME = "Screen sizes"
FILES = "both"
START = "title"
SITE = {}
SPOT = "e2e-r6-five"
LARGE = (2560, 1440)
SHAPES = ((1920, 1080), (1440, 1080), (1024, 768))
PIECES = ("runtimer", "runresults", "inputs")
# page: its module and what the frame of every page has at the mock's place
PAGES = {"practice-times": "practice", "settings-keys": "settings", "settings-deaths": "settings", "views-world": "debugview", "views-lines": "debugview", "lists-all": "collectibles", "updates-err": "update"}
FIXED = ("FOREST OVERLAY", "EDIT HUD", "ESC", "BACK")
SUBS = {"settings-keys": ("KEYS", "KEY REMAPS", "DEATHS", "GAME", "PAINT", "GENERAL"), "settings-deaths": ("KEYS", "KEY REMAPS", "DEATHS", "GAME", "PAINT", "GENERAL"),
        "views-world": ("WORLD", "RUN LINES", "REPLAY"), "views-lines": ("WORLD", "RUN LINES", "REPLAY"), "lists-all": ("ALL", "MISSING")}
# words held to the mock's height alone: the tabs left of UPDATES are others with the practice file (T-0881)
HEIGHT = {"updates-err": ("UPDATES", "TOOL")}
# what a page must say to be in its mock's state: a test copy never checks for updates, so its grey line is there (T-2207)
SAYS = {"updates-err": ("NOT CHECKED",)}
NO_LINE = ("settings-deaths", "views-world")


def lib(r):
    return r.shared("edit_hud")


def pages(r):
    return r.shared("pages")


def fixed(name):
    return FIXED + SUBS.get(name, ()) + HEIGHT.get(name, ())


def in_state(r, m, name, frame):
    """Stops when the page is not in the state its mock draws."""
    missing = m.says(frame, *SAYS.get(name, ()))
    if missing:
        r.stop("%s does not say %s: another state than its mock's, nothing to compare" % (name, ", ".join(missing)))


def ready(r):
    if not e2e.in_game(r.g):
        e2e.load_slot(r.context(), e2e.SLOT)


def share(r, module):
    """A piece's place as drawn in Edit HUD, in thousandths of the screen: left, top, width, height."""
    h = lib(r)
    r.g.run("wait 0.3")
    v = [h.get(r, "ElementRect." + f, module) for f in ("x", "y", "width", "height")]
    w, t = h.get(r, "HudUi.VW", "runresults"), h.get(r, "HudUi.VH", "runresults")
    if "" in v or not w or not t or not float(v[2]):
        return []
    return [round(1000 * float(a) / float(b)) for a, b in zip(v, (w, t, w, t))]


def pieces(r):
    """{piece: its place}, each one's page open so that it draws."""
    h, out = lib(r), {}
    for page, module in h.PIECES.items():
        h.to(r, page)
        out[page] = share(r, module)
    return out


def near(a, b, most):
    return len(a) == len(b) == 4 and all(abs(x - y) <= most for x, y in zip(a, b))


def on(r):
    h = lib(r)
    for module in PIECES:
        if h.get(r, "ElementOn", module) != "True":
            r.undo("call %s false" % h.path(r, "SetElementOn", module))
            r.g.run("call %s true" % h.path(r, "SetElementOn", module), "wait 0.2")


# --- 3 the menu's fixed lines ------------------------------------------------------------------------------


def gaps(r):
    m = pages(r)
    ready(r)
    r.window(*m.BIG)
    r.undo("tab close")
    for name in PAGES:
        m.opened(r, name)
        frame = m.take(r, "gaps-" + name)
        in_state(r, m, name, frame)
        mock = m.M.read(m.MOCKS / (name + ".tsv"))
        same, _, _ = m.M.against(frame, mock)
        words = fixed(name)
        # The game's font draws a word 2 to 7 px narrower than the browser draws the mock's, which adds up along the page row: its
        # later words are held to the mock's height alone, their places by the gaps below.
        later = SUBS.get(name, ())[1:] + HEIGHT.get(name, ())
        off = ["%s %+.0f across %+.0f down" % (s[0], s[1], s[2]) for s in same
               if m.M.words(s[0]) in words and (abs(s[2]) > 2 or abs(s[1]) > 2 and m.M.words(s[0]) not in later)]
        found = {m.M.words(s[0]) for s in same} & set(words)
        r.read("%s: which of its fixed words stand over 2 px off the mock, the page row's later ones by height alone (%d of %d found)" % (name, len(found), len(set(words))), "none",
               off + ["%s not found" % w for w in words if w not in found], lambda v: v == [])
        top = [t[0].ink for t in frame.texts() if m.M.words(t[0].text) in SUBS.get(name, ()) and 165 < t[0].ink[1] < 200]
        row = sorted(top)
        steps = [round(b[0] - a[0] - a[2]) for a, b in zip(row, row[1:])]
        if name in SUBS:
            r.read("%s: px between the words of its page row" % name, "28 each, 2 more or less: 26 between the words' boxes, each 2 wider than its letters", steps, lambda v, n=len(SUBS[name]): len(v) == n - 1 and all(26 <= x <= 30 for x in v))
        if name in NO_LINE:
            first = min([t[0].ink[1] for t in frame.texts() if t[0].ink[1] > 205] or [0])
            lines = [round(f.ink[1]) for f in frame.rows if f.kind == "fill" and f.alpha > m.M.SEEN and f.ink[3] <= 3 and f.ink[2] > 200 and 205 < f.ink[1] < first]
            r.read("%s: a line over the first row, whose text starts at %d" % (name, first), "none", lines if first else "", lambda v: v == [])
    r.look("ESC BACK at the foot, enlarged: the cap's edge is one even line, no brighter corner", "gaps-settings-keys", crop=(0.045, 0.93, 0.13, 0.965))


# --- 4 labels in the world ---------------------------------------------------------------------------------


def labels(r):
    m, six, x, s = pages(r), r.shared("06_timer"), r.shared("replays"), r.shared("side_by_side")
    ready(r)
    r.window(*m.BIG)
    six.make(r)
    six.ride(r, SPOT)
    r.g.run("call " + lib(r).path(r, "CloseResults", "runresults"), "tab close")
    r.set("practicerun", "_showLines", "true")
    mark = r.mark()
    x.ends_with_step(r)
    # the replay key plays the compared run, whose checkpoints are marked; a WATCH plays a file, which has no marks
    r.g.run("call " + lib(r).path(r, "ToggleReplayCamera", "practicerun"))
    r.until("the replay of the compared run", lambda: x.on(r), 60)
    r.g.run("wait 0.5")
    s.hold(r)
    r.undo("set static:UnityEngine.Time timeScale 1")
    r.g.run(*s.stand(r, 0.2))   # paused at the start: the checkpoints lie before him
    sizes = {}
    # a label holds the split's time and what else is chosen, not the checkpoint's name
    many = int(x.get(r, "_markCount") or 0)
    texts = [t for t in (x.get(r, "_markText[%d].text" % i) for i in range(min(many, 5))) if t]
    names, shorts = [m.M.words(t) for t in texts], [m.M.words(m.M.short(t)) for t in texts]
    print("the tool's own words:", [l[-300:] for l in r.said(mark).splitlines() if "Replay labels: checkpoint" in l][-2:])
    if not names:
        return r.stop("the line has no checkpoint labels to look for (%d marks)" % many)
    for size in (m.BIG, LARGE):
        r.window(*size)
        r.g.run("wait 1")
        frame = m.take(r, "labels-%d" % size[0], 1)
        half = size[0] * 0.7   # the timer at the right has the same names
        sizes[size] = [t[0].size for t in frame.texts() if m.M.words(t[0].text) in names and t[0].ink[0] < half]
        r.read("labels at %dx%d: over each other" % size, "none", [o for o in m.M.overlaps(frame) if any(n in m.M.words(o) for n in shorts)] if sizes[size] else "", lambda v: v == [])
    a, b = sizes[m.BIG], sizes[LARGE]
    r.read("checkpoint labels in the world: letters at 1080p, at 1440p", "13 px, 17 px", [round(max(a)), round(max(b))] if a and b else "", lambda v: v == [13, 17])
    r.look("the same place at 1080p and 1440p: labels as large against their dots, just above them", "labels-1920", "labels-2560")
    x.leave(r)


# --- 2 other shapes ----------------------------------------------------------------------------------------


def shapes(r):
    """The pieces keep their side or middle."""
    m = pages(r)
    r.undo("call " + lib(r).path(r, lib(r).HUD + ".StopEditing"), "tab close")
    on(r)
    got = {}
    for size in SHAPES:
        r.window(*size)
        got[size] = pieces(r)
        lib(r).to(r, "timer")
        r.shot("shape-%d" % size[0])
    side = lambda v: "" if not v else "left" if v[0] + v[2] / 2 < 400 else "right" if v[0] + v[2] / 2 > 600 else "middle"
    for page in lib(r).PIECES:
        r.read("%s: its side at %s" % (page, ", ".join("%dx%d" % s for s in SHAPES)), "the same", [side(got[s][page]) for s in SHAPES], lambda v: "" not in v and len(set(v)) == 1)
        r.read("%s: thousandths of the screen over its edge" % page, "none", [s for s in SHAPES for v in [got[s][page]] if v[0] < 0 or v[1] < 0 or v[0] + v[2] > 1001 or v[1] + v[3] > 1001] if all(got[s][page] for s in SHAPES) else "", lambda v: v == [])
    r.look("the HUD at three shapes: each piece at its side", "shape-1920", "shape-1440", "shape-1024")
    r.window(*m.BIG)
    r.read("back at 1920x1080: every piece where it was", "the same", [p for p, v in pieces(r).items() if not near(v, got[m.BIG][p], 2)], lambda v: v == [])


def drag(r):
    """The timer dragged and sized by the mouse at 1440x1080, the game started again, then 1920x1080."""
    h, m = lib(r), pages(r)
    at = (1440, 1080)
    r.undo("call " + h.path(r, h.HUD + ".StopEditing"), "tab close")
    on(r)
    r.window(*at)
    h.to(r, "timer")
    was = share(r, "runtimer")
    if not was:
        return r.stop("the timer is not drawn in Edit HUD")

    def pull(x, y, dx, dy):
        """The button held at x, y (thousandths of the screen) while the mouse moves dx, dy pixels."""
        hold = threading.Thread(target=lambda: r.real("click", 0, int(x * at[0] / 1000.0), int(y * at[1] / 1000.0), "left", 3))
        hold.start()
        r.g.run("wait 1")
        r.real("move", 0, 10, dx, dy, 0.05)
        up = not hold.is_alive()
        hold.join()
        if up:
            r.stop("the button was up before the mouse had moved")
        r.g.run("wait 0.5")

    pull(was[0] + was[2] / 2.0, was[1] + was[3] / 2.0, -15, 12)
    moved = share(r, "runtimer")
    r.read("the timer dragged: left and top before, now", "left of there and lower", [was[:2], moved[:2]], lambda v: v[1][0] < v[0][0] and v[1][1] > v[0][1])
    pull(moved[0] + 0.7, moved[1] + moved[3] / 2.0, -6, 0)
    wide = share(r, "runtimer")
    r.read("its left edge dragged out: width before, now", "wider", [moved[2], wide[2]], lambda v: v[1] > v[0])
    h.close(r)
    r.shot("drag-before")
    r.restart_game()
    r.window(*at)
    h.to(r, "timer")
    r.read("the game started again: the timer's place", wide, share(r, "runtimer"), lambda v: near(v, wide, 2))
    r.shot("drag-1440")
    r.window(*m.BIG)
    r.g.run("wait 0.5")
    r.look("the timer dragged at 1440x1080, after a restart, then at 1920x1080: at the same side, as far from it", "drag-1440", r.shot("drag-1920"))
    h.close(r)
    return None


# --- 1 a new install ---------------------------------------------------------------------------------------


def others(m, frame):
    """The texts of the frame that are neither the round's notice nor the title line."""
    said = [(t[0].text, m.M.words(t[0].text)) for t in frame.texts()]
    return [t for t, w in said if "ROUND 49 MEASURES" not in w and w not in ("FOREST OVERLAY", "PRACTICE") and not re.match(r"v?\d+\.\d+\.\d+", t.strip(), re.I)]


def new_install(r):
    """The default look with a new install's HUD size, at 1080p and at 1440p. Made in the running game: a start with no
    config would know the live website and bring your runner back, so the round never does that."""
    m, h = pages(r), lib(r)
    ready(r)
    settings, pack = h.HUD + "._settings.", "static:ForestOverlay.Core.PracticePack"
    if "null" not in (h.get(r, "Segment", "runtimer") or "null"):   # its timer would stand in the default look
        return r.stop("a spot is still picked: play this step by itself (--only 1)")
    first, existed = h.hud(r, "_activeCfg.Value"), r.g.get(pack, "InstallExisted")
    ref = [h.get(r, settings + f) for f in ("_refW.Value", "_refH.Value")]
    if not first or existed not in ("True", "False") or not all(v.isdigit() for v in ref):
        return r.stop("the HUD's profile or the screen it was made for could not be read")
    size_at = "call %s %%s %%s" % h.path(r, settings + "Ui.SetReference")
    r.undo('call %s "%s"' % (h.path(r, h.HUD + ".SwitchTo"), first), "wait 0.5")   # the last one done: undone from the end
    r.undo(size_at % tuple(ref), "wait 0.3")
    r.undo("set %s InstallExisted %s" % (pack, existed.lower()))
    r.set("mainwindow", settings + "_refW.Value", ref[0])   # as they are: brought back
    r.set("mainwindow", settings + "_refH.Value", ref[1])
    r.g.run("set %s InstallExisted false" % pack)
    got, scale = {}, {}
    for size in (m.BIG, LARGE):
        r.window(*size)
        r.g.run(size_at % (0, 0), "wait 0.5")   # no screen known: the next picture drawn takes this one
        h.to(r, "list")
        r.g.run("call " + h.path(r, h.HUD + ".NewProfile"), "call " + h.path(r, h.HUD + ".LeaveLevel"), "wait 0.5")
        if h.hud(r, "_activeCfg.Value") == first:
            return r.stop("no profile of the step's own was made")
        h.close(r)
        r.g.run("tab close", "wait 6")   # notices go
        tag = "new-play-%d" % size[0]
        r.g.run("notice 5 round 49 measures")   # a text it can read: with none on screen no frame is written
        frame = m.take(r, "new-measured-%d" % size[0], 1)
        # is a HUD text too many read this way at all? One switched on must be found
        h.shows(r, "ShowSpeed", True)
        r.g.run("notice 5 round 49 measures", "wait 0.4")
        more = others(m, m.take(r, "new-with-one-%d" % size[0], 1))
        h.shows(r, "ShowSpeed", False)
        r.g.run("wait 6")
        r.shot(tag)
        texts = [m.M.words(t[0].text) for t in frame.texts()]
        if not any("ROUND 49 MEASURES" in t for t in texts):
            return r.stop("the notice the frame is known by was not read: %s" % texts[:3])
        extra = others(m, frame)
        if len(more) <= len(extra):
            return r.stop("a HUD line switched on is not in the measured frame either, so nothing can be said about texts beside the title line")
        r.read("the default look in play at %dx%d: texts beside the title line" % size, "none", extra, lambda v: v == [])
        if size == m.BIG:
            m.with_mock(r, "hud-default", tag, frame, "the default look in play")
        for module in PIECES:
            r.g.run("call %s true" % h.path(r, "SetElementOn", module))
        got[size], scale[size] = pieces(r), h.get(r, settings + "Ui.F")
        r.shot("new-%d" % size[0])
        h.close(r)
    r.read("a new install's HUD: its scale at 1080p, at 1440p", "1, 1.33", [round(float(v or 0), 2) for v in scale.values()], lambda v: v == [1.0, 1.33])
    a, b = got[m.BIG], got[LARGE]
    r.read("timer, finish screen, inputs: which take another share of the screen at 1440p", "none", [p for p in a if not near(a[p], b[p], 3)], lambda v: v == [])
    r.look("Edit HUD with a new install's look at 1080p and 1440p: the same picture", "new-1920", "new-2560")
    return None


LEFT = {"T-0880": "'Skip bigger than' and its slider (gone from WORLD since 2026-12-22), 2560x1664", "T-0881": "the same lines at 2560x1664", "T-0883": "the groups of PAINT and GAME (round 45)",
        "T-1651": "the replay marker's and a compared run's name", "T-0962": "a first-start box's edges (round 44)", "T-1619": "single values and a profile from another shape",
        "T-0739": "a true first start with no config, 1366x768, the run file alone", "T-1652": "a true first start at 1440p"}

STEPS = [
    ("1", "a new install's HUD at 1080p and 1440p", ["T-0739", "T-1652"], new_install, False),
    ("3", "the menu's lines against the mocks", ["T-0880", "T-0881", "T-0883", "T-0900", "T-0962", "T-2207"], gaps, False),
    ("4", "checkpoint labels in the world at 1440p", ["T-1651"], labels, False),
    ("2", "the HUD on other shapes", ["T-1619"], shapes, False),
    ("2k", "the timer dragged at 1440x1080, a restart", ["T-1619"], drag, True),
]
