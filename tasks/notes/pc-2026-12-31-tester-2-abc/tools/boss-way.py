"""boss-way.py <log.txt> : each freeze of round 35 step 7, sample by sample: the clock before and after the reading of her place,
her speed between readings, and how far the replay's copy was (level), with the seconds that distance is at her speed."""
import math, re, sys
t = open(sys.argv[1], encoding="utf-8", errors="replace").read()
blocks = re.split(r"\n\[\d\d:\d\d:\d\d\] ", t)
num = r"Recorder\.Elapsed = ([\d.]+)"
ways, copies = [], []
for b in blocks:
    e = [float(v) for v in re.findall(num, b)]
    p = [tuple(float(x) for x in v.split(",")) for v in re.findall(r"Transform\.position = \(([^)]*)\)", b)]
    if len(e) == 20 and len(p) == 10:
        ways.append([(e[2 * i], e[2 * i + 1], p[i]) for i in range(10)])
    if b.startswith("run") and "type Animator all" in b[:200] and "ForestOverlay_Actor" in b:
        c = [tuple(float(x) for x in m.group(1).split(",")) for l in b.splitlines() if "ForestOverlay_Actor" in l and "girl" in l
             for m in [re.search(r"\((-?[\d.]+, -?[\d.]+, -?[\d.]+)\)", l)] if m]
        copies.append(c)
copies = copies[-10 * len(ways):]
d = lambda a, b: math.hypot(a[0] - b[0], a[2] - b[2])
for n, w in enumerate(ways):
    print("boss-%d" % (n + 1))
    for i, (a, z, at) in enumerate(w):
        o = w[i - 1] if i else None
        v = d(at, o[2]) / max(1e-3, (a + z - o[0] - o[1]) / 2) if o else 0
        c = copies[10 * n + i] if 10 * n + i < len(copies) else []
        off = min((d(q, at) for q in c), default=float("nan"))
        print("  %.4f..%.4f (%4.1f ms) at (%.2f, %.2f) %5.1f m/s, copy %.2f m off = %.1f ms" % (a, z, (z - a) * 1000, at[0], at[2], v, off, 1000 * off / v if v > .5 else 0))
# One clock offset for all readings? The copy's place shifted by v * dt; the worst distance left per freeze.
def worst(dt):
    out = []
    for n, w in enumerate(ways):
        m = 0
        for i, (a, z, at) in enumerate(w):
            j, k = max(0, i - 1), min(9, i + 1)
            T = (sum(w[k][:2]) - sum(w[j][:2])) / 2
            v = [(w[k][2][x] - w[j][2][x]) / T for x in (0, 2)]
            c = copies[10 * n + i]
            m = max(m, min((math.hypot(q[0] + v[0] * dt - at[0], q[2] + v[1] * dt - at[2]) for q in c), default=9))
        out.append(round(m, 2))
    return out
print("worst metres per freeze with the copy moved on by a clock offset:")
for ms in (-12, -9, -6, -3, 0, 3, 6, 9, 12):
    print("  %+3d ms" % ms, worst(ms / 1000.0))
