"""The gate of v0.24.528: a dead crow or sparrow kept once though a thing's recorder is told of it (T-2641), and a whole flock
of geese in a run's file and its replay (T-2644). Played by scripts/play-round.py."""
import math
import re
import shutil
import subprocess

import e2e

NAME = "dead birds kept once, the whole flock of geese"
FILES = "both"
WALL, RACK = (654.0, -711.0), (618.0, -711.0)
PROPS, BODIES = "static:ForestOverlay.Game.PropWatch", "static:ForestOverlay.Game.BodyWatch"


def birds_right(told, birds):
    """`told`: {bird: (BodyWatch follows it, PropWatch follows it after it was told of it)}, and a stick's, which it must keep."""
    want = {b: ("True", "False") for b in birds}
    want["stick"] = ("False", "True")
    return bool(birds) and told == want


def lines_right(lines, birds):
    """In the file one `c|` line for each dead bird, no `o|` line of one, and the stick's own."""
    bodies = [l for l in lines if l.startswith("c|")]
    things = [l for l in lines if l.startswith("o|")]
    return bool(birds) and all(sum(b in l for l in bodies) == 1 for b in birds) and not any("_RAGDOLL" in l for l in things) \
        and any("tick" in l for l in things)


def geese_near(places, me, metres=38):
    """How many of them surely stood within the recorder's 40 m."""
    return sum(math.dist(p, me) < metres for p in places)


def answer(r, line):
    """A call's or a read's True or False; the whole line when it is neither."""
    said = "\n".join(r.g.run(line, errors_ok=True)[0].lines)
    m = re.search(r"\b(True|False)\b", said)
    return m.group(1) if m else said[:140]


def me(r, s):
    m = s.PLACE.search("\n".join(r.g.run("get player Transform.position")[0].lines))
    return tuple(float(v) for v in m.groups()) if m else r.stop("his place could not be read")


def file_of(r, x, sid):
    """The lines of the spot's last run, unpacked in the round's own folder."""
    runs = x.files(r).runs(sid)
    if not runs:
        return []
    run = runs[-1]
    kept = r.folder / run.name
    shutil.copy2(run, kept)
    if kept.suffix == ".fpk":
        subprocess.run(["dotnet", "run", "--project", str(e2e.ROOT / "tools" / "RunUnpack"), "--", str(kept)], capture_output=True)
        kept = kept.with_suffix("")
    return kept.read_text(encoding="utf-8-sig", errors="replace").splitlines() if kept.exists() else []


def dead(r):
    """A crow and a sparrow, waked when they are off, killed beside a wall that has just broken. Whether the game's own way
    leads their bodies to the things' recorder is only printed (what a body holds). Then that recorder is told of each body
    by hand, as a break would: it must leave them alone, and still keep a dropped stick."""
    b, s, x, g = r.shared("buildings"), r.shared("side_by_side"), r.shared("replays"), r.g
    b.clean(r)

    def ready(r):
        b.must(r, "Wall", *WALL, back=8)
        f = x.first(r)
        return ["tp %.2f %.2f %.2f 270" % (f.X, f.Y + 0.2, f.Z), "wait 1"]

    def told(root):
        """(BodyWatch follows it, PropWatch does after it was told of it)."""
        body = answer(r, "call %s Follows @%s::Transform" % (BODIES, root))
        g.run("call %s Follow @%s::Transform" % (PROPS, root))
        return body, answer(r, "call %s Follows %s" % (PROPS, root))

    def kill(r, out):
        g.run(*b.look_at(*WALL, back=8))
        birds, at = {}, me(r, s)
        for l in g.run("type lb_Bird 0 all max=100", errors_ok=True)[0].lines:   # the game keeps the ones not flying switched off
            m = re.match(r"\s*(#-?\d+)", l)
            for word in ("crow", "sparrow"):
                if m and word in l.lower() and word not in birds:
                    birds[word] = m.group(1)
        print("birds", birds)
        wake = ["call %s GameObject.SetActive true" % h for h in birds.values()]
        g.run(*wake, "wait 0.3", errors_ok=True)
        out["broke"] = b.smash(r, *WALL)
        kills = []
        for i, h in enumerate(birds.values()):
            kills += ["set %s Transform.position %.2f,%.2f,%.2f" % (h, at[0] - 1 + 2 * i, at[1] + 0.5, at[2] + 4), "call %s lb_Bird.Hit 5" % h]
        g.run(*kills, "wait 0.5", errors_ok=True)
        out["birds"], out["told"] = sorted(birds), {}
        for word in out["birds"]:
            found = [l.strip() for l in g.run("find %s_RAGDOLL 60" % word, errors_ok=True)[0].lines if re.match(r"\s*#-?\d+", l)]
            print("body", word, found[:2])
            for kind in ("PickUp", "Animator"):
                held = [l.strip()[:150] for l in g.run("type %s 60 max=500" % kind, errors_ok=True)[0].lines if "%s_RAGDOLL" % word in l]
                print("  its", kind, held[:2] or "none")
            out["told"][word] = told(found[0].split()[0]) if found else ("no body", "")
        g.run("wait 4")
        s.moment(r, out, "birds")

    def stick(r, out):
        listed = lambda: {l.split()[0] for l in g.run("type PickUp 6 max=200", errors_ok=True)[0].lines if "tick_" in l.lower()}
        had = listed()
        g.run("call %s Inventory.FakeDrop %s null" % (s.ME, s.STICK), "wait 1.5", errors_ok=True)
        new = sorted(listed() - had)
        handle = new[0] if new else None
        root = None
        if handle:
            m = re.search(r"= (#-?\d+)", "\n".join(g.run("get %s Transform.root.gameObject" % handle, errors_ok=True)[0].lines))
            root = m.group(1) if m else handle
        out["told"]["stick"] = told(root) if root else ("no stick", "")
        s.moment(r, out, "stick")
    sid = "e2e-r97-dead"
    out = s.film(r, sid, [(1.5, kill, None), (0, stick, None), (0, ("wait 0.5",), "end")], state={"hands": True, "prepare": ready})
    birds = out.get("birds") or []
    told_ = {k: tuple(v) for k, v in (out.get("told") or {}).items()}
    dead_ = [b for b in birds if told_.get(b, ("no body",))[0] != "no body"]
    r.read("the wall broke, a crow and a sparrow died and left a body (else nothing is shown here)", "True, crow, sparrow", [out.get("broke")] + dead_, lambda v: v == [True, "crow", "sparrow"])
    r.read("a body, and a thing once the things' recorder is told of it", "each bird a body and no thing, the stick a thing and no body",
           told_ or None, lambda v: birds_right(v, birds))
    lines = [l for l in file_of(r, x, sid) if l.startswith(("c|", "o|"))]
    for l in lines:
        print("line", l[:120])
    r.read("the file's lines of bodies and things", "one c| line a bird, no o| line of a bird, the stick's", lines or None, lambda v: lines_right(v, birds))
    mark = s.show(r, sid)
    s.view(r, "FirstPerson")
    s.beside(r, out, [n for n in ("birds", "stick") if n in out["at"]], "one body for each bird, the stick where it lay", crop=None)
    said = r.said(mark)
    r.read("the log: a copy made, and none of a bird as a thrown thing", "copies, no _RAGDOLL among the props",
           re.findall(r"Replay props:[^\r\n]*", said) or None, lambda v: not any("_RAGDOLL" in l for l in v))
    s.over(r, mark)


