"""saved.py A B [C D]: what differs between two Zt1.Saved files (A before WATCH, B after ESC).

With C and D (the same pair with the probe off) it leaves out every field that
changed there too: what is left is the probe's own doing."""
import sys


def read(path):
    out = {}
    for line in open(path, encoding="utf-8", errors="replace"):
        p = line.rstrip("\n").split("|")
        if len(p) >= 6:
            out[(p[0], p[1], p[2], p[3], p[4])] = "|".join(p[5:])
    return out


def diff(a, b):
    a, b = read(a), read(b)
    return {k: (a.get(k, "NOT THERE"), b.get(k, "NOT THERE")) for k in sorted(set(a) | set(b)) if a.get(k) != b.get(k)}


def main(argv):
    if len(argv) not in (2, 4):
        print(__doc__)
        return 2
    on = diff(argv[0], argv[1])
    off = {(k[2], k[4]) for k in diff(argv[2], argv[3])} if len(argv) == 4 else set()
    left = {k: v for k, v in on.items() if (k[2], k[4]) not in off}
    print("%d differ, %d of them of a kind that differs without the probe too" % (len(on), len(on) - len(left)))
    for how, title in (("S", "SAVED"), ("P", "SAVED (public, on a stored object)"), ("-", "not saved, or a place / pickup")):
        rows = [(k, v) for k, v in left.items() if k[3] == how]
        print("\n%s: %d" % (title, len(rows)))
        for k, v in rows[:200]:
            print("  %s %s.%s: %s -> %s" % (k[1][-70:], k[2], k[4], v[0], v[1]))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
