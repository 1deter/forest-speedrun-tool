"""A second copy of The Forest for tests side by side (T-0641; docs/bridge.md *Two games at once*).

    python scripts/game-copy.py make C:\\ForestCopies\\2 --number 2 --slot 4   # copy the game, aim this checkout at it
    python scripts/game-copy.py status                                       # what this checkout drives
    python scripts/game-copy.py use C:\\ForestCopies\\2 --slot 5               # aim this checkout at a copy made before
    python scripts/game-copy.py off                                          # aim this checkout at the install again

Run `make` from a second worktree, never the main checkout: it writes .forest-root there, and from then on
that checkout's bridge tools, e2e suite and deploy.ps1 work on the copy and nothing else.

The author's install is only read. The copy gets the game, BepInEx and the spots, and a plugin config of
its own: the test bridge on, every send off and the website address a dead one (127.0.0.1:1), so nothing
it does reaches the live site. The author's own config is never copied (it holds their site token).
"""
import argparse
import os
import shutil
import subprocess
import sys

import game_root as G

STEAM_APP_ID = "242760"
# Of the game folder: logs, crash folders and BepInEx's generated files are the original's own.
SKIP_TOP = ("bepinex",)
SKIP_FILES = ("output_log.txt", "steam_appid.txt", G.COPY_MARKER)
BEPINEX_PARTS = ("core", "plugins", "patchers")
CONFIG = """[Diagnostics]
TestBridge = true

[Site]
Url = http://127.0.0.1:1
SendRuns = false
AskedToSend = true
SendProblems = false
AskedToSendProblems = true
SendPerformance = false
ToldPerformance = true

[Network]
CheckAtStartup = false
"""


class CopyError(Exception):
    pass


def crash_folder(path):
    return os.path.isfile(os.path.join(path, "crash.dmp"))


def skipped(source):
    """shutil.copytree's ignore: what of the game folder stays behind."""
    def ignore(folder, names):
        top = os.path.normcase(os.path.abspath(folder)) == os.path.normcase(os.path.abspath(source))
        return [n for n in names if n.lower() in SKIP_FILES or
                (top and (n.lower() in SKIP_TOP or crash_folder(os.path.join(folder, n))))]
    return ignore


def size_of(source):
    ignore, total = skipped(source), 0
    for folder, dirs, files in os.walk(source):
        out = set(ignore(folder, dirs + files))
        dirs[:] = [d for d in dirs if d not in out]
        total += sum(os.path.getsize(os.path.join(folder, f)) for f in files if f not in out)
    return total


def worktrees(checkout):
    """Every checkout of this repo, from git."""
    r = subprocess.run(["git", "worktree", "list", "--porcelain"], cwd=checkout, capture_output=True, text=True)
    if r.returncode != 0:
        raise CopyError("git cannot list the worktrees, so another copy could have this number or slot: %s" % r.stderr.strip())
    return [l[len("worktree "):] for l in r.stdout.splitlines() if l.startswith("worktree ")]


def taken_by(checkouts, number, slot):
    """The checkout whose copy already has this number (its lock) or save slot, or None."""
    for c in checkouts:
        root, its_slot = G.read_file(c)
        if root and (G.copy_number(root) == number or its_slot == slot):
            return c
    return None


def inside(path, folder):
    a, b = (os.path.normcase(os.path.realpath(p)) for p in (path, folder))
    return a == b or a.startswith(b.rstrip("\\/") + os.sep)


