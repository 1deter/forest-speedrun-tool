"""Round 23 of the test plan (final-test-plan.md): the typed line on practice spots, online spots and Updates (T-2197.md 7 to
10, T-2195.md 7, 8 and 10, T-2198.md 7 and 8, T-2199.md 6 and 8), against a website of the round's own. Played by
scripts/play-round.py; the overlay's folder comes back whole."""
import re

import e2e

NAME = "The typed line: spots and updates"
FILES = "both"
SITE = {}
THERE = "s-00000000ae01"
ONLINE = {THERE: ("Yacht to the camp", "Tester")}
SPOTS = {THERE: ("ForestOverlay segment 1\nexported = 2026-12-24 08:00:00\nplugin   = website\n\n[segment]\nid       = %s\nname     = Yacht to the camp\ncategory = Website\n"
                 "spawn    = 650.00 95.15 -693.00 270 0\nstart    = event first-input\nend      = box 638 95.05 -693.00 3 60 60\n") % THERE}
TWIN, ONE, TWO, COPY, FROM = "e2e r23 twin", "e2e-r23-one", "e2e-r23-two", "e2e-r23-copy", "e2e-r23-from"
DOWN, UP, X, TAB = "E050", "E048", "2d", "0f"


def line(r):
    return r.shared("line")


def page(r):
    return r.shared("practice_page")


def files(r):
    return r.shared("files")


def keys(r):
    return r.shared("20_typed_line")


def get(r, module, field):
    return files(r).get(r, module, field).strip('"')


def ready(r):
    y = r.shared("replays").calm(r)
    f = r.load("08_first_move")
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5")
    r.g.run("release all", "tab close", "tp %.2f %.2f %.2f 270" % (f.X, y + 0.2, f.Z), "wait 0.4")
    return f, y


def spot(r, sid, name=None, more=""):
    """A timed spot of this runner at the flat place, in the list."""
    f, y = ready(r)
    if not files(r).in_list(r, sid):
        text = f.spot(sid, f.X, y + 0.1, f.Z, more=more)
        e2e.segments(r.context(), re.sub(r"(?m)^name( *)= .*$", lambda m: "name%s= %s" % (m.group(1), name), text) if name else text)
    if not files(r).in_list(r, sid):
        r.stop("the spot %s is not in the list" % sid)


# --- practice spots (T-2197.md) --------------------------------------------------------------------------


def twins(r):
    """7: two spots of one name."""
    l = line(r)
    spot(r, ONE, TWIN)
    spot(r, TWO, TWIN)
    offered = [t for t, _ in l.listed(r, "deletespot ") if TWIN in t]
    r.read("two spots of one name in `deletespot `", "each with its own id behind it", offered, lambda v: len(v) == 2 and all(any(s in t for t in v) for s in (ONE, TWO)))
    named = next((t for t in offered if TWO in t), "")
    if not named:
        return r.stop("the second spot is not offered by its id")
    said = l.do(r, "deletespot " + named)
    r.read("`deletespot %s`, ENTER once: what it says, the spots" % named, "ENTER again, both there", [said, files(r).in_list(r, ONE, TWO)], lambda v: "ENTER again" in v[0] and v[1] == [ONE, TWO])
    said = l.do(r, "deletespot " + named, times=2, wait=0.8)
    r.read("ENTER twice: what it answers, the spots left", "SPOT DELETED, only the first", [said, files(r).in_list(r, ONE, TWO)], lambda v: v[0].startswith("SPOT DELETED") and v[1] == [ONE])


def from_a_key(r):
    """T-2197.md 8, T-2195.md 7: what deletes never runs from a key; the lines go as the key hands them over."""
    l = line(r)
    spot(r, FROM)
    name = keys(r).free_key(r)
    r.undo('call %s "unbind %s" true' % (l.path(r, "Execute"), name))
    x, copy = files(r), ONLINE[THERE][0]
    if not x.in_list(r, THERE):
        l.listed(r, "downloadspot ")   # asks for the website's list
        r.until("the website's spots", lambda: get(r, "community", "WebListKnown") == "True" and get(r, "community", "WebBusy") == "False", 30)
        l.do(r, "downloadspot " + copy)
        r.until("the downloaded spot", lambda: x.in_list(r, THERE), 30)
    for text, sid in (("deletespot " + FROM, FROM), ("removespot " + copy, THERE), ("cleartimes " + FROM, FROM)):
        said = l.do(r, "bind %s %s" % (name, text))
        mark = r.log.mark()
        r.g.run('call %s "%s"' % (l.path(r, "RunPressed"), text), "wait 0.6")
        told = re.findall(r"Command line: ([^\r\n]*\(its key\)[^\r\n]*)", r.said(mark))
        r.read("`bind %s %s`, then as its key does it: the log; the spot" % (name, text), "not done, ... runs from the command line only; still there", [said, told[-1] if told else "", x.in_list(r, sid) == [sid]],
               lambda v: "BOUND" in v[0] and v[1].startswith("not done") and "command line only" in v[1] and v[2])
        l.do(r, "unbind " + name)


