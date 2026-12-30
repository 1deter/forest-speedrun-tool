"""What can be measured on a page of the overlay (T-2553), from the frame Core/TextProbe wrote down (Dev build): text cut
off, over other text or off the screen, edges that nearly line up, and how far each text stands from its place in the
mock (scripts/mock-pages.js). What it can't tell - does the page look right - stays for an eye.

    python scripts/page_measure.py <game.tsv> [<mock.tsv>]
"""
import collections
import re
import sys

Row = collections.namedtuple("Row", "kind field ink clip size wraps clips anchor inputs color alpha text")
NEAR = 2.0          # px at 1080p: as good as in place (T-0880's own limit)
SMALLEST = 11.0     # px, docs/ux.md check 50
OPAQUE = 0.95
SEEN = 0.05         # fainter than this is not on the screen


class Frame:
    def __init__(self, text):
        lines = text.split("\n")
        head = lines[0].split("\t")
        if head[0] != "screen":
            raise ValueError("not a frame of Core/TextProbe")
        self.w, self.h, self.rows, self.errors = float(head[1]), float(head[2]), [], []
        self._texts = None
        for line in lines[1:]:
            v = line.split("\t")
            if v[0] == "error":
                self.errors.append(v[1])
            elif v[0] == "cover":   # the menu fills the screen: the HUD behind it can't be seen
                self.rows = []
            elif len(v) == 20:
                n = [float(x) for x in v[1:14]]
                self.rows.append(Row(v[0], n[0:4], n[4:8], n[8:12], n[12], v[14][0] == "w", v[14][1] == "c", v[14][2], v[14][3:] == "i",
                                     tuple(float(x) for x in v[15:18]), float(v[18]), v[19]))

    def texts(self):
        """What shows: (row, the part of its letters inside its clip that nothing drawn later covers)."""
        if self._texts is None:
            self._texts, over = [], []   # over: the opaque grounds drawn after the row, found from the last row up
            for r in reversed(self.rows):
                if r.kind == "fill" and r.alpha >= OPAQUE and min(r.ink[2:]) > 4:
                    ground = cross(r.ink, r.clip)
                    over += [ground] if ground else []
                elif r.kind in ("text", "field") and r.alpha > SEEN and r.text.strip():
                    last = self._texts[-1][0] if self._texts else None
                    if last and r.color == (0, 0, 0) and last.text == r.text and max(abs(last.ink[0] - r.ink[0]), abs(last.ink[1] - r.ink[1])) < 4:
                        continue   # an outline: the same word in black, drawn before it a pixel off
                    part = cross(r.ink, cross(r.clip, (0, 0, self.w, self.h)))
                    for ground in over + over[::-1]:   # both ways: a stuck band and its ground cover a row between them
                        part = part and less(part, ground)
                    if part:
                        self._texts.append((r, part))
            self._texts.reverse()
        return self._texts


def cross(a, b):
    """The rect both share, None when they only touch."""
    if a is None or b is None:
        return None
    x, y = max(a[0], b[0]), max(a[1], b[1])
    w, h = min(a[0] + a[2], b[0] + b[2]) - x, min(a[1] + a[3], b[1] + b[3]) - y
    return (x, y, w, h) if w > 0 and h > 0 else None


def less(part, ground):
    """The part without what the ground covers of it, when it covers it from side to side; None = all of it."""
    x, y, w, h = part
    if ground[0] > x + 0.5 or ground[0] + ground[2] < x + w - 0.5:
        return part
    top, bottom, end = y, y + h, ground[1] + ground[3]
    if ground[1] >= bottom or end <= top:
        return part
    if ground[1] - top > bottom - end:   # the larger piece left, above it or under it
        bottom = ground[1]
    else:
        top = end
    return (x, top, w, bottom - top) if bottom - top > 0.5 else None


def short(text):
    return text if len(text) < 40 else text[:37] + "..."


