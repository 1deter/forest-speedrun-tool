"""Trees a bomb fells in a run, and whether they stand again (I-1619): after a load of the run's start, in WATCH, and both after
a new start, where a state captured after the blast is loaded in between, as round 7 does. A look for the cause, and later the
gate of its mend. Played by scripts/play-round.py, about 5 minutes."""
import re

import e2e

NAME = "trees a bomb fells stand again"
FILES = "both"
SID, LATER = "e2e-r96-bombed", "e2e-r96-later"
FAR = ((650, 96, -724), (650, 96, -664))   # the bomb from the first, thrown west: trees 22 to 36 m on; no tree within 40 m of the second
SAVES = "MassDestructionSaveManager"


def compare(before, now):
    """Of the trees that stood before: {"cut": [...], "gone": [...]}. Gone: the tree's own object is not there any more."""
    stood = [t for t, on in before.items() if on]
    return {"cut": sorted(t for t in stood if t in now and not now[t]), "gone": sorted(t for t in stood if t not in now)}


def trees(r, tag):
    """{tree: does it stand} within 80 m of the rounds' flat place."""
    s, g, f = r.shared("side_by_side"), r.g, r.shared("replays").first(r)
    g.run("tp %.2f %.2f %.2f 270" % (f.X, f.Y + 0.2, f.Z), "wait 2")
    found = []
    for l in g.run("type CoopTreeId 80 all max=600", errors_ok=True)[0].lines:
        m, at = re.match(r"\s*(#-?\d+)\s+(\S+)", l), s.PLACE.search(l)
        if m and at and "Nature_Spawned" in l:
            found.append((m.group(1), "%s@%s" % (m.group(2).split("/")[-1], ",".join("%.0f" % float(v) for v in at.groups()))))
    out = {}
    for i in range(0, len(found), 50):
        part = found[i:i + 50]
        for (h, name), b in zip(part, g.run(*["get %s LOD_Trees.enabled" % h for h, _ in part], errors_ok=True)):
            v = re.search(r"= (True|False)", "\n".join(b.lines))
            if v:
                out[name] = v.group(1) == "True"
    m = re.search(r"#-?\d+", "\n".join(g.run("type %s 0 all max=1" % SAVES, errors_ok=True)[0].lines))
    ids, n = [], 0
    if m:
        n = re.search(r"= (\d+)", "\n".join(g.run("get %s %s.CutDownTreeIds.Length" % (m.group(0), SAVES), errors_ok=True)[0].lines))   # no list yet: an error
        n = int(n.group(1)) if n else 0
        if n:
            ids = [(re.findall(r"= (-?\d+)", "\n".join(b.lines)) or ["?"])[0] for b in g.run(*["get %s %s.CutDownTreeIds[%d]" % (m.group(0), SAVES, i) for i in range(min(n, 300))], errors_ok=True)]
    print("%s: %d trees, %d down; the save's list %d: %s" % (tag, len(out), sum(not v for v in out.values()), n, " ".join(ids)))
    return out


def views(r, tag):
    """What the game shows of the first bomb's trees now: their own fields, and the view with its renderers (T-2647)."""
    g = r.g
    for l in g.run("type CoopTreeId 80 all max=60", errors_ok=True)[0].lines:
        m = re.match(r"\s*(#-?\d+)\s+Nature_Spawned/(MappleTreeBig_279|PineTreeMoss_173|PineTreeThin_57|MappleTreeBig_301)\b", l)
        if not m:
            continue
        got = ["|".join(b.lines).strip() for b in g.run(*["get %s LOD_Trees.%s" % (m.group(1), f) for f in ("enabled", "DontSpawn", "isSpawned", "currentLOD", "nextLod", "CurrentLodTransform")], errors_ok=True)]
        print("VIEW %s, %s: %s" % (tag, m.group(2), "; ".join(re.sub(r"LOD_Trees\.|\s+\(\w+\)", "", x) for x in got)))
        v = re.search(r"= (#-?\d+)", got[-1])
        if v:
            print("VIEW %s, %s, inspect:\n    %s" % (tag, m.group(2), "\n    ".join(g.run("inspect %s 3" % v.group(1), errors_ok=True)[0].lines[:40])))


