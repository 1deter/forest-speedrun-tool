"""Round 44 of the test plan (final-test-plan.md): the two boxes of a first start, and Settings > GENERAL with nothing
sent, with an account on the round's own site, with a token the site refuses, with held problem reports. The run file's
GENERAL is round 1's step 5g. No token is ever read or printed. Played by scripts/play-round.py.

4k deletes and sends what is held, so it stops while older reports are held on that copy: it is a tester's to set them aside,
tasks/notes/round-44-held-reports.md."""
import e2e
import round_site

NAME = "First start and Settings > GENERAL"
FILES = "both"
START = "title"
SITE = {}
SPOT = "e2e-r44-spot"
FEATURES = ("Timing", "Views", "Collectibles", "Paint", "Game", "Online")
OPEN, DELETE = "Runs on the website", "Delete the runs from the website"
# As a new install has it; the address and the empty token are the round's own already.
FRESH = dict([(("Features", f), "false") for f in FEATURES + ("Asked",)] +
             [(("Site", k), "false") for k in ("SendRuns", "SendRunAttempts", "AskedToSend", "SendProblems", "AskedToSendProblems", "HeldProblemsOffered", "HoldBack")])
READY = dict([(("Features", f), "true") for f in FEATURES + ("Asked",)] +
             [(("Site", k), "true") for k in ("AskedToSend", "AskedToSendProblems")] + [(("Site", "SendProblems"), "false"), (("Site", "SendRuns"), "false")])


def pages(r):
    return r.shared("pages")


def get(r, module, field):
    return r.g.get(e2e.PLUGIN, r.g.mod(module) + "." + field).strip('"')


def menu(r, name, *args):
    r.g.run(" ".join(("call %s %s.%s" % (e2e.PLUGIN, r.g.mod("mainwindow"), name),) + args), "wait 1")


def start(r, *values):
    """The game started again with these values in the config."""
    if not e2e.CFG.exists():
        return r.stop("there is no config file")
    both = {}
    for v in values:
        both.update(v)

    def change():
        e2e.CFG.write_text(round_site.with_values(e2e.CFG.read_text(encoding="utf-8-sig"), both), encoding="utf-8")
    r.restart_game(change)
    r.g.run("wait 1")


def boxes(r):
    """[the box about sending, the box of the features], True or False."""
    return [get(r, "mainwindow", "Asking"), get(r, "mainwindow", "FeatureBoxOn")]


def box(r, tag, here, words, mock=None):
    """The box on screen measured, beside its mock; the page behind it is dimmed, so only its own texts are asked for."""
    m = pages(r)
    frame = m.take(r, tag, 4)
    missing = m.says(frame, *words)
    r.read(here + ": which of %s are missing" % ", ".join(words), "none", missing, lambda v: v == [])
    if mock:
        m.with_mock(r, mock, tag, frame, here)
        (r.folder / (tag + ".txt")).write_text(m.M.report(frame, m.M.read(m.MOCKS / (mock + ".tsv"))), encoding="utf-8")
    else:
        r.look(here, tag)
    return frame


def corners(r, name, word):
    """T-0962: the cap of `word` and the box round it in the picture `name`, enlarged."""
    m = pages(r)
    frame = m.M.read(r.folder / (name + ".tsv"))
    caps = [t[0].ink for t in frame.texts() if t[0].text.strip() == word]
    if len(caps) != 1:
        return r.stop("%s stands %d times on the box, not once" % (word, len(caps)))
    x, y, w, h = caps[0]
    around = [f.ink for f in frame.rows if f.kind == "frame" and f.ink[2] > 300 and m.M.cross(f.ink, caps[0])]
    if not around:
        return r.stop("no edge of the box is round %s" % word)
    part = lambda cx, cy, rx, ry: (max(0, (cx - rx) / frame.w), max(0, (cy - ry) / frame.h), min(1, (cx + rx) / frame.w), min(1, (cy + ry) / frame.h))
    bx, by, bw, bh = min(around, key=lambda f: f[2] * f[3])
    r.look("the cap %s, enlarged: its edge is one even line, no brighter corner" % word, name, crop=part(x + w / 2, y + h / 2, 48, 27))
    r.look("the box's upper left corner, enlarged: no brighter pixel", name, crop=part(bx, by, 32, 18))
    r.look("the box's lower right corner, enlarged: the same", name, crop=part(bx + bw, by + bh, 32, 18))