def cut(frame):
    """Texts whose letters go past their field where it cuts, past the page's edge at a side, or off the screen."""
    out = []
    for r, part in frame.texts():
        over = 0.0
        if r.clips:   # the style cuts at the field
            over = max(r.ink[2] - r.field[2], r.ink[3] - r.field[3] - r.size / 2)
        sides = max(r.clip[0] - r.ink[0], r.ink[0] + r.ink[2] - r.clip[0] - r.clip[2],
                    -r.ink[0], r.ink[0] + r.ink[2] - frame.w, -r.ink[1], r.ink[1] + r.ink[3] - frame.h)
        if max(over, sides) > 1.5:
            out.append("%s (%.0f px)" % (short(r.text), max(over, sides)))
    return out


def overlaps(frame):
    """Pairs of texts whose letters share ground. A line's height is mostly air, so only its middle half counts."""
    texts, out = frame.texts(), []
    middle = [cross((p[0], r.ink[1] + r.ink[3] / 4, p[2], r.ink[3] / 2), p) for r, p in texts]
    for i, (a, _) in enumerate(texts):
        for j in range(i):
            b = texts[j][0]
            shared = cross(middle[i], middle[j])
            if shared and shared[2] > 2 and shared[3] > 1 and not (a.text == b.text and max(abs(a.ink[0] - b.ink[0]), abs(a.ink[1] - b.ink[1])) < 3):
                out.append("%s / %s" % (short(b.text), short(a.text)))
    return out


def hidden(later, part):
    """Whether one opaque ground drawn after it covers all of the part (a box over the page's own lines)."""
    return any(r.kind == "fill" and r.alpha >= OPAQUE and min(r.ink[2:]) > 4 and cross(part, cross(r.ink, r.clip)) == part for r in later)


def struck(frame):
    """Texts a thin line or a slider's track runs through (a line under a text, or one it stands clear of, is fine)."""
    out = []
    for r, part in frame.texts():
        middle = cross((part[0], r.ink[1] + r.ink[3] * 0.3, part[2], r.ink[3] * 0.4), part)
        for i, f in enumerate(frame.rows):
            if f.kind == "fill" and f.alpha > SEEN and min(f.ink[2], f.ink[3]) <= 4:
                shared = cross(middle, cross(f.ink, f.clip))
                if shared and shared[2] + shared[3] > 3 and not hidden(frame.rows[i + 1:], shared):
                    out.append(short(r.text))
                    break
    return out


def column_lines(frame):
    """The x of each upright hairline at least a fifth of the screen high."""
    return sorted({round(f.ink[0]) for f in frame.rows if f.kind == "fill" and f.alpha > SEEN and f.ink[2] <= 3 and f.ink[3] > frame.h / 5})


# a key's cap, as Data/KeyNames writes it, short forms and pairs too; a lone digit, "-", "+" or "=" is a count or an empty value as well, so none of them is one here without a modifier
MODIFIER = r"(LEFT |RIGHT )?(SHIFT|CTRL|ALT)"
ONE_KEY = (r"((%s ?\+ ?)+[0-9=+-]|(%s ?\+ ?)*(%s|ESC|ENTER|RETURN|TAB|SPACE|BACKSPACE|BKSP|INS(ERT)?|DEL(ETE)?|HOME|END"
           r"|PG ?UP|PG ?DN|PAGE ?(UP|DOWN)|(CAPS|NUM|SCROLL) ?LOCK|PRINT|PAUSE|UP|DOWN|LEFT|RIGHT|F\d{1,2}|LMB|RMB|MMB|(LEFT|RIGHT|MIDDLE) MOUSE|MOUSE( ?\d)?|WHEEL|SCROLL"
           r"|(KEYPAD|NUM) ?([0-9*+./=-]|ENTER)|[A-Z`\[\];:'\",./\\\\#*\u2190-\u2193]))" % ((MODIFIER,) * 3))
KEY = re.compile("^(?!(N/A|#)$)%s( ?/ ?%s)*$" % (ONE_KEY, ONE_KEY), re.I)


