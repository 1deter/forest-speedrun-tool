"""What the rounds on Edit HUD share (r.shared("edit_hud")): one of its pages open, as a click on its row leaves it,
and a word of the measured picture clicked by the real mouse."""
import e2e

HUD = "Host.Hud.Widgets"
END = ("too small a key hint: END ",)     # the last split of the sample timer and finish screen, no key: judge's `fine`
PIECES = {"timer": "runtimer", "finish": "runresults", "inputs": "inputs"}


def path(r, field, module="mainwindow"):
    return "%s %s.%s" % (e2e.PLUGIN, r.g.mod(module), field)


def get(r, field, module="mainwindow"):
    return r.g.get(e2e.PLUGIN, r.g.mod(module) + "." + field).strip('"')


def hud(r, field):
    return get(r, HUD + "." + field)


def to(r, page):
    """Edit HUD open at `page`: list, timer, finish, inputs, values, or a value's key (ShowSpeed)."""
    at = path(r, HUD + ".")
    if hud(r, "Editing") != "True":
        r.g.run("call " + path(r, "BeginHudEdit"), "wait 0.8")
    if page in PIECES:
        r.g.run("set %s_picked @%s::%s" % (at, e2e.PLUGIN, r.g.mod(PIECES[page])), "call %sGoTo Element" % at)
        want = "Element"
    elif page in ("list", "values"):
        want = page.capitalize()
        r.g.run("call %sGoTo %s" % (at, want))
    else:
        n = line(r, page)
        r.g.run("set %s_valueLine %d" % (at, n), "call %sOpenText %d" % (at, n), "call %sGoTo Value" % at)
        want = "Value"
    r.g.run("wait 0.6")
    if hud(r, "_page") != want or hud(r, "Editing") != "True":
        r.stop("Edit HUD's page %s did not open" % page)


def line(r, key):
    """The place of a value (its config key) in the HUD's list of values."""
    n = r.g.get("static:ForestOverlay.Data.HudLines", "All.Length")
    for i, b in enumerate(r.g.run(*["get static:ForestOverlay.Data.HudLines All[%d].ConfigKey" % i for i in range(int(n or 0))], errors_ok=True)):
        if b.lines and e2e.parse_value(b.lines[0]).strip('"') == key:
            return i
    r.stop("the HUD has no value %s" % key)
    return 0


def close(r):
    r.g.run("call " + path(r, HUD + ".StopEditing"), "wait 0.3")


def shows(r, key, on):
    """A value ticked on or off, as its tick on the VALUES page."""
    r.g.run("call %s %d %s" % (path(r, HUD + "._settings.SetShows"), line(r, key), str(bool(on)).lower()))


def without_inputs(r):
    """The input display off for the step: a runner's own profile may have it where Edit HUD's page covers it, and the
    measure counts its letters under the page, which is a little see-through, as texts over each other."""
    if get(r, "ElementOn", "inputs") == "True":
        r.undo("call %s true" % path(r, "SetElementOn", "inputs"))
        r.g.run("call %s false" % path(r, "SetElementOn", "inputs"), "wait 0.3")


def spots(frame, word):
    """Where the word stands on the picture, each text that is exactly it: (x, y) of its middle."""
    m = [t[0].ink for t in frame.texts() if t[0].text.strip().upper() == word.upper()]
    return [(int(x + w / 2), int(y + h / 2)) for x, y, w, h in m]


def click(r, frame, word, at=None, wait=0.6):
    """The real mouse on a word of the frame just measured; `at` picks one of several."""
    found = [at] if at else spots(frame, word)
    if len(found) != 1:
        return r.stop("'%s' stands %d times on the page, not once" % (word, len(found)))
    r.real("click", 0.2, found[0][0], found[0][1], "left", 0.06)
    r.g.run("wait %g" % wait)
    return True