def first_start(r):
    m = pages(r)
    start(r, FRESH)
    for size in (m.BIG, m.NARROW):
        r.window(*size)
        menu(r, "F2Pressed")
        r.read("a first start at %dx%d, F2: the box about sending, the one of the features" % size, "the first alone", boxes(r), lambda v: v == ["True", "False"])
        box(r, "send-%d" % size[0], "the box ONLINE at %dx%d" % size, ["Online", "Runs", "Problem reports", "CONTINUE"], "first-send" if size == m.BIG else None)
        menu(r, "F2Pressed")
        menu(r, "F2Pressed")
        r.read("F2 twice without an answer at %dx%d" % size, "it still asks", boxes(r), lambda v: v[0] == "True")
        r.g.run("tab close", "wait 0.5")
    corners(r, "send-1920", "ENTER")
    r.look("the box ONLINE lies over the title's own menu: is that menu shaded, its words not mixed with the box's", "send-1920")
    r.window(*m.BIG)
    menu(r, "F2Pressed")
    menu(r, "AnswerBox", "test")
    r.read("the first box answered: the box about sending, the one of the features", "the second alone", boxes(r), lambda v: v == ["False", "True"])
    box(r, "features-1920", "the box OVERLAY FEATURES at 1920x1080", ["Overlay features", "Timing", "Views", "Spots", "EVERYTHING"], "first-open")
    r.look("behind the box: a page of the overlay, dimmed; no key of it lit", "features-1920")
    menu(r, "F2Pressed")
    menu(r, "F2Pressed")
    r.read("F2 twice without an answer to the second box", "it still asks", boxes(r), lambda v: v == ["False", "True"])
    r.window(*m.NARROW)
    box(r, "features-1024", "the box OVERLAY FEATURES at 1024x768: whole on the screen", ["Overlay features", "Timing", "Views", "Spots"])
    r.window(*m.BIG)
    menu(r, "FeaturesAll")
    r.look("A pressed: every tick on, the word reads NOTHING", r.shot("features-all"))
    menu(r, "AnswerFeatures", "test")
    r.read("both answered: the boxes, every feature on", "none, True", boxes(r) + [get(r, "practice", "Ctx.Features.AllOn")], lambda v: v == ["False", "False", "True"])
    r.look("answered: the menu itself, not dimmed", r.shot("answered"))
    r.g.run("tab close")


def general(r):
    """Beside its mock is round 53's step 2; here the narrow and the 4:3 screen, and what a new install doesn't show."""
    m = pages(r)
    start(r, READY)
    got = m.beside(r, "settings-general", ["OVERLAY FEATURES"], (m.BIG, (1440, 1080), m.NARROW))
    r.read("GENERAL at 1920x1080: screens to its end (4:3 is one column by design, it scrolls)", "1: nothing to scroll", len(got[m.BIG]), lambda v: v == 1)
    r.read("GENERAL, nothing ever sent: which of OPEN's and DELETE's rows stand there", "neither", rows(r, got[m.BIG]), lambda v: v == [])
    r.read("GENERAL: a Refresh row", "none", [t for t in sorted(m.texts_of(got[m.BIG])) if t.startswith("REFRESH")], lambda v: v == [])
    r.look("the rows from the top: runner, what is sent, features and key hints at the right", "settings-general-1920")
    hold(r)


def rows(r, frames):
    shown = pages(r).texts_of(frames)
    return [w for w in (OPEN, DELETE) if w.upper() in shown]


def page(r, tag):
    m = pages(r)
    m.typed(r, "open settings general")
    r.g.run("wait 1.5")   # it asks the site who this install is
    return m.take(r, tag)


def below(r, frame, *words):
    """The heights of the words, None for one that is not there."""
    at = {pages(r).M.words(t[0].text): t[0].ink[1] for t in frame.texts()}
    return [at.get(w.upper()) for w in words]


