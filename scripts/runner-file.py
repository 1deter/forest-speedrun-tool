#!/usr/bin/env python3
"""The kept runners (%APPDATA%\\ForestOverlay\\runner.txt) without their tokens (T-2200).

    python scripts/runner-file.py list                          # each website address, and "token set" / "token empty"
    python scripts/runner-file.py remove http://127.0.0.1:8791  # a local test site's line out, every other byte kept
    python scripts/runner-file.py list --folder <folder>        # another copy: the folder that holds the file

The file holds the author's live token, which proves who they are on the
website. It was printed twice into a test session by a look at the address
column (2026-12-24), so this script is the only way testers open it. It
prints the live site's and local addresses and nothing else of a line: no id,
no name, no token, no address it does not know, and no part of a line or of an argument in an error.

Format: Data/KeptRunner.cs - runner|<site url>|<runner id>|<token>|<linked name>.
Exit code 0 = done, 1 = nothing to do or refused, 2 = wrong use.
"""
import os
import re
import stat
import sys

NAME = "runner.txt"
# Strict on purpose: an address is printed, so nothing that could be part of
# a token (an underscore, a user part, a path, a query) counts as one.
ADDRESS = re.compile(r"(?:(https?)://)?([a-z0-9.-]+)(:[0-9]{1,5})?/*", re.I | re.A)
RUNNER_ID = re.compile(r"r-[0-9a-f]{16}", re.A)
LOCAL = ("127.0.0.1", "localhost")
SHOWN = LOCAL + ("forest.deter.cloud",)   # a damaged line can leave a piece of a token where the host was
USAGE = ("usage: runner-file.py list [--folder <folder>]\n"
         "       runner-file.py remove <http://127.0.0.1:port or http://localhost:port> [--folder <folder>]")


class Refused(Exception):
    """Its text is printed: never put a part of the file or of an argument in it."""


def address(text):
    """(scheme or "", host, ":port" or "") in lower case, or None."""
    m = ADDRESS.fullmatch(text.strip())
    return tuple((g or "").lower() for g in m.groups()) if m else None


def shown(addr):
    return "%s://%s%s" % addr


def understand(raw):
    """One line's bytes: None for a blank or a comment, False when it is not
    understood, else (address, token set)."""
    try:
        line = raw.decode("utf-8").rstrip("\r")
    except UnicodeDecodeError:
        return False
    line = line.lstrip("\ufeff")
    if not line.strip() or line.startswith("#"):
        return None
    p = line.split("|")
    if len(p) != 5 or p[0] != "runner" or not RUNNER_ID.fullmatch(p[2]):
        return False
    addr = address(p[1])
    if not addr or not addr[0]:
        return False
    return addr, bool(p[3].strip())


def default_folder():
    root = os.environ.get("APPDATA")
    if not root:
        raise Refused("APPDATA is not set here: name the folder with --folder")
    return os.path.join(root, "ForestOverlay")


def read(folder):
    """The file's bytes, None when there is none."""
    path = os.path.join(folder, NAME)
    # Data/SafeFile: the game stopped in the middle of a write. Its next start tidies up.
    if os.path.exists(path + ".bak") or os.path.exists(path + ".tmp"):
        raise Refused("a half-finished write of the game lies beside the file: start the game once, it tidies that up")
    if not os.path.exists(path):
        return None
    with open(path, "rb") as f:
        return f.read()


def list_lines(data):
    out = []
    for n, raw in enumerate(data.split(b"\n"), 1):
        got = understand(raw)
        if got is False:
            out.append("line %d: not understood" % n)
        elif got:
            where = shown(got[0]) if got[0][1] in SHOWN else "line %d: another address" % n
            out.append("%s  token %s" % (where, "set" if got[1] else "empty"))
    return out


def without(data, wanted):
    """(the bytes without the local address's lines, how many went)."""
    addr = address(wanted)
    if not addr or addr[1] not in LOCAL:
        raise Refused("only a local address can be removed (http://127.0.0.1:port or http://localhost:port)")
    keep, gone = [], set()
    count = 0
    for raw in re.findall(rb"[^\n]*\n|[^\n]+\Z", data):   # \n alone ends a line, as in the game's reader
        got = understand(raw.rstrip(b"\n"))
        if got and got[0][1:] == addr[1:] and addr[0] in ("", got[0][0]):
            gone.add(got[0])
            count += 1
        else:
            keep.append(raw)
    if len(gone) > 1:
        raise Refused("both an http and an https line have that address: name it with http:// or https://")
    return b"".join(keep), count


def write(folder, before, after):
    """The new bytes in one step; the old file stays until they are whole."""
    path = os.path.join(folder, NAME)
    if not os.stat(path).st_mode & stat.S_IWRITE:
        raise Refused("the file is read-only, nothing changed")
    tmp = path + ".tmp"   # the name the game tidies up by itself
    try:
        with open(tmp, "wb") as f:
            f.write(after)
            f.flush()
            os.fsync(f.fileno())
        with open(path, "rb") as f:
            if f.read() != before:
                raise Refused("the game wrote the file at the same moment, nothing changed: try again")
        os.replace(tmp, path)
    finally:
        if os.path.exists(tmp):
            os.remove(tmp)


def run(args, out=print):
    args = list(args)
    folder = None
    if "--folder" in args:
        i = args.index("--folder")
        if i + 1 >= len(args):
            out(USAGE)
            return 2
        folder = args[i + 1]
        del args[i:i + 2]
    if args != ["list"] and not (len(args) == 2 and args[0] == "remove"):
        out(USAGE)
        return 2
    try:
        if folder and not os.path.isdir(folder):
            raise Refused("--folder is no folder here: name the one that holds the file")
        folder = folder or default_folder()
        data = read(folder)
        if args[0] == "list":
            lines = ["no file: no runner is kept"] if data is None else list_lines(data) or ["no runner is kept"]
            for line in lines:
                out(line)
            return 0
        after, count = without(data or b"", args[1])
        if not count:
            out("no line has that address, nothing changed")
            return 1
        write(folder, data, after)
        out("removed %d line%s, the rest is as it was" % (count, "" if count == 1 else "s"))
        return 0
    except Refused as e:
        out("refused: %s" % e)
    except OSError as e:
        out("failed: %s, nothing changed" % type(e).__name__)
    return 1


if __name__ == "__main__":
    try:
        code = run(sys.argv[1:])
    except Exception as e:  # a traceback could carry a line of the file
        print("failed: %s" % type(e).__name__)
        code = 1
    sys.exit(code)
