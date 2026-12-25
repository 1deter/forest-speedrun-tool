"""Round 53: the menu pages beside their mocks (final-test-plan.md, rounds 15 to 23, 41 and 44 to 50; this is the first
version, five pages). Each page is opened by the typed line at two or three sizes; Core/TextProbe writes down where
every text stands and scripts/page_measure.py finds what is cut, over something or too small. Beside the mock
(tests/rounds/mocks, drawn at 1920x1080) nothing is judged here: what differs is counted, an eye decides. A page that
follows a later decision is right (`since` in pages.json). Played by scripts/play-round.py."""
import json
import os
import shutil
import sys

import e2e

sys.path.insert(0, str(e2e.ROOT / "scripts"))
import page_measure as M

NAME = "menu pages beside their mocks (first five)"
FILES = "both"
START = "title"

MOCKS = e2e.ROOT / "tests" / "rounds" / "mocks"
PROBE = "static:ForestOverlay.Core.TextProbe"
FEWEST = 8       # texts: every page has its tabs, its page row and BACK
BIG, NARROW, WIDE = (1920, 1080), (1024, 768), (1366, 768)
SCROLLS = 12     # a page is never longer than this many screens


def first(found):
    """A list for one line: the first two, how many more."""
    return found if len(found) < 3 else found[:2] + ["and %d more, see its .txt" % (len(found) - 2)]


def take(r, name):
    """The frame on screen as measured, its picture beside it; ends the step when it can't be read."""
    path = r.folder / (name + ".tsv")
    e2e.remove([path])
    r.g.run("call %s Arm" % PROBE, "wait 0.4", 'call %s Save "%s"' % (PROBE, path.as_posix()), "wait 0.1")
    if not path.exists():
        r.stop("no frame was written for %s: is this a Dev build, is the page open?" % name)
    frame = M.read(path)
    if frame.errors:
        r.stop("the frame of %s could not be read: %s" % (name, frame.errors[0]))
    if len(frame.texts()) < FEWEST:
        r.stop("only %d texts on %s: the menu is not open" % (len(frame.texts()), name))
    r.shot(name)
    return frame


def judge(r, name, frame, what, mock=None):
    """One line for all that a ruler can tell; the whole list goes to <name>.txt."""
    (r.folder / (name + ".txt")).write_text(M.report(frame, mock), encoding="utf-8")
    faults = [kind + f for kind, found in (("cut: ", M.cut(frame)), ("over each other: ", M.overlaps(frame)),
                                           ("a line through ", M.struck(frame)), ("too small: ", M.small(frame))) for f in found]
    r.read(what + ": texts cut, over each other, struck through or under %g px" % M.SMALLEST, "none", first(faults), lambda v: v == [])


def opened(r, page):
    """The page on screen, by the typed line."""
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5")
    t = r.shared("01_run_menus").typed(r, page["open"], enter=True)
    if t["faults"] or not t["runs"]:
        r.stop("'%s' can't be typed: %s" % (page["open"], t["hint"] or "%d wrong words" % t["faults"]))
    r.g.run("wait 0.5")


