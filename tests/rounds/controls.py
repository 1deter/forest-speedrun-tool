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


# --- rows that hold more than one control (SettingKind.Part): each has its own drawing, so each its own place and value ---


def mark(frame, label):
    """The label's own middle: a row that is one click."""
    return target(frame, "Tick", "", label, "")


def word(text, label=None):
    """A text's middle, the only one of the page or, with `label`, the one that ends nearest right of it in its row."""
    def at(frame):
        found = [t[0].ink for t in frame.texts() if words(t[0].text) == words(text)]
        if label:
            row = mark(frame, label)
            found = [i for i in found if row and i[0] > row[0] and abs(i[1] + i[3] / 2 - row[1]) < 12]
        return (found[0][0] + found[0][2] / 2, found[0][1] + found[0][3] / 2) if len(found) == 1 else None
    return at


def end_of(frame, row):
    """Where the row that a point is in ends: the nearest hairline over or under it (a first row has none of its own), as wide
    as every row of its column. A page may have two."""
    lines = [f.ink for f in frame.rows if f.kind == "fill" and f.ink[3] <= 2 and f.ink[2] > 100 and f.ink[0] <= row[0] <= f.ink[0] + f.ink[2] and abs(row[1] - f.ink[1]) < 60]
    own = min(lines, key=lambda i: abs(row[1] - i[1])) if lines else None
    return own[0] + own[2] + 4 if own else 0


def beside(label):
    """The rightmost text of the label's own row: a typed value, a key cap, a cross."""
    def at(frame):
        row = mark(frame, label)
        end = end_of(frame, row) if row else 0
        found = [t[0].ink for t in frame.texts() if row and row[0] < t[0].ink[0] and t[0].ink[0] + t[0].ink[2] <= end and abs(t[0].ink[1] + t[0].ink[3] / 2 - row[1]) < 8]
        last = max(found, key=lambda i: i[0] + i[2]) if found else None
        return (last[0] + last[2] / 2, last[1] + last[3] / 2) if last else None
    return at


def tick_of(label):
    """The box at the row's right end, of a row whose label is not its click."""
    def at(frame):
        row = mark(frame, label)
        found = [f.ink for f in frame.rows if row and f.kind in ("fill", "frame") and f.ink[0] > row[0] and 9 <= f.ink[2] <= 30 and abs(f.ink[2] - f.ink[3]) <= 1.5 and abs(f.ink[1] + f.ink[3] / 2 - row[1]) < 5]
        last = max(found, key=lambda i: i[0]) if found else None
        return (last[0] + last[2] / 2, last[1] + last[3] / 2) if last else None
    return at


def swatch(label, count, pick, under=False):
    """The `pick`th of at least `count` colours in the label's row, or in the first line under it."""
    def at(frame):
        row = mark(frame, label)
        if not row:
            return None
        lines = {}
        for f in frame.rows:
            x, y, w, h = f.ink
            down = y + h / 2 - row[1]
            if f.kind == "fill" and 10 <= w <= 45 and abs(w - h) <= 1.5 and (12 < down < 60 if under else abs(down) < 6 and x > row[0]):
                lines.setdefault(round(y), []).append((x + w / 2, y + h / 2))
        whole = [sorted(v) for y, v in sorted(lines.items()) if len(v) >= count]
        return whole[0][pick] if whole else None
    return at


class Clicks:
    """The controls of such rows clicked one after the other by the real mouse; done() says in one line which did what."""

    def __init__(self, r, name, scroll=None):
        self.r, self.name, self.scroll = r, name, scroll
        self.good, self.dead, self.missing, self.stuck, self.n = [], [], [], [], 0

    def find(self, where):
        m, step = self.r.shared("pages"), lambda n: self.r.g.run("call %s %s.Step %d" % (e2e.PLUGIN, self.scroll, n), "wait 0.4")
        if self.scroll:
            step(-99)
        for part in range(SCREENS if self.scroll else 1):
            if part:
                step(9)
            at = where(m.take(self.r, "%s-row-%d" % (self.name.lower().replace(" ", "-"), self.n)))
            if at:
                return at
        return None

    def row(self, what, read, where, keys=(), back=None, wait=0.5):
        """`read()` must say something else after the click (and the `keys` typed after it, scan codes); `back(old)` puts it back."""
        r, self.n = self.r, self.n + 1
        old, at = read(), self.find(where)
        if not at:
            self.missing.append(what)
            return False
        if len(at) == 4:     # from here to there, the button held
            r.real("drag", 0.3, *[round(v) for v in at])
        else:
            r.real("click", 0.2, round(at[0]), round(at[1]), "left", 0.06)
        for scan in keys:
            r.real("key", 0.15, scan, 0.05)
        r.g.run("wait %g" % wait)
        now = read()
        print("%s: %s -> %s" % (what, old, now), flush=True)
        (self.good if now != old else self.dead).append(what)
        if back and now != old:
            back(old)
            r.g.run("wait 0.3")
            if read() != old:
                self.stuck.append(what)
        return now != old

    def field(self, what, module, path, where, **more):
        """A field of a module, put back to what it was."""
        r = self.r
        get = lambda: r.g.get(e2e.PLUGIN, r.g.mod(module) + "." + path)
        put = "set %s %s.%s %%s" % (e2e.PLUGIN, r.g.mod(module), path)
        plain = lambda v: v.lower() if v in ("True", "False") else e2e.quote(v) if v else '""'
        old = put % plain(get())
        r.undo(old)
        return self.row(what, get, where, back=lambda v: r.g.run(put % plain(v)), **more)

    def done(self):
        self.r.read("%s, rows of several controls: those whose value changed by a click; those that did not, those not found on the page, those not put back" % self.name,
                    "%d, none, none, none" % self.n, [len(self.good), self.dead, self.missing, self.stuck], lambda v, n=self.n: n > 0 and v == [n, [], [], []])