def flock(r):
    """Beside the flock: as many geese in the run's file as stood near him, and as many copies in the replay."""
    s, x, g = r.shared("side_by_side"), r.shared("replays"), r.g
    place = r.shared("39_water_birds_rides").GEESE

    def stand(r, out):
        g.run("tp %.1f %.1f %.1f 0" % place, "wait 3")
        near = s.nearest(r, "newGooseAi", 100)
        out["near"] = geese_near([p for _, p in near], me(r, s))
        print("geese", len(near), "within 38 m", out["near"])
        for h, p in near[:1]:
            here = me(r, s)
            g.run("tp %.2f %.2f %.2f %.0f" % (here + (math.degrees(math.atan2(p[0] - here[0], p[2] - here[2])) % 360,)), "wait 0.3")
        s.moment(r, out, "flock")
        print("actors followed", g.run("get %s %s._actors.Following" % (e2e.PLUGIN, g.mod("runtimer")), errors_ok=True)[0].lines)
    sid = "e2e-r97-flock"
    out = s.film(r, sid, [(1.5, stand, None), (0, ("wait 2",), "end")], state={"hands": True})
    lines = file_of(r, x, sid)
    kept = sum(l.startswith("x|") and "animal:goose" in l for l in lines)
    near = out.get("near") or 0
    r.read("geese in the run's file, near him %d" % near, "%d or more, and over 8 were near (else NOT shown: play it again)" % near, [near, kept] if lines and near > 8 else None,
           lambda v: v[1] >= v[0])
    mark = s.show(r, sid)
    s.view(r, "FirstPerson")
    if "flock" in out["at"]:
        g.run(*s.stand(r, out["at"]["flock"]["t"]))
        copies = [l for l in g.run("find ForestOverlay_Actor_animal:goose max=100", errors_ok=True)[0].lines if re.match(r"\s*#-?\d+", l)]
        r.read("geese shown in the replay at that moment", "%d or more" % near, [near, len(copies)] if near > 8 else None, lambda v: v[1] >= v[0])
        s.beside(r, out, ["flock"], "as many geese as in the run, each at its place", crop=None)
    starts = re.findall(r"Replay start:[^\r\n]*", r.said(mark))
    print("\n".join(starts))
    s.over(r, mark)


def empty_rack(r):
    """An empty weapon rack nobody touched, broken by the call its last hit makes, no run on: does the game's own code throw."""
    b = r.shared("buildings")
    b.clean(r)
    b.must(r, "WeaponRack", *RACK, back=6)
    r.g.run("wait 1")
    mark = r.mark()
    broke = b.smash(r, *RACK)
    r.g.run("wait 3")
    said = r.said(mark)
    at = said.find("NullReferenceException")
    print("the error and its lines" if at >= 0 else "no error", said[at:at + 700] if at >= 0 else "")
    r.read("the empty rack broke and is gone after 3 s", "True, none left", [broke, len(b.of(r, "BuildingHealth", *RACK, 5))], lambda v: v == [True, 0])
    r.read("errors as it broke (one here is the game's own: with no run on the overlay's two hooks do nothing)", "none",
           re.findall(r"\w+Exception[^\r\n]{0,80}", said), lambda v: v == [])


LEFT = {"T-2644": "what recording the flock costs a frame (T-2644.md 2)",
        "T-0227": "everything but the empty rack: it is the test of the whole tool"}

STEPS = [("1", "a dead crow and sparrow kept once", ["T-2641"], dead, True),
         ("2", "the whole flock of geese", ["T-2644"], flock, False),
         ("3", "an empty weapon rack broken", ["T-0227"], empty_rack, False)]
