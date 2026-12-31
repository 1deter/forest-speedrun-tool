"""What the rounds with menu pages share (r.shared("pages")): a page opened at several sizes and measured to its end
(Core/TextProbe writes down where every text stands, scripts/page_measure.py finds what is cut, over something or too
small), and laid beside its mock (tests/rounds/mocks, drawn at 1920x1080). Beside the mock nothing is judged here: what
differs is counted, an eye decides; a page that follows a later decision is right (`since` in pages.json)."""
import json
import shutil
import sys

import e2e

sys.path.insert(0, str(e2e.ROOT / "scripts"))
import page_measure as M

MOCKS = e2e.ROOT / "tests" / "rounds" / "mocks"
PROBE = "static:ForestOverlay.Core.TextProbe"
FEWEST = 8       # texts: every page has its tabs, its page row and BACK
BIG, NARROW, WIDE = (1920, 1080), (1024, 768), (1366, 768)
SCROLLS = 12     # a page is never longer than this many screens


def first(found):
    """A list for one line: the first two, how many more."""
    return found if len(found) < 3 else found[:2] + ["and %d more, see its .txt" % (len(found) - 2)]


def take(r, name, fewest=FEWEST):
    """The frame on screen as measured, its picture beside it; ends the step when it can't be read. `fewest`: texts that
    must be on it, for the HUD without the menu."""
    path = r.folder / (name + ".tsv")
    e2e.remove([path])
    r.g.run("call %s Arm" % PROBE, "wait 0.4", 'call %s Save "%s"' % (PROBE, path.as_posix()), "wait 0.1")
    if not path.exists():
        r.stop("no frame was written for %s: is this a Dev build, is the page open?" % name)
    frame = M.read(path)
    if frame.errors:
        r.stop("the frame of %s could not be read: %s" % (name, frame.errors[0]))
    if len(frame.texts()) < fewest:
        r.stop("only %d texts on %s: what it should show is not open" % (len(frame.texts()), name))
    r.shot(name)
    return frame


def judge(r, name, frame, what, mock=None, fine=()):
    """One line for all that a ruler can tell; the whole list goes to <name>.txt. A key hint under the limit is a fault
    (docs/ux.md check 50); any other small text is told by what this gives back, for the page's `look` line. `fine`: how the entries begin that
    this frame has by design; its .txt still lists them."""
    (r.folder / (name + ".txt")).write_text(M.report(frame, mock), encoding="utf-8")
    faults = [kind + f for kind, found in (("cut: ", M.cut(frame)), ("over each other: ", M.overlaps(frame)),
                                           ("a line through ", M.struck(frame)), ("too small a key hint: ", M.small(frame, True))) for f in found if not (kind + f).startswith(tuple(fine))]
    r.read(what + ": texts cut, over each other, struck through, key hints under %g px" % M.SMALLEST, "none", first(faults), lambda v: v == [])
    return "; %d other small texts, see its .txt" % len(M.small(frame, False)) if M.small(frame, False) else ""


def with_mock(r, name, tag, frame, here, tiny=""):
    """The picture `tag` with the frame measured from it, beside the mock `name`: one line for an eye."""
    mock, since = M.read(MOCKS / (name + ".tsv")), json.loads((MOCKS / "pages.json").read_text(encoding="utf-8"))[name]["since"]
    shutil.copy(str(MOCKS / (name + ".png")), str(r.folder / (tag + "-mock.png")))
    same, only, new = M.against(frame, mock)
    r.look("%s, then its mock: %d of %d shared texts in place, %d only in the mock, %d only on the page (%s.txt)%s"
           % (here, len([s for s in same if abs(s[1]) <= M.NEAR and abs(s[2]) <= M.NEAR]), len(same), len(only), len(new), tag,
              ("; since the mock: " + since if since else "") + tiny), tag, tag + "-mock")