def small(frame, hints=None):
    """Texts under SMALLEST; `hints`: True = the names of keys alone, False = all the others. Not the letters of the input
    display: a picture of the keys that scales with the HUD, down to 8 px (T-0862)."""
    rows = {}   # where S, M and L stand on one line they are the sizes to choose from, no keys
    for r, _ in frame.texts():
        rows.setdefault(round(r.ink[1]), set()).add(r.text.strip().upper())
    size = lambda r: r.text.strip().upper() in ("S", "M", "L") and {"S", "M", "L"} <= rows[round(r.ink[1])]
    return sorted({"%s (%.1f px)" % (short(r.text), r.size) for r, _ in frame.texts()
                   if r.size < SMALLEST - 0.05 and not r.inputs and (hints is None or hints == bool(KEY.match(r.text.strip()) and not size(r)))})


def crooked(frame):
    """Left edges that nearly line up: a text 1 to 4 px beside an edge that three or more others share."""
    lefts = collections.Counter(round(r.ink[0]) for r, _ in frame.texts() if r.anchor == "l")
    out = []
    for r, _ in frame.texts():
        x = round(r.ink[0])
        if r.anchor != "l" or lefts[x] > 2:
            continue
        for at, n in lefts.items():
            if n >= 3 and 1 <= abs(at - x) <= 4:
                out.append("%s (%+d px of %d others)" % (short(r.text), x - at, n))
                break
    return out


def words(text):
    return re.sub(r"\s+", " ", text.replace("\\n", " ")).strip().upper()


def against(frame, mock):
    """Each text of the mock that the page has too: (text, px across, px down, letters' size less the mock's). Then the
    texts only the mock has, and those only the page has. Across = by the edge that is nearer (right-aligned values
    of another length keep their right edge); down = by the middle of the line."""
    k = frame.h / mock.h
    left, same, only = list(frame.texts()), [], []
    for r, _ in mock.texts():
        at = [v * k for v in r.ink]
        found = [t for t in left if words(t[0].text) == words(r.text)]
        if not found:
            only.append(r.text)
            continue

        def far(t):
            ink = t[0].ink
            across = min((ink[0] - at[0], ink[0] + ink[2] - at[0] - at[2]), key=abs)
            return across, ink[1] + ink[3] / 2 - at[1] - at[3] / 2
        best = min(found, key=lambda t: sum(abs(v) for v in far(t)))
        left.remove(best)
        across, down = far(best)
        same.append((r.text, round(across, 1), round(down, 1), round(best[0].size - r.size * k, 1)))
    return same, only, [t[0].text for t in left]


def off(same):
    """The texts out of place, those that are off together (a whole column moved) as one entry."""
    groups = collections.OrderedDict()
    for text, x, y, _ in same:
        if abs(x) > NEAR or abs(y) > NEAR:
            groups.setdefault((round(x), round(y)), []).append(text)
    return ["%+d across, %+d down: %s" % (x, y, ", ".join(short(t) for t in texts[:4]) + (" and %d more" % (len(texts) - 4) if len(texts) > 4 else ""))
            for (x, y), texts in groups.items()]


def report(frame, mock=None):
    out = ["%d texts at %dx%d" % (len(frame.texts()), frame.w, frame.h)] + ["ERROR " + e for e in frame.errors]
    for name, found in (("cut", cut(frame)), ("over each other", overlaps(frame)), ("a line through it", struck(frame)), ("under %g px" % SMALLEST, small(frame)), ("nearly in line", crooked(frame))):
        out += ["", "%s: %d" % (name, len(found))] + ["  " + f for f in found]
    if mock:
        same, only, new = against(frame, mock)
        out += ["", "beside the mock: %d texts in both" % len(same)] + ["  off  " + o for o in off(same)]
        out += ["  size %+.1f px  %s" % (s, short(t)) for t, _, _, s in same if abs(s) > 1]
        out += ["  only in the mock: " + short(t) for t in only] + ["  only on the page: " + short(t) for t in new]
    return "\n".join(out)


def read(path):
    with open(path, encoding="utf-8") as f:
        return Frame(f.read())


if __name__ == "__main__":
    print(report(*[read(p) for p in sys.argv[1:3]]))
