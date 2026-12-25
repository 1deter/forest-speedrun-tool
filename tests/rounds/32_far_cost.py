"""Round 32 of the test plan (final-test-plan.md): what a far replay costs. Played by scripts/play-round.py, step 2 with
--alone. T-2010.md 2 to 7 have passed; here is step 8, and WATCH's longest frame, eight times (T-2154)."""
import re

NAME = "far from the watcher: what it costs"
FILES = "both"

FAR = "e2e-r32-far"
LIMIT = 300        # ms: the longest frame at WATCH (tasks/notes/final-test-plan.md)
CAUSES = re.compile(r"GC|collection|Savestate|Quick load|load:|Slow |slow frame|took [\d.]+ m?s", re.I)


def lib(r):
    return r.shared("replays")


def side(r):
    return r.shared("side_by_side")


def eight(r):
    s, x, g = side(r), lib(r), r.g
    f31 = r.shared("31_far_things")
    s.film(r, FAR, f31.STOPS)
    times, over = [], []
    for i in range(8):
        mark = r.mark()
        g.run("wait 3", s.SPIKES)
        x.watch(r, FAR)
        g.run("wait 1.5")
        took = f31.longest(r)
        if took is None:
            return r.stop("the frame timer said nothing at WATCH %d" % (i + 1))
        said = r.said(mark)
        named = [l.split("]", 1)[-1].strip()[:150] for l in said.splitlines() if CAUSES.search(l)]
        print("WATCH %d: longest frame %.0f ms; %s" % (i + 1, took, named))
        times.append(round(took))
        if took >= LIMIT:
            over.append(i + 1)
        x.leave(r)
        g.run("wait 3")
    r.read("the longest frame at WATCH, eight times, ms", "each under %d" % LIMIT, times, lambda v: len(v) == 8 and max(v) < LIMIT)
    if over:
        r.by_hand("WATCH %s took %d ms or more: log.txt of this step says beside each what the game's log told in that moment; name the cause or say that none is known" % (", ".join(map(str, over)), LIMIT))


def switched_off(r):
    """T-2010.md 8: with ReplayFarViews off, and the watcher in a cave while the run is outside."""
    s, g = side(r), r.g
    out = s.film(r, FAR, r.shared("31_far_things").STOPS)
    d = r.shared("14_cave_doors")

    def shown(tag):
        mark = s.show(r, FAR)
        s.view(r, "FirstPerson")
        shots = []
        for name in ("180-m", "830-m"):
            g.run(*s.stand(r, out["at"][name]["t"]))
            g.run("wait 2")
            shots += ["run-" + name, r.shot("%s-%s" % (tag, name))]
        s.over(r, mark)
        return shots
    r.set("practicerun", "_farViewsCfg.Value", "false")
    r.look("ReplayFarViews off: the far places without their near plants, no hole in the ground, no error", *shown("off"))
    r.set("practicerun", "_farViewsCfg.Value", "true")
    d.walk_in(r)
    d.through(r)
    r.look("the watcher in a cave, the run outside: daylight, trees and plants as in the run", *shown("from-cave"))
    r.read("after it: is he in the cave still", "True", d.in_cave(r), lambda v: v is True)


STEPS = [
    ("1", "the switch off; from inside a cave", ["T-2010"], switched_off, False),
    ("2", "WATCH's longest frame, eight times", ["T-2154"], eight, True),
]
LEFT = {"T-2010": "8 the other way round (he outside, the run in a cave): round 40's steps 3 and 3w show it"}
