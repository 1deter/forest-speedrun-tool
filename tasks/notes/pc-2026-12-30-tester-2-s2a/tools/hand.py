"""Helpers for the hand pieces (prepended to a piece)."""
import math, re
s = r.shared("side_by_side"); x = r.shared("replays"); f35 = r.shared("35_fights")
ME = "static:TheForest.Utils.LocalPlayer"
def lines(cmd): return g.run(cmd, errors_ok=True)[0].lines
def enemies(m=60, word=""):
    out = []
    for l in lines("type EnemyHealth %g max=100" % m):
        h, at = re.match(r"\s*(#-?\d+)", l), s.PLACE.search(l)
        if h and at and "[inactive]" not in l and word in l.lower(): out.append((h.group(1), tuple(float(v) for v in at.groups()), l.strip()))
    return out
def pos(h): return e2e.parse_vec(g.get(h, "Transform.position"))
def face(h, d=3.0, pitch=8, up=0.2):
    """He stands d metres from it, on the side he is on, looking at it."""
    a, p = pos(h), x.here(r)
    dx, dz = p[0]-a[0], p[2]-a[2]; n = math.hypot(dx, dz) or 1
    dx, dz = dx/n, dz/n
    return ("tp %.2f %.2f %.2f %.0f" % (a[0]+dx*d, a[1]+up, a[2]+dz*d, math.degrees(math.atan2(-dx, -dz)) % 360),) + s.tilt(pitch)
