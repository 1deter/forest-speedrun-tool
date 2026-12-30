"""Round 96's fault looked at without a run or a replay (T-2647): a state captured before a bomb, one after it; a new start, the
later state loaded, then the earlier one. Prints the three trees' own fields and takes a picture in the world. Copy into
tests/rounds/ to play it: play-round.py 99 --main --alone. About 90 seconds."""
import re

import e2e

NAME = "the bombed trees' own fields"
FILES = "both"
A, B = "e2e-r99-a", "e2e-r99-b"
AT = (650, 96, -724)
TREES = {"MappleTreeBig_279": "cut", "PineTreeThin_57": "cut", "PineTreeMoss_173": "cut", "MappleTreeBig_301": "never cut"}
FIELDS = ("enabled", "DontSpawn", "isSpawned", "currentLOD", "nextLod", "wsToken", "lodWasDestroyed", "CurrentLodTransform", "CurrentView", "BillboardId")


def state(r, tag):
    g = r.g
    g.run("tp %d %d %d 270" % AT, "wait 2.5")
    lines = g.run("type CoopTreeId 80 all max=60", errors_ok=True)[0].lines
    for l in lines:
        m = re.match(r"\s*(#-?\d+)\s+Nature_Spawned/(\S+)", l)
        if m and m.group(2) in TREES:
            got = g.run(*["get %s LOD_Trees.%s" % (m.group(1), f) for f in FIELDS], errors_ok=True)
            v = [re.sub(r"^\s*\S+ = ", "", "|".join(b.lines))[:60] if not b.error else "ERR " + str(b.error)[:40] for b in got]
            print("%s, %s (%s): %s" % (tag, m.group(2), TREES[m.group(2)], "; ".join("%s=%s" % p for p in zip(FIELDS, v))))
    r.look(tag, r.shot(re.sub(r"\W+", "-", tag)))


def probe(r):
    g, v = r.g, r.shared("29_used_heard")
    r.shared("replays").calm(r)
    g.run("tp %d %d %d 270" % AT, "wait 1", "capture " + A, "wait 1", timeout=240)
    state(r, "0 before the bomb")
    v.throw_bomb(r, {}, "the bomb", (AT,))
    g.run("tp 650 96 -664 270", "wait 12")
    state(r, "1 after the bomb")
    g.run("capture " + B, "wait 1", timeout=240)
    g.run("restore " + A, "wait 2", timeout=240)
    state(r, "2 same world, the earlier state loaded")
    r.restart_game()
    e2e.load_slot(r.context(), e2e.SLOT)
    r.shared("replays").calm(r)
    g.run("restore " + B, "wait 2", timeout=240)
    state(r, "3 new start, the later state loaded")
    g.run("restore " + A, "wait 2", timeout=240)
    state(r, "4 then the earlier state loaded")
    g.run("tp 250 78 -693 270", "wait 5")   # far off and back: does the game's own refresh bring them
    state(r, "5 gone 400 m away and back")


STEPS = [("1", "the trees' own fields", ["T-2647"], probe, True)]