def hold(r):
    """T-0782: Hold back stands under Runs once runs are sent."""
    r.shared("run_report").sending(r)
    r.window(*pages(r).BIG)
    frame = page(r, "hold")
    r.read("Runs on: how far HOLD BACK RUNS stands under RUNS, in px", "the next row, 20 to 60, to 86 with the note of RUNS between", (lambda v: v[1] - v[0] if None not in v else "")(below(r, frame, "Runs", "Hold back runs")), lambda v: 20 <= v <= 86)
    r.g.run("tab close")


def account(r):
    """T-0865, T-1343: the rows come with the first run the site took, and only their note goes after a delete."""
    x, m = r.shared("files"), pages(r)
    has = lambda: get(r, "upload", "HasAccount")
    if has() != "False":
        return r.stop("the round starts with an account already")
    e2e.load_slot(r.context(), e2e.SLOT)
    r.cheats(GodMode=True, NoEnemies=True)
    f = r.load("08_first_move")
    y = f.ground(r.g, f.X, f.Z)
    e2e.segments(r.context(), f.spot(SPOT, f.X, y + 0.1, f.Z))
    r.shared("run_report").sending(r)
    x.finished(r, SPOT)
    r.until("the site took the run", lambda: has() == "True", 60)
    frame = page(r, "account")
    r.read("GENERAL once a run was sent: which of OPEN's and DELETE's rows stand there", "both", rows(r, [frame]), lambda v: len(v) == 2)
    r.look("both rows whole, OPEN and DELETE at the right, white", "account")
    r.g.run("call %s %s.DeleteMyData" % (e2e.PLUGIN, r.g.mod("upload")))
    r.until("the delete's answer", lambda: get(r, "upload", "_deleteStatus") not in ("", "Deleting..."), 30)
    r.read("the runs deleted (from the round's own site): the line under the row", "Deleted: 1 run, ...", get(r, "upload", "_deleteStatus"), lambda v: v.startswith("Deleted: 1 run"))
    r.g.run("tab close", "wait 0.5")
    r.shared("pages").typed(r, "open settings keys")
    frame = page(r, "account-after")
    r.read("GENERAL left and opened again: a line that says Deleted", "none", [t for t in m.texts_of([frame]) if t.startswith("DELETED")], lambda v: v == [])
    r.g.run("tab close")


def refused(r):
    """T-1400, T-0865: a token of nobody's, made up here, for the round's own site."""
    if not r.site:
        return r.stop("no local site")
    start(r, READY, {("Site", "Token"): "made-up-by-round-44", ("Site", "TokenSite"): r.site.url})
    frame = page(r, "refused")
    r.until("the site's no", lambda: get(r, "upload", "_tokenBad") == "True", 20)
    frame = page(r, "refused")
    r.read("a token the site refuses: OPEN and DELETE work", "no, no", [get(r, "upload", "CanSignIn"), get(r, "upload", "CanDelete")], lambda v: v == ["False", "False"])
    why = "The website does not know this install."
    r.read("the reason on the page: missing of '%s'" % why, "none", pages(r).says(frame, why), lambda v: v == [])
    r.look("OPEN and DELETE are grey, the reason stands once, under the row", "refused")
    r.g.run("tab close")
    start(r, READY, {("Site", "Token"): "", ("Site", "TokenSite"): ""})


def held(r):
    """T-0782, T-0784: two problems held while reports are off, then reports turned on (to the round's own site)."""
    x = r.shared("files")
    start(r, READY, {("Site", "HeldProblemsOffered"): "false"})
    r.undo("problems restore")
    r.g.run("problems off")
    r.g.run("problemtest round 44", "wait 12", timeout=60)
    n = lambda: int(get(r, "problems", "_held.Count") or 0)
    r.until("a held report", lambda: r.g.run("call %s %s.ReadHeld" % (e2e.PLUGIN, r.g.mod("problems"))) and n() > 0, 30)
    r.g.run("problems on", "wait 1")
    said = [t for t in x.notices(r) if "problem report" in t.lower()]
    r.read("reports turned on with %d held: the notices about them" % n(), "one, N PROBLEM REPORTS WAITING", said, lambda v: len(v) == 1 and "waiting" in v[0].lower())
    r.look("the notice, its key beside it, yellow edge", r.shot("held-notice"), crop=(0.2, 0, 0.8, 0.3))
    menu(r, "F2Pressed")
    r.look("F2 now: GENERAL, the row of the held reports lit, SEND / DELETE at its right", r.shot("held-row"))
    r.read("the page that opened: missing of 'Problem reports'", "none", pages(r).says(pages(r).take(r, "held-page"), "Problem reports"), lambda v: v == [])
    r.g.run("tab close")


