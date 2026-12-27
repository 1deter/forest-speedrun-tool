"""T-2614.md step 3: WATCH's longest frames for a spot without a start state and for a run in which the bag was opened, each twice. play-round.py 98 --alone"""
import re

NAME = "WATCH's longest frames"
FILES = "both"
START = "slot"
BARE, BAG = "e2e-r98-bare", "e2e-r98-bag"


def twice(r, sid, what):
    x, s, g = r.shared("replays"), r.shared("side_by_side"), r.g
    for n in (1, 2):
        g.run("wait 1", s.SPIKES)
        at = r.mark()
        x.watch(r, sid)
        shot = r.shot("%s-%d" % (sid[8:], n))
        g.run("wait 2.5")
        top = s.longest(r)
        lines = [y.split("]", 1)[-1].strip() for y in r.said(at).splitlines() if "Replay start:" in y]
        print("%s, WATCH %d: Spikes %s; %s" % (what, n, top, "; ".join(lines) or "no 'Replay start:' line"))
        first = re.search(r"ms: (\d+) ms", lines[0]) if lines else None
        r.read("%s, WATCH %d: Spikes' longest frame and the line's, ms; the lines" % (what, n), "one line, the same to 1 ms (none if under 50)", [top, first and int(first.group(1)), len(lines)],
               lambda v: (v[2] == 1 and v[0] is not None and abs(v[0] - v[1]) <= 1) or (v[2] == 0 and v[0] is not None and v[0] < 50))
        r.look("%s, WATCH %d: the replay runs" % (what, n), shot)
        x.leave(r)
        r.look("%s, after it: his own game" % what, r.shot("%s-%d-after" % (sid[8:], n)))
        g.run("wait 2")


def bare(r):
    r.shared("replays").run_of(r, BARE, state=False)
    twice(r, BARE, "a spot without a start state")


def bag(r):
    b, s = r.shared("28_screen_menus"), r.shared("side_by_side")
    s.film(r, BAG, [(1.5, b.bag_open, "open"), (4, b.bag_shut, "shut")], state={"hands": True, "prepare": b.packed})
    r.look("the bag open in the run", "open")
    twice(r, BAG, "a run with the bag opened")


STEPS = [("a", "a spot without a start state", ["T-2614"], bare, True), ("b", "a run with the bag opened", ["T-2614"], bag, True)]
LEFT = {}
