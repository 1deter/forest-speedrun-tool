"""Each control of a page of settings clicked by the real mouse and its setting read back (r.shared("controls")). The rows
are found by their words in the measured frame, their values by the bridge's `setting`. ALONE steps only."""
import re

import e2e

LINE = re.compile(r'^\s*(\S+) = (.*?)   \((\w+), (.*?)(?:, "([^"]*)")?(, not shown now)?\)\s*$')
SCREENS = 6


def declared(r):
    """{id: (kind, what it takes, its label)} of the settings that show now."""
    out = {}
    for line in r.g.run("setting")[0].lines:
        m = LINE.match(line)
        if m and not m.group(6):
            out[m.group(1)] = (m.group(3), m.group(4), m.group(5) or "")
    return out


def value(r, sid):
    lines = "\n".join(r.g.run("setting " + sid, errors_ok=True)[0].lines)
    return re.split(r"\s{2,}\(", lines.split(" = ", 1)[1])[0].strip() if " = " in lines else ""


def words(text):
    return re.sub(r"\s+", " ", text).strip().casefold()


def target(frame, kind, takes, label, now):
    """Where to click so that the setting changes: (x, y), None when its row is not on this frame."""
    if kind == "Choice" and not words(label):     # a page's first row, its choices alone
        found = [[t[0].ink for t in frame.texts() if words(t[0].text) == words(one)] for one in takes.split("|") if words(one) != words(now)]
        return next(((i[0][0] + i[0][2] / 2, i[0][1] + i[0][3] / 2) for i in found if len(i) == 1), None)
    plain = lambda t: " ".join(t.split())
    rows = [t[0].ink for t in frame.texts() if plain(t[0].text) == plain(label)] or \
           [t[0].ink for t in frame.texts() if words(t[0].text) == words(label)]     # as it is written first: Runs is a row, RUNS a tab
    rows = [i for i in rows if i[3] < 1.5 * min(j[3] for j in rows)]     # 100% is a row and, in larger type, a tab
    if len(rows) != 1:
        return None
    x, y, w, h = rows[0]
    mid = y + h / 2
    if kind == "Tick":
        return x + w / 2, mid
    if kind in ("Slider", "Fraction"):   # the hairline of its row: one end of it, the one the handle is farther from
        lines = [f.ink for f in frame.rows if f.kind == "fill" and f.ink[3] <= 3 and 40 < f.ink[2] < 400 and f.ink[0] > x + w and abs(f.ink[1] - mid) < 8]
        if not lines:
            return None
        a, b, c, d = lines[0]
        hand = [f.ink[0] for f in frame.rows if f.kind == "fill" and f.ink[2] <= 6 and 6 < f.ink[3] < 30 and a - 4 <= f.ink[0] <= a + c + 4 and abs(f.ink[1] + f.ink[3] / 2 - mid) < 8]
        return a + c * (0.25 if hand and hand[0] > a + c / 2 else 0.75), b + d / 2
    near = [t[0] for t in frame.texts() if t[0].ink[0] > x + w * 0.5 and -8 < t[0].ink[1] + t[0].ink[3] / 2 - mid < h * 2.5 and t[0].ink is not rows[0]]
    if kind == "Choice":
        for one in takes.split("|"):
            at = [t.ink for t in near if words(t.text) == words(one)]
            if words(one) != words(now) and at:
                a, b, c, d = min(at, key=lambda i: abs(i[1] + i[3] / 2 - mid))
                return a + c / 2, b + d / 2
    if kind == "Stepper":
        at = [t.ink for t in near if t.text.strip() in ("-", "\u2212", "\u2013", "+") and abs(t.ink[1] + t.ink[3] / 2 - mid) < 10]
        if at:
            a, b, c, d = at[0]   # minus is drawn first
            return a + c / 2, b + d / 2
    return None


def click_all(r, name, ids, scroll=None):
    """Every control of `ids` ({id: (kind, takes, label)}) on the open page clicked once, read, and put back. `scroll`: the
    page's BlockScroll as a bridge path, for a page longer than the screen."""
    m, left, changed, dead, stuck = r.shared("pages"), dict(ids), [], [], []
    if not left:
        return r.stop("no setting of %s is declared" % name)
    for part in range(SCREENS):
        frame = m.take(r, "%s-%d" % (name.lower().replace(" ", "-"), part + 1))
        for sid, (kind, takes, label) in list(left.items()):
            now = value(r, sid)
            at = target(frame, kind, takes, label, now) if now else None
            if not at:
                continue
            del left[sid]
            back = "setting %s %s" % (sid, "up" if kind == "Stepper" else now)
            r.undo(back)     # a stop before it is put back below
            r.real("click", 0.2, round(at[0]), round(at[1]), "left", 0.06)
            r.g.run("wait 0.4")
            (changed if value(r, sid) != now else dead).append(sid)
            if value(r, sid) != now:
                r.g.run(back, "wait 0.2", errors_ok=True)
            if value(r, sid) != now:
                stuck.append(sid)
            else:
                r._undo.remove((back,))
        if not left or not scroll or r.g.get(e2e.PLUGIN, scroll + ".First") == r.g.get(e2e.PLUGIN, scroll + ".MaxFirst"):
            break
        r.g.run("call %s %s.Step 9" % (e2e.PLUGIN, scroll), "wait 0.4")
    print("changed by a click: %s" % ", ".join(changed), flush=True)
    r.read("%s: controls whose setting changed by a click; those that did not, those not found on the page, those not put back" % name,
           "%d, none, none, none" % len(ids), [len(changed), dead, sorted(left), stuck], lambda v, n=len(ids): v == [n, [], [], []])