def by_page(r):
    """T-2197.md 9: the page's own ways, by the methods its buttons call."""
    p, x = page(r), files(r)
    spot(r, FROM)
    if not x.runs(FROM):
        x.finished(r, FROM)
    p.show(r, FROM, p.EDIT)
    before = p.field(r, "_library.All.Count")
    p.call(r, "Duplicate")
    copy = p.field(r, "_selected.Id")
    r.read("DUPLICATE: spots before, after; the one picked", "one more, '... (copy)'", [int(before), int(p.field(r, "_library.All.Count")), p.field(r, "_selected.Name")], lambda v: v[1] == v[0] + 1 and v[2].endswith("(copy)"))
    if copy == FROM:
        return r.stop("the copy is not the spot picked, so nothing more is deleted")
    p.call(r, "AskDelete", p.handle(r, "_selected"))
    r.look("DELETE: the box over the page", r.shot("box-delete"))
    p.answer(r)
    r.read("DELETE answered: the copy, the spot it came from", "gone, there", [x.in_list(r, copy), x.in_list(r, FROM)], lambda v: v == [[], [FROM]])
    p.show(r, FROM)
    p.call(r, "AskClearTimes", p.handle(r, "_selected"))
    p.answer(r)
    r.read("CLEAR TIMES answered: runs of the spot on disk", "0", len(x.runs(FROM)) if x.in_list(r, FROM) else "", lambda v: v == 0)
    r.by_hand("LOCAL, EDIT by the mouse: a new name typed in Name; SAVE HERE with a start and without one; DUPLICATE on ONLINE")


def full_run_copy(r):
    """T-2197.md 10: a copy of a full run stays off the website."""
    l = line(r)
    spot(r, COPY, more="copyof   = any%")
    r.g.run("tab close", "select " + COPY, "restart " + COPY, "wait 1.5", timeout=200)
    offered = [t for t, _ in l.listed(r, "sendspot ")]
    said = l.do(r, "sendspot", times=2)
    r.read("`sendspot` with a copy of a full run picked: is it offered, what it answers", "no; SPOT NOT SENT, a copy of a full run can't go online", [COPY in offered, said],
           lambda v: v[0] is False and v[1].startswith("SPOT NOT SENT") and "copy of a full run" in v[1])


# --- online spots (T-2195.md) ----------------------------------------------------------------------------


def unreadable(r):
    """8: the website can't be read. `down` answers every question with 503; the last list goes with a new start."""
    l = line(r)
    if get(r, "community", "WebListKnown") == "True":
        return r.stop("the website's list was read before: play this step first after a start")
    ready(r)
    r.site.down = True
    try:
        l.open_line(r)
        l.put(r, "downloadspot ")
        r.until("the website's answer", lambda: "Could not read" in get(r, "community", "WebStatus"), 30)
        r.g.run("wait 0.5")
        s = l.state(r)
        r.read("`downloadspot ` with the website not answering: rows, what stands beside it", "0, Could not read the website (why)", [s["rows"], s["right"] or s["hint"]], lambda v: v[0] == "0" and v[1].startswith("Could not read the website"))
        r.look("that line", r.shot("no-website"))
        l.close(r)
    finally:
        r.site.down = False
    r.g.run("call %s %s.WebInvalidate" % (e2e.PLUGIN, r.g.mod("community")))
    l.open_line(r)
    l.put(r, "downloadspot ")

    def read_again():
        """A failed read is asked again after 45 s, when the words are typed."""
        if get(r, "community", "WebListKnown") == "True":
            return True
        r.g.run("wait 3")
        l.put(r, "downloadspot ")
        return False
    r.until("the website's spots", read_again, 60)
    r.g.run("wait 0.5")
    found = l.rows(r)
    l.close(r)
    r.read("the website back, the same words: its spot in the open line", "Yacht to the camp, BY TESTER", found, lambda v: ("Yacht to the camp", "BY TESTER") in v)
    r.by_hand("the PC's network really off: `/ downloadspot` and a space (T-2195.md 8). DOWNLOAD, REMOVE, DELETE ONLINE and On the site by the mouse: round 17 calls their methods")


# --- Updates (T-2198.md) ---------------------------------------------------------------------------------


