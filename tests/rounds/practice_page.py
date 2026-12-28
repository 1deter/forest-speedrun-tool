"""What the rounds of the Practice tab share (r.shared("practice_page")): a spot picked on its page, TIMES or EDIT shown,
the box that asks, a frame's texts read, a spot with checkpoints run on foot."""
import re

import e2e

EDIT, TIMES = "Edit", "Times"


def pages(r):
    return r.shared("pages")


def files(r):
    return r.shared("files")


def field(r, name):
    return files(r).get(r, "practice", name).strip('"')


def call(r, name, *args):
    r.g.run("call " + " ".join((files(r).practice(r, name),) + args), "wait 0.4")


def handle(r, name):
    """A live object of the module as an argument of a call."""
    return '"@%s"' % files(r).practice(r, name).replace(" ", "::", 1)


def show(r, sid, view=TIMES):
    """The Practice tab with the spot picked and one of its two pages (an untimed spot has EDIT alone)."""
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5")
    pages(r).typed(r, "open practice local")
    turn(r, sid, view)


def turn(r, sid, view=TIMES):
    r.g.run("select " + sid, "wait 0.3", "set %s %d" % (files(r).practice(r, "_view"), view == EDIT), "wait 0.6")
    if field(r, "_selected.Id") != sid:
        r.stop("the spot %s was not picked" % sid)


def frame(r, name):
    return pages(r).take(r, name)


def texts(shown):
    return [t[0].text for t in shown.texts()]


def tint(shown, text):
    """[red, green, blue, alpha in percent] of the text as drawn, None when it is not on the page."""
    found = [t[0] for t in shown.texts() if pages_words(t[0].text) == pages_words(text)]
    return [int(c) for c in found[0].color] + [round(found[0].alpha * 100)] if found else None


def hovered(r, text, name):
    """The frame `name` with the real mouse on the text (ALONE steps, 1920x1080)."""
    before = frame(r, name + "-before")
    found = [t[0].ink for t in before.texts() if pages_words(t[0].text) == pages_words(text)]
    if not found:
        r.stop("%s is not on the page" % text)
        return before
    x, y, w, h = found[0]
    r.real("hover", 0.3, int(x + w / 2), int(y + h / 2))
    r.g.run("wait 1")
    return frame(r, name)


def pages_words(text):
    return re.sub(r"\s+", " ", text).strip().upper()


def box(r):
    """[the question, what goes] of the open box, "none" when none is open."""
    return [field(r, "_confirm.Title"), field(r, "_confirm.What")] if field(r, "_confirm.Open") == "True" else "none"


def answer(r, yes=True):
    call(r, "_confirm." + ("Yes" if yes else "Back"))
    r.g.run("wait 0.6")


def on_foot(r, sid, more=1):
    """`more` runs of the spot walked from its start through its checkpoints into its end, each on disk before the next."""
    x = files(r)
    for _ in range(more):
        n = len(x.runs(sid))
        r.g.run("tab close", "select " + sid, "restart " + sid, "wait 0.5", "axis Vertical 1 3", "wait 3.2", "release all", timeout=200)
        r.until("the run of %s on disk" % sid, lambda: len(x.runs(sid)) > n, 15)


def left(r, sid, times=1):
    """Runs of the spot begun and aborted by the abort key's own method."""
    for _ in range(times):
        r.g.run("tab close", "select " + sid, "restart " + sid, "wait 0.5", "axis Vertical 1 0.5", "wait 0.7", timeout=200)
        if r.g.get(e2e.PLUGIN, r.g.mod("runtimer") + ".Run.Recorder.State") != "Running":
            r.stop("the clock of %s did not start" % sid)
        r.g.run("call %s %s.AbortRun" % (e2e.PLUGIN, r.g.mod("runtimer")), "wait 1.2")   # two within one second would share a line's time


def checkpoints(r, names, y, end=""):
    """Checkpoints on the way of tests/e2e/08_first_move.py, for its spot()'s `more`; `end`: the last split's name."""
    f = r.load("08_first_move")
    lines = ["split    = " + end] if end else []   # right after the end: its own name
    for i, name in enumerate(names):
        lines += ["check    = box %.1f %.2f %.2f 0.2 20 20" % (647 - 4 * i, y, f.Z), "split    = " + name]
    return "\n".join(lines)
