"""The typed command line as the rounds use it (r.shared("line")): a line typed over the bridge into the line's own
session, the same methods its keys call, and what it shows or answers read from it. The bridge drops quotes, so names of
several words are typed without them, which the line takes (T-1590)."""
import e2e

LINE = "commandline"
NOTHING = "nothing said"
CHUNK = 40


def path(r, field):
    return "%s %s.%s" % (e2e.PLUGIN, r.g.mod(LINE), field)


def get(r, field):
    """A value of the line's module, "" when nothing came back, NOTHING for an empty text."""
    b = r.g.run("get %s %s" % (e2e.PLUGIN, e2e.quote(r.g.mod(LINE) + "." + field)))[0]
    return e2e.parse_value(b.lines[0]) or NOTHING if b.lines else ""   # g.get gives "" for both


def is_open(r):
    return get(r, "PanelOpen") == "True"


def open_line(r):
    """Open and empty, as `/` leaves it."""
    if is_open(r):
        close(r)
    back = ("set %s false" % path(r, "PanelOpen"),)   # a step that stops leaves no line on the screen
    if back not in r._undo:
        r.undo(*back)
    r.g.run("call " + path(r, "TogglePanel"), "wait 0.4")
    if not is_open(r):
        r.stop("the command line did not open")


def close(r):
    if is_open(r):
        r.g.run("call " + path(r, "TogglePanel"), "wait 0.3")


def put(r, text):
    """`text` in the open line in place of what is there."""
    r.g.run("call " + path(r, "_s.SelectAll"), "call " + path(r, "_s.Backspace") + " false", *(['call %s "%s"' % (path(r, "_s.Type"), text)] if text else []) + ["wait 0.3"])


def state(r):
    names = {"faults": "Faults.Count", "runs": "CanRun", "hint": "Hint[0].Text", "right": "HintRight", "ghost": "Ghost", "rows": "Rows.Count", "said": "Result", "first": "First"}
    out = {}
    for name, b in zip(names, r.g.run(*["get " + path(r, "_s." + f) for f in names.values()], errors_ok=True)):
        out[name] = "" if b.error or not b.lines else e2e.parse_value(b.lines[0]).strip('"')
    return out


def rows(r, most=400):
    """Every row of the open line's list as (text, what stands at its right), in order."""
    n = min(int(state(r)["rows"] or 0), most)
    out = []
    for start in range(0, n, CHUNK):
        some = range(start, min(n, start + CHUNK))
        v = [e2e.parse_value(b.lines[0]).strip('"') if b.lines and not b.error else "" for b in
             r.g.run(*["get %s" % path(r, "_s.Rows[%d].%s" % (i, f)) for i in some for f in ("Label", "Info")], errors_ok=True)]
        out += list(zip(v[::2], v[1::2]))
    return out


def listed(r, text, most=400):
    """The rows under `text`, typed into the line, which is closed again."""
    open_line(r)
    put(r, text)
    found = rows(r, most)
    close(r)
    return found


def shows(r, text):
    """What the line says of `text`, closed again."""
    open_line(r)
    put(r, text)
    s = state(r)
    close(r)
    return s


def do(r, text, times=1, wait=0.6):
    """`text` typed and entered with Shift held (`times`: a line that wipes something asks for Enter twice); what the line
    answers. "" when nothing came back, NOTHING when it has nothing to say."""
    open_line(r)
    put(r, text)
    for _ in range(times):
        r.g.run("call %s true" % path(r, "Enter"), "wait %.1f" % wait)
    said = get(r, "_s.Result")
    if said == NOTHING:   # refused before it ran: the reason stands under the line
        if get(r, "_s.Edit.Text") not in ("", NOTHING):   # the text is still there: it did not run
            s = state(r)
            said = "not run: %s" % " ".join(x for x in (s["hint"], s["right"]) if x)
    close(r)
    return " ".join(said.split())


def answers(r, *pairs):
    """[what each line answers]; a pair is (text, words its answer must have)."""
    for text, want in pairs:
        r.read("`%s`" % text, want, do(r, text), lambda v, want=want: want.lower() in v.lower())