def switching(r):
    """8: `update` and `tool` while a switch is under way, which the step only says is so."""
    l = line(r)
    ready(r)
    r.set("update", "_switching", True)
    for text, want in (("update", "UPDATES NOT OPENED, it is switching"), ("tool run", "NOT SWITCHED, it is switching")):
        said = l.do(r, text)
        r.read("`%s` while the tool is switching: what it answers, the menu" % text, want + "; closed", [said, get(r, "mainwindow", "PanelOpen")], lambda v, want=want: v == [want, "False"])
    r.g.run("set %s %s._switching false" % (e2e.PLUGIN, r.g.mod("update")))
    r.read("`tool practice` in the practice tool", "NOT SWITCHED, the practice tool is on", l.do(r, "tool practice"), lambda v: v == "NOT SWITCHED, the practice tool is on")


# --- the real keys ---------------------------------------------------------------------------------------


def behind(r):
    """T-2199.md 6 and 8: keys and the wheel move the line only; without it the box has them."""
    l, k, p, x = line(r), keys(r), page(r), files(r)
    for sid in (ONE, FROM, "e2e-r23-a", "e2e-r23-b"):
        spot(r, sid)
    p.show(r, FROM)
    state = lambda: [p.field(r, "_selected.Id"), p.field(r, "_view"), p.field(r, "_listFirst"), get(r, "mainwindow", "PanelOpen")]
    was = state()
    r.real("click", 0, *centre(r), "left", 0.05)
    r.g.run("wait 0.3")
    if state()[0] != was[0]:
        return r.stop("the click meant for an empty place picked another spot")
    k.key(r, k.SLASH)
    if not l.is_open(r):
        return r.stop("`/` did not open the line over the page")
    for code in (DOWN, DOWN, UP, X, TAB, k.BACK):
        k.key(r, code, wait=0.2)
    r.real("wheel", 0, 3, -120, 0.1)
    r.g.run("wait 0.3")
    r.read("`/` over PRACTICE after a click on the page, arrows, a letter, TAB, BACKSPACE, the wheel: spot, page, list, menu", "as before", [state(), str(l.is_open(r))], lambda v: v == [was, "True"])
    r.look("the line over the page, its list moved, the page behind as it was", r.shot("behind"))
    l.close(r)
    p.show(r, FROM, p.EDIT)
    p.call(r, "AskDelete", p.handle(r, "_selected"))
    k.key(r, k.ESC, wait=0.6)
    r.read("DELETE's box without the line, ESC: the box, the spot, the menu", "none, there, open", [p.box(r), x.in_list(r, FROM), get(r, "mainwindow", "PanelOpen")], lambda v: v == ["none", [FROM], "True"])
    p.call(r, "AskDelete", p.handle(r, "_selected"))
    k.key(r, k.ENTER, wait=0.8)
    r.read("the box again, ENTER: the box, the spot", "none, gone", [p.box(r), x.in_list(r, FROM)], lambda v: v == ["none", []])
    r.by_hand("Edit HUD: its list with the arrows, ENTER on a piece, its typed lines (Before, After), ESC back, as before (T-2199.md 8)")


def centre(r):
    """The empty foot of the page's right half, in pixels."""
    w, h = (int(r.g.get("static:UnityEngine.Screen", n)) for n in ("width", "height"))
    return int(w * 0.62), int(h * 0.80)


def updates(r):
    """T-2198.md 7: ENTER on Updates does its one action."""
    k = keys(r)
    ready(r)
    r.g.run("tab update", "wait 1")
    action = get(r, "update", "_line.Action")
    if action != "Check":
        return r.stop("Updates offers %s, not Check: ENTER would download or restart, so it is not pressed" % (action or "nothing"))
    mark = r.mark()
    k.key(r, k.ENTER, wait=2)
    r.read("Updates by its tab, ENTER: the log", "one check, by the key", re.findall(r"Update: check for updates \(([^)]*)\)", r.said(mark)), lambda v: len(v) == 1 and v[0] != "typed")
    r.look("the page after it", r.shot("updates"))


LEFT = {"T-2198": "Updates opened by a notice (7), the switch that goes on with its real download (8)", "T-2199": "the gamepad (9), Edit HUD's typed lines (8)",
        "T-2195": "the real network off (8), the mouse (10; round 17 calls the same methods)", "T-2197": "SAVE HERE and Name by the mouse (9)"}

STEPS = [
    ("2", "the website not answering", ["T-2195"], unreadable, False),
    ("1", "two spots of one name", ["T-2197"], twins, False),
    ("1b", "what deletes, on a key", ["T-2197", "T-2195"], from_a_key, False),
    ("1c", "DUPLICATE, DELETE and CLEAR TIMES on the page", ["T-2197"], by_page, False),
    ("1d", "a copy of a full run", ["T-2197", "T-2195"], full_run_copy, False),
    ("3", "update and tool while it switches", ["T-2198"], switching, False),
    ("4k", "keys and the wheel with a page and a box behind the line", ["T-2199"], behind, True),
    ("3k", "ENTER on Updates", ["T-2198"], updates, True),
]
