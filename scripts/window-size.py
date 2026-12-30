"""The author's saved window size around starts of the game by hand (I-1285; docs/bridge.md).

    python scripts/window-size.py keep   # before the first start, every game closed
    python scripts/window-size.py back   # after the last game closed
    python scripts/window-size.py show   # only reads

The game saves its window size as it closes, for all installs in one place; a test start leaves 1920x1080 there. This reads
and writes the author's own registry, also from inside the Claude app, whose programs see a copy. e2e.py keeps the size by
itself. A size kept and not put back stays in a file in the home folder; `back` works for a day.
"""
import argparse
import sys

import unity_prefs


def main(argv=None, own=None):
    ap = argparse.ArgumentParser(description=__doc__.split("\n\n")[0])
    ap.add_argument("what", choices=("keep", "back", "show"))
    a = ap.parse_args(argv)
    own = own or unity_prefs.OwnWindow()
    if a.what == "show":
        values, old = own.kept()
        print("window size: now %s; kept: %s%s" % (own.words(own.now()), own.words(values) if values else "none", " (over a day old)" if old else ""))
        return 0
    right, line = own.keep() if a.what == "keep" else own.back()
    print("window size: " + line)
    return 0 if right else 1


if __name__ == "__main__":
    sys.exit(main())