def answered(r):
    """T-0748, T-0955: DELETE (asked twice) and SEND of the held reports' row by the real mouse."""
    m, c = pages(r), r.shared("controls")
    start(r, READY, {("Site", "HeldProblemsOffered"): "false"})
    r.window(*m.BIG)
    r.undo("problems restore")
    state = lambda: [int(get(r, "problems", "_held.Count") or 0), get(r, "problems", "OfferOpen"), get(r, "problems", "_offered.Value")]

    r.g.run("call %s %s.ReadHeld" % (e2e.PLUGIN, r.g.mod("problems")))
    if state()[0]:
        return r.stop("%d reports are held already and this step deletes what is held: set them aside first, tasks/notes/round-44-held-reports.md" % state()[0])

    def offer(text):
        """Its row on GENERAL, one report made and held: where a word of it stands."""
        r.g.run("tab close", "problems off", "set %s %s._offered.Value false" % (e2e.PLUGIN, r.g.mod("problems")))
        r.g.run("problemtest " + text, "wait 12", timeout=60)
        r.until("a held report", lambda: r.g.run("call %s %s.ReadHeld" % (e2e.PLUGIN, r.g.mod("problems"))) and state()[0] > 0, 30)
        r.g.run("problems on", "wait 1")
        m.typed(r, "open settings general")
        label, frame = get(r, "problems", "_offerText.text"), m.take(r, "held-" + text.split()[-1])

        def at(word):
            return c.word(word, label)(frame) or r.stop("%s is not in the held reports' row" % word)
        return at

    def press(where, wait):
        if not where:
            return
        r.real("click", 0.2, round(where[0]), round(where[1]), "left", 0.06)
        r.g.run("wait %g" % wait)
    delete = offer("round 44 first")("DELETE")
    held_now = state()[0]
    press(delete, 0.4)
    r.read("one click on DELETE of the held reports: reports held, the row there, answered", "as many (%d), True, False" % held_now, state(), lambda v: v == [held_now, "True", "False"])
    r.g.run("wait 3.5")      # SURE? goes after 3 s
    press(delete, 0.2)
    press(delete, 0.8)
    r.read("DELETE, then the same place at once: reports held, the row there, answered", "0, False, True", state(), lambda v: v == [0, "False", "True"])
    press(offer("round 44 second")("SEND"), 0.8)
    r.read("SEND: the row there, answered", "False, True", state()[1:], lambda v: v == ["False", "True"])
    r.g.run("tab close")


LEFT = {"T-0954": "GENERAL with the run file alone, and with a linked speedrun.com account",
        "T-0782": "a new zone offers a box only; a list that opened upward and gets shorter while typing",
        "T-0960": "the run file's GENERAL", "T-0748": "KEYS and KEY REMAPS (rounds 53, 45), each control clicked", "T-0984": "the online lists refreshing by themselves"}

STEPS = [
    ("1", "a first start: both boxes beside their mocks", ["T-0786", "T-0812", "T-0906", "T-0904", "T-0962"], first_start, False),
    ("2", "GENERAL, nothing sent yet", ["T-0748", "T-0960", "T-0963", "T-0964", "T-0911", "T-0954", "T-0984", "T-0865", "T-1400", "T-0782"], general, False),
    ("3", "GENERAL with an account", ["T-0865", "T-1343", "T-1400"], account, False),
    ("3b", "GENERAL with a refused token", ["T-0865", "T-1343", "T-1400"], refused, False),
    ("4", "held problem reports", ["T-0782"], held, False),
    ("4k", "the held reports' row by the mouse", ["T-0748", "T-0955"], answered, True),
]
