"""The second gate of v0.24.524, step C: birds and geese in the picture of the run and of its replay. Each act looks for the
nearest animal of its kind, stands some metres off and looks at it, then takes the picture. Played by scripts/play-round.py."""
import math
import re

NAME = "birds and geese, looked at"
FILES = "both"
SID = "e2e-r98-seen"
CAM = "get static:TheForest.Utils.LocalPlayer MainCam.transform.position"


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
    if names:
        s.beside(r, out, names, "birds and geese where they were in the run", crop=None)
    r.read("the log about copies", "none said not shown", re.findall(r"Replay actors: \d+ copy[^\r\n]*", r.said(mark)), lambda v: v != [] and "Not shown" not in v[-1])
    s.over(r, mark)


STEPS = [("1", "birds and geese looked at", ["T-2630"], seen, False)]