def beside(r, name, words, sizes=(BIG, NARROW), module="settings"):
    """The page at each size, to its end; {size: its frames from the top}. `words`: two or three texts the page must show."""
    page, out = json.loads((MOCKS / "pages.json").read_text(encoding="utf-8"))[name], {}
    mock = M.read(MOCKS / (name + ".tsv"))
    for size in sizes:
        r.window(*size)
        opened(r, page)
        scroll = "%s %s._frame.S" % (e2e.PLUGIN, r.g.mod(module))
        r.g.run("call %s.Step -999" % scroll, "wait 0.3")
        frames, at = [], "%s-%d" % (name, size[0])
        for part in range(SCROLLS):
            tag = at + ("" if part == 0 else "-%d" % (part + 1))
            frame = take(r, tag)
            what = "%s at %dx%d%s" % (page["open"][5:], size[0], size[1], "" if part == 0 else ", scrolled %d" % part)
            if part == 0:
                missing = [w for w in words if M.words(w) not in [M.words(x[0].text) for x in frame.texts()]]
                if missing:
                    r.stop("%s does not show %s: another page is open" % (what, ", ".join(missing)))
            judge(r, tag, frame, what, mock if size == BIG and part == 0 else None)
            frames.append(frame)
            if part == 0 and size == BIG:
                shutil.copy(str(MOCKS / (name + ".png")), str(r.folder / (at + "-mock.png")))
                same, only, new = M.against(frame, mock)
                r.look("%s, then its mock: %d of %d shared texts in place, %d only in the mock, %d only on the page (%s.txt)%s"
                       % (what, len([s for s in same if abs(s[1]) <= M.NEAR and abs(s[2]) <= M.NEAR]), len(same), len(only), len(new), tag,
                          "; since the mock: " + page["since"] if page["since"] else ""), tag, at + "-mock")
            else:
                r.look("%s: even gaps, straight columns, nothing crowded" % what, tag)
            first_row, last = (r.g.get(e2e.PLUGIN, "%s._frame.S.%s" % (r.g.mod(module), f)) for f in ("First", "MaxFirst"))
            if int(first_row) >= int(last):
                break
            r.g.run("call %s.Step %d" % (scroll, 9), "wait 0.4")
        else:
            r.stop("%s has no end after %d screens" % (page["open"][5:], SCROLLS))
        out[size] = frames
    return out


def texts_of(frames):
    return {M.words(x[0].text) for f in frames for x in f.texts()}


def keys(r):
    got = beside(r, "settings-keys", ["RESET ALL KEYS", "PRACTICE AND RUNS"], (BIG, NARROW, WIDE))
    every = texts_of(got[BIG])
    r.read("KEYS: pages PERFORMANCE and LOADS", "neither", sorted(every & {"PERFORMANCE", "LOADS"}), lambda v: v == [])
    r.read("KEYS at 1920x1080: the upright line between the columns", "one", M.column_lines(got[BIG][0]), lambda v: len(v) >= 1)


def general(r):
    got = beside(r, "settings-general", ["OVERLAY FEATURES"])
    r.read("GENERAL: a Refresh lists row", "none", [t for t in sorted(texts_of(got[BIG]) | texts_of(got[NARROW])) if t.startswith("REFRESH")], lambda v: v == [])
    r.read("GENERAL at 1920x1080: screens to its end, the upright line", "1, at least one line", [len(got[BIG]), M.column_lines(got[BIG][0])], lambda v: v[0] == 1 and len(v[1]) >= 1)
    r.read("GENERAL at 1024x768 (one column): an upright line", "none", M.column_lines(got[NARROW][0]), lambda v: v == [])


def deaths(r):
    beside(r, "settings-deaths", ["ON DEATH", "CAVE CAPTURE"])


def game(r):
    beside(r, "settings-game", ["GOD MODE"])


def world(r):
    e2e.load_slot(r.context(), e2e.SLOT)
    beside(r, "views-world", ["NOCLIP", "WIREFRAME"], module="debugview")


# What a still picture of the page at rest can't show.
CLICKS = "each control clicked and its setting saved"
LEFT = {"T-0748": "the page with the run file alone, " + CLICKS, "T-0984": "the online lists refreshing by themselves",
        "T-0759": "each answer clicked, a death with each, the run file alone", "T-0781": "PAINT, " + CLICKS, "T-0955": "PAINT, " + CLICKS,
        "T-0763": "RUN LINES and REPLAY, the preview following its rows", "T-0451": "flying, Go to, Fullbright (T-0451's own steps)"}

STEPS = [
    ("1", "Settings > KEYS", ["T-0808", "T-1402", "T-0807"], keys, False),
    ("2", "Settings > GENERAL", ["T-0748", "T-0960", "T-0963", "T-0964", "T-0984"], general, False),
    ("3", "Settings > DEATHS", ["T-0759", "T-0781"], deaths, False),
    ("4", "Settings > GAME", ["T-0781", "T-0955"], game, False),
    ("5", "Views > WORLD, slot 1 loaded", ["T-0763", "T-0451"], world, False),
]
