"""The second gate of v0.24.524, step C: birds and geese in the picture of the run and of its replay. Each act looks for the
nearest animal of its kind, stands some metres off and looks at it, then takes the picture. Played by scripts/play-round.py."""
import math
import re

NAME = "birds and geese, looked at"
FILES = "both"
SID = "e2e-r98-seen"
CAM = "get static:TheForest.Utils.LocalPlayer MainCam.transform.position"


NIGHT = {"NightTimeSfx": "True", "DayTimeSfx": "False"}


def sounds_right(own, before, inside, after):
    """The watcher's own sounds before and after, the night's in the replay of a night run."""
    want = NIGHT if own >= 90 else {"NightTimeSfx": "False", "DayTimeSfx": "True"}
    return before == want and inside == NIGHT and after == want


def clock_right(own, before, after):
    """The watcher's own clock went on from where it stood; a night's runs twice as fast (2.6 in 10 s against 1.3 by day)."""
    before, after = float(before), float(after)
    return abs(before - own) < 3 and 0 <= after - before < (6 if own >= 90 else 3)


def s39(r):
    return r.shared("39_water_birds_rides")


def at(kind, word, off):
    """The nearest of them, looked at from `off` metres; tried again as it flies off."""
    def act(r, out, names):
        s = s39(r).side(r)
        for name in names:
            for go in range(6):
                near = s.nearest(r, kind, 250, word)
                if not near:
                    r.g.run("wait 1.5")
                    continue
                h, p = near[0]
                here = "\n".join(r.g.run("get player Transform.position")[0].lines)
                m = s.PLACE.search(here)
                x, y, z = (float(v) for v in m.groups())
                dx, dz = p[0] - x, p[2] - z
                far = math.hypot(dx, dz) or 1.0
                yaw = math.degrees(math.atan2(dx, dz)) % 360
                stand = (p[0] - dx / far * off, p[1] + 0.8, p[2] - dz / far * off)
                r.g.run("tp %.2f %.2f %.2f %.0f" % (stand[0], stand[1], stand[2], yaw), *s.tilt(8), "wait 0.3")
                now = "\n".join(r.g.run("get %s Transform.position" % h, errors_ok=True)[0].lines)
                print("aimed", name, h, "was", p, "is", now, "from", stand)
                s.moment(r, out, name)
                break
    return act


def seen(r):
    b = s39(r)
    s = b.side(r)

    def birds(r, out):
        r.g.run("tp 640 95.1 -660 0", "wait 6")
        at("lb_Bird", "", 3)(r, out, ["bird-1", "bird-2", "bird-3"])

    def geese(r, out):
        r.g.run("tp %.1f %.1f %.1f 0" % b.GEESE, "wait 6")
        at("newGooseAi", "", 5)(r, out, ["goose-1", "goose-2", "goose-3"])
    out = s.film(r, SID, [(1.5, birds, None), (0, geese, None), (0, ("wait 0.5",), "end")], state={"hands": True})
    r.read("the run's record, actors", "1 or more", s.recorded(out, "actors")[:1], lambda v: v != [] and v[0] >= 1)
    mark = s.show(r, SID)
    s.view(r, "FirstPerson")
    names = [n for n in sorted(out["at"], key=lambda n: out["at"][n]["t"]) if n != "end"]
    for kind in ("bird", "goose"):   # none found: NOT READ, not a pass
        r.read("pictures taken with a %s looked at" % kind, "3", len([n for n in names if n.startswith(kind)]) or None, lambda v: v == 3)
    if names:
        s.beside(r, out, names, "birds and geese where they were in the run", crop=None)
    r.read("the log about copies", "none said not shown", re.findall(r"Replay actors: \d+ copy[^\r\n]*", r.said(mark)), lambda v: v != [] and "Not shown" not in v[-1])
    s.over(r, mark)


def sky(r):
    """What lights and sounds now: the clock, the moon's strength, how much of the picture is lit, the night's and the day's sounds."""
    s = s39(r).side(r)
    a = [r.g.get(s.ATMOSPHERE, "Instance." + n) for n in ("TimeOfDay", "MoonLightIntensity")]
    said = {}
    for n in ("NightTimeSfx", "DayTimeSfx"):
        l = "\n".join(r.g.run("get static:TheForest.Utils.Scene Clock.%s.activeSelf" % n, errors_ok=True)[0].lines)
        m = re.search(r"= (True|False)", l)
        said[n] = m.group(1) if m else l[:90]
    turn = "\n".join(r.g.run("get static:TheForest.Utils.Scene Atmosphere.Moon.transform.rotation", errors_ok=True)[0].lines)[:140]
    return {"time": a[0], "moon": a[1], "sounds": said, "turn": turn}


def night(r):
    """A night run watched by day, then by night: the watcher's own sky, light and sounds after it as before it."""
    s = s39(r).side(r)
    s.film(r, "e2e-r98-night", [(1.5, None, "night"), (4, ("axis Vertical 1 0.5", "wait 1"), "night-on")], state={"hands": True}, day=95)
    for own in (30, 110):   # the run's night is 95: a clock left at the replay's shows at 110
        r.g.run("set %s Instance.TimeOfDay %d" % (s.ATMOSPHERE, own), "wait 3")
        before = sky(r)
        r.shot("own%d-before" % own)
        mark = s.show(r, "e2e-r98-night")
        r.g.run("wait 1")
        inside = sky(r)
        r.shot("own%d-replay" % own)
        s.over(r, mark)
        r.g.run("wait 3")
        after = sky(r)
        r.shot("own%d-after" % own)
        print("sky, own time %d:\n before %s\n replay %s\n after  %s" % (own, before, inside, after))
        r.read("own time %d: night's and day's sounds before, in the replay, after" % own, "the night's in the replay, the own ones before and after",
               [before["sounds"], inside["sounds"], after["sounds"]], lambda v: sounds_right(own, *v))
        r.read("own time %d: the clock before and after" % own, "near %d, then within %d" % (own, 6 if own >= 90 else 3),
               [before["time"], after["time"]], lambda v: clock_right(own, *v))
        r.look("own time %d: before, in the night's replay, after" % own, "own%d-before" % own, "own%d-replay" % own, "own%d-after" % own)


STEPS = [("2", "a night run, the watcher's own day and night after it", ["T-2630"], night, False),
         ("1", "birds and geese looked at", ["T-2630"], seen, False)]