def make(source, dest, number, slot, checkout=G.ROOT, free=None, checkouts=None):
    """Copies the game and aims `checkout` at the copy. Refuses rather than overwrite anything."""
    if not os.path.isfile(os.path.join(source, "TheForest.exe")):
        raise CopyError("no TheForest.exe in %s" % source)
    if G.copy_number(source):
        raise CopyError("%s is a test copy itself - run `off` first" % source)
    if number < 2:
        raise CopyError("the author's install is game 1: a copy's number starts at 2")
    check_free(number, slot, checkout, checkouts)
    if inside(dest, source) or inside(source, dest):
        raise CopyError("the copy must be outside the game folder %s" % source)
    if os.path.exists(dest):
        raise CopyError("%s exists already - pick another folder; nothing was changed" % dest)
    need = size_of(source)
    parent = os.path.dirname(os.path.abspath(dest))
    os.makedirs(parent, exist_ok=True)
    have = free if free is not None else shutil.disk_usage(parent).free
    if have < need * 1.2:
        raise CopyError("the copy needs %.1f GB, %s has %.1f GB free" % (need / 1e9, parent, have / 1e9))

    shutil.copytree(source, dest, ignore=skipped(source))
    for part in BEPINEX_PARTS:
        src = os.path.join(source, "BepInEx", part)
        if os.path.isdir(src):
            shutil.copytree(src, os.path.join(dest, "BepInEx", part))
    config = os.path.join(dest, "BepInEx", "config")
    os.makedirs(os.path.join(config, "ForestOverlay"), exist_ok=True)
    loader = os.path.join(source, "BepInEx", "config", "BepInEx.cfg")
    if os.path.isfile(loader):
        shutil.copy2(loader, config)
    spots = os.path.join(source, "BepInEx", "config", "ForestOverlay", "segments")
    if os.path.isdir(spots):
        shutil.copytree(spots, os.path.join(config, "ForestOverlay", "segments"))
    write(os.path.join(config, "com.deter.forestoverlay.cfg"), CONFIG)
    # Started outside its Steam library folder, the game learns its app id from this file.
    write(os.path.join(dest, "steam_appid.txt"), STEAM_APP_ID)
    write(os.path.join(dest, G.COPY_MARKER), "%d\nA test copy made by scripts/game-copy.py; safe to delete.\n" % number)
    aim(dest, slot, checkout)
    return need


def check_free(number, slot, checkout, checkouts=None):
    """Refuses the main checkout, slot 1, and a number or slot another checkout's copy has."""
    if os.path.isdir(os.path.join(checkout, ".git")):
        raise CopyError("this is the main checkout, which drives the author's install: run it from a second "
                        "worktree (git worktree add ../forest-game-%d <branch>)" % number)
    if slot == 1:
        raise CopyError("slot 1 is the author's install's: its e2e suite loads and restores it")
    here = os.path.realpath(checkout)
    others = [c for c in (worktrees(checkout) if checkouts is None else checkouts) if os.path.realpath(c) != here]
    other = taken_by(others, number, slot)
    if other:
        raise CopyError("%s already drives a copy with number %d or save slot %d - pick others, or, when "
                        "nobody works there any more, free it:  python \"%s\" off"
                        % (other, number, slot, os.path.join(other, "scripts", "game-copy.py")))


def aim(dest, slot, checkout):
    write(os.path.join(checkout, G.FILE), "%s\nslot=%d\n" % (os.path.abspath(dest), slot))


def use(dest, slot, checkout=G.ROOT, checkouts=None):
    """Aims `checkout` at a copy made before."""
    number = G.copy_number(dest)
    if not number:
        raise CopyError("%s is no test copy (no %s in it)" % (dest, G.COPY_MARKER))
    check_free(number, slot, checkout, checkouts)
    aim(dest, slot, checkout)


def write(path, text):
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write(text)


def status(checkout=G.ROOT):
    root = G.game_root(checkout)
    n = G.copy_number(root)
    return "%s: %s, save slot %d, lock %s" % ("test copy %d" % n if n else "the author's install", root,
                                              G.slot(checkout), G.lock_name(root))


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__.split("\n\n")[0])
    sub = ap.add_subparsers(dest="cmd", required=True)
    m = sub.add_parser("make")
    m.add_argument("dest")
    m.add_argument("--number", type=int, default=2, choices=(2, 3, 4, 5), help="2 to 5: its lock is game-<number>")
    m.add_argument("--slot", type=int, required=True, choices=range(2, 6),
                   help="the save slot its tests load; not one another game uses (1 is the install's)")
    u = sub.add_parser("use")
    u.add_argument("dest")
    u.add_argument("--slot", type=int, required=True, choices=range(2, 6))
    sub.add_parser("status")
    sub.add_parser("off")
    a = ap.parse_args(argv)
    try:
        if a.cmd == "make":
            size = make(G.game_root(), a.dest, a.number, a.slot)
            print("copied %.1f GB" % (size / 1e9))
            print("a `forest` MCP server already running for this checkout still drives the old game: reconnect it")
        elif a.cmd == "use":
            use(a.dest, a.slot)
            print("reconnect a running `forest` MCP server of this checkout")
        elif a.cmd == "off":
            path = os.path.join(G.ROOT, G.FILE)
            if os.path.exists(path):
                os.remove(path)
            print("reconnect a running `forest` MCP server of this checkout")
        print(status())
    except (CopyError, OSError, shutil.Error) as e:
        print("game-copy: %s" % e, file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