def typed(r, line):
    """A page opened by the typed line."""
    t = r.shared("01_run_menus").typed(r, line, enter=True)
    if t["faults"] or not t["runs"]:
        r.stop("'%s' can't be typed: %s" % (line, t["hint"] or "%d wrong words" % t["faults"]))
    r.g.run("wait 0.5")


VIEWS_PAGES = {"views-world": 0, "views-lines": 1, "views-replay": 2}     # Data/ViewsPages


def opened(r, name):
    """A page of pages.json by its typed line; `open views` alone comes back to the page that was open last."""
    typed(r, json.loads((MOCKS / "pages.json").read_text(encoding="utf-8"))[name]["open"])
    if name in VIEWS_PAGES:
        at = "%s %s._page" % (e2e.PLUGIN, r.g.mod("debugview"))
        r.g.run("set %s %d" % (at, VIEWS_PAGES[name]), "wait 0.6")
        if r.g.get(*at.split(" ")) != str(VIEWS_PAGES[name]):
            r.stop("the page %s of Views did not open" % name)


def says(frame, *words):
    """Those of the words that no text of the frame is, capitals aside."""
    shown = [M.words(x[0].text) for x in frame.texts()]
    return [w for w in words if M.words(w) not in shown]


def beside(r, name, words, sizes=(BIG, NARROW), module="settings", scroll="_frame.S", then=None, what=None, deep=(), fine=()):
    """The page at each size, to its end; {size: its frames from the top}. `name`: its entry in pages.json, None for a page
    with no mock (`what` = (its name, the typed line)). `words`: two or three texts the page must show. `scroll`: the
    module's BlockScroll, None for a page that has none. `then()`: called once the page is open, to bring it to its state. `deep`: texts that must be somewhere on the page, scrolled to or not. `fine`: judge's."""
    page, out = json.loads((MOCKS / "pages.json").read_text(encoding="utf-8"))[name] if name else {"open": what[1]}, {}
    mock = M.read(MOCKS / (name + ".tsv")) if name else None
    title = what[0] if what else page["open"][5:]
    tag0 = name or title.lower().replace(" ", "-")
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5")
    for size in sizes:
        r.window(*size)
        typed(r, page["open"])
        if then:
            then()
        at = "%s %s.%s" % (e2e.PLUGIN, r.g.mod(module), scroll)
        if scroll:
            r.g.run("call %s.Step -999" % at, "wait 0.3")
        frames, tag1 = [], "%s-%d" % (tag0, size[0])
        for part in range(SCROLLS):
            tag = tag1 + ("" if part == 0 else "-%d" % (part + 1))
            frame = take(r, tag)
            here = "%s at %dx%d%s" % (title, size[0], size[1], "" if part == 0 else ", scrolled %d" % part)
            if part == 0:
                missing = says(frame, *words)
                if missing:
                    r.stop("%s does not show %s: another page is open" % (here, ", ".join(missing)))
            tiny = judge(r, tag, frame, here, mock if size == BIG and part == 0 else None, fine)
            frames.append(frame)
            if mock and part == 0 and size == BIG:
                with_mock(r, name, tag, frame, here, tiny)
            else:
                r.look("%s: even gaps, straight columns, nothing crowded%s" % (here, tiny), tag)
            if not scroll:
                break
            first_row, last = (r.g.get(at.split(" ")[0], "%s.%s" % (at.split(" ")[1], f)) for f in ("First", "MaxFirst"))
            if int(first_row) >= int(last):
                break
            r.g.run("call %s.Step %d" % (at, 9), "wait 0.4")
        else:
            r.stop("%s has no end after %d screens" % (title, SCROLLS))
        gone = [w for w in deep if M.words(w) not in texts_of(frames)]
        if gone:
            r.stop("%s at %dx%d has no %s from its top to its end" % (title, size[0], size[1], ", ".join(gone)))
        out[size] = frames
    return out


def texts_of(frames):
    return {M.words(x[0].text) for f in frames for x in f.texts()}
