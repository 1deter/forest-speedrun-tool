"""T-2640, step 2: is an enemy's move written at the speed it had? For a run's text (unpacked: tools/RunUnpack):

    python tasks/notes/T-2640-rates.py <file.run> [<file.run> ...]

A layer's line (xk) with no fade and the next one of the same state, mostly the one that starts the fade out of it: how far
the move really went between them, over how far the first one's rate says. One line per kind of enemy and Animator.speed
with ten pairs or more, then all together. Right: 1.00 at every speed. The fault: 1 / speed (0.86 at 1.16)."""
import gzip
import statistics
import sys
from collections import defaultdict

SHORTEST = 0.15   # seconds between the two lines: under it the time's three decimals count too much


def pairs(lines):
    kind, speeds, last, found, repeated = {}, defaultdict(list), {}, defaultdict(list), defaultdict(int)
    rows = [l.rstrip("\r\n").split("|") for l in lines if l.startswith("x")]
    for p in rows:   # an enemy's marks stand after its moves: read them first
        if p[0] == "x" and len(p) > 4:
            kind[p[1]] = p[3]
        elif p[0] == "xe" and len(p) > 4 and p[3] == "speed":
            speeds[p[1]].append((float(p[2]), int(p[4]) / 1000))
    for p in rows:
        if p[0] != "xk" or len(p) < 5:
            continue
        who, t, layer = p[1], float(p[2]), p[3]
        was = last.pop((who, layer), None)
        if p[4] == "-" or len(p) < 7:
            continue
        now = {v for at, v in speeds[who] if was and was[0] < at <= t}   # changed in between: not told apart
        before = [v for at, v in speeds[who] if at <= (was[0] if was else t)]
        if was and was[1] == p[4] and not now and before and t - was[0] >= SHORTEST and was[3] > 0:
            key = (kind.get(who, "?"), before[-1])
            found[key].append((float(p[5]) - was[2]) / (t - was[0]) / was[3])
            repeated[key] += len(p) < 10   # no fade in the second line either: written for a drift alone
        if len(p) < 10:
            last[who, layer] = (t, p[4], float(p[5]), float(p[6]))
    return found, repeated


def main():
    for name in sys.argv[1:]:
        with (gzip.open if name.endswith(".gz") else open)(name, "rt", encoding="utf-8") as f:
            found, repeated = pairs(f)
        print(name)
        for (kind, speed), v in sorted(found.items()):
            if len(v) >= 10:
                print("  %-28s speed %.3f: real / written %.2f (1 / speed = %.2f), %d pairs, %d of them only for a drift"
                      % (kind, speed, statistics.median(v), 1 / speed if speed else 0, len(v), repeated[kind, speed]))
        off = [(x, 1 / speed) for (_, speed), v in found.items() if speed and abs(speed - 1) >= 0.05 for x in v]
        if off:
            print("  ALL whose speed is not 1: real / written %.2f, the fault would give %.2f, %d pairs"
                  % (statistics.median(x for x, _ in off), statistics.median(f for _, f in off), len(off)))
        few = sum(len(v) for v in found.values() if len(v) < 10)
        print("  left out: %d pairs of kinds and speeds with fewer than ten" % few)


if __name__ == "__main__":
    main()