def loaded(r, sid, tag):
    """The spot's start loaded, and what of the log tells of trees."""
    f, mark = r.shared("replays").first(r), r.mark()
    r.g.run("release all", "tab close", "select " + sid, "restart " + sid, timeout=300)
    r.until("the start of " + sid, lambda: f.holding(r.g), 60)
    r.g.run("wait 1", "axis Vertical 1 0.3", "wait 0.5")
    print("%s, the log: %s" % (tag, [l.strip()[-300:] for l in r.said(mark).splitlines() if "tree" in l.lower()] or "no word of trees"))
    return trees(r, tag)


def watched(r, out, tag):
    """WATCH: its log's own count of the changed things found, and the picture before the blast."""
    s = r.shared("side_by_side")
    mark = s.show(r, SID)
    s.view(r, "FirstPerson")
    lines = re.findall(r"Replay world: the run changed[^\r\n]*", r.said(mark))
    print(tag, "\n".join(lines) or "no `Replay world` line")
    m = re.search(r"(\d+) tree\(s\); (\d+) found here now", lines[-1]) if lines else None
    # it names eight missing things at the most; a tree that is there may still be down: the picture and trees() tell that
    r.read("%s: a tree of the run whose object is not there (by the log's `Not here yet`)" % tag, "none", re.findall(r"tree -?\d+ at |and \d+ more", lines[-1]) if m else None, lambda v: v == [])
    views(r, tag + ", the replay's start")
    s.beside(r, out, ["before"], "%s: every tree of the run before the blast stands in the replay" % tag, crop=None, tag=tag.replace(" ", "-"))
    views(r, tag + ", the replay before the blast")
    s.over(r, mark)
    r.g.run("wait 1")
    views(r, tag + ", the replay left")


def bombed(r):
    s, x, g, v = r.shared("side_by_side"), r.shared("replays"), r.g, r.shared("29_used_heard")
    x.calm(r)
    kept = {}

    def look(r, out):
        kept["before"] = trees(r, "before the bomb")
        g.run("tp %.2f %.2f %.2f 270" % FAR[0], "wait 1")
        s.moment(r, out, "before")

    def bomb(name, tag):
        def go(r, out):
            v.throw_bomb(r, out, name, FAR[:1])
            g.run("tp %.2f %.2f %.2f 270" % FAR[1], "wait 14")   # out of the blast; the trunks have come to rest
            kept[tag] = trees(r, tag)
        return go
    out = s.film(r, SID, [(1.5, look, None), (0, bomb("bomb 1", "one bomb"), None), (0, bomb("bomb 2", "two bombs"), None), (0, ("wait 0.5",), "end")], state={"hands": True})
    if "two bombs" not in kept:
        r.stop("this run was made in an earlier step: play this step by itself")
    before = kept["before"]
    for tag in ("one bomb", "two bombs"):
        print(tag, compare(before, kept[tag]))
    fell = compare(before, kept["two bombs"])
    if not fell["cut"] and not fell["gone"]:
        r.stop("the bombs felled no tree: play it again")
    r.shared("05_clock_start").make_state(r, LATER, (x.first(r).X, x.first(r).Y, x.first(r).Z))   # captured with them down
    down = lambda now: [sorted(set(a)) for a in compare(before, now).values()]
    r.read("the run's start loaded in the same world: trees still down, trees whose object is gone", "none, none", down(loaded(r, SID, "same world")), lambda v: v == [[], []])
    watched(r, out, "same world")
    r.restart_game()
    e2e.load_slot(r.context(), e2e.SLOT)
    x.calm(r)
    r.read("a new start, nothing loaded over it", "none, none", down(trees(r, "new start")), lambda v: v == [[], []])
    watched(r, out, "new start")
    print("the state captured after the blast:", compare(before, loaded(r, LATER, "the later state")))
    r.read("the run's start loaded after it", "none, none", down(loaded(r, SID, "after the later state")), lambda v: v == [[], []])
    r.g.run("tp %.2f %.2f %.2f 270" % FAR[0], "wait 2")
    views(r, "after the later state, the world")
    r.look("the world itself after it, no replay: the same trees stand", r.shot("world-after-later"))
    watched(r, out, "after the later state")


STEPS = [("1", "two bombs among trees", ["T-2647"], bombed, True)]
