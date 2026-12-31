"""The game's save folder kept before a hand-made test and put back after it (docs/bridge.md *The save folder*).

    python scripts/keep-saves.py keep C:\\ForestCopies\\t120\\saves-start   # every game closed; the folder must not exist yet
    python scripts/keep-saves.py back C:\\ForestCopies\\t120\\saves-start   # after the last game closed
    python scripts/keep-saves.py nested [--kept <a folder of keep> ...]     # only reads: is TheForest\\TheForest only a copy?

`cp -rp <saves> <to>` puts the folder INSIDE <to> when <to> is already there. Written back, such a backup left the save folder
in itself on 30 December 2026. `keep` takes only a new folder and leaves a nested copy out, `back` takes only what `keep` wrote
and touches no nested copy, and nothing is lost: what the test changed or added goes into the kept folder first. A link in the
save folder, or a part of it that can't be read, is refused: nobody could say then what was kept.
"""
import argparse
import hashlib
import json
import os
import shutil
import sys
import time
from pathlib import Path

SAVES = Path(os.environ.get("USERPROFILE", "")) / "AppData" / "LocalLow" / "SKS" / "TheForest"
LIST, FILES = "keep-saves.json", "saves"


class Refused(Exception):
    pass


def digest(path):
    return hashlib.sha1(path.read_bytes()).hexdigest()


def linked(path):
    """A symbolic link or a Windows junction."""
    s = os.lstat(str(path))
    return os.path.islink(str(path)) or bool(getattr(s, "st_file_attributes", 0) & 0x400)


def walk(folder):
    """os.walk that passes nothing over: what can't be read, and any link, is an error."""
    def stop(e):
        raise e
    for top, dirs, names in os.walk(str(folder), onerror=stop):
        for n in dirs + names:
            if linked(Path(top) / n):
                raise Refused("%s is a link: this script does not follow it, do it by hand" % (Path(top) / n))
        yield top, dirs, names


def files(folder, name):
    """{relative path: file} of a save folder, without a folder of its own name inside it."""
    found = {}
    for top, dirs, names in walk(folder):
        dirs[:] = [d for d in dirs if d.lower() != name.lower()]
        for n in names:
            p = Path(top) / n
            found[p.relative_to(folder).as_posix()] = p
    return found


def nests(folder, name):
    """Every folder of that name inside it."""
    return sorted(Path(top) / d for top, dirs, _ in walk(folder) for d in dirs if d.lower() == name.lower())


def keep(saves, to):
    saves, to = Path(saves).resolve(), Path(to).resolve()
    if not saves.is_dir():
        raise Refused("no save folder at %s" % saves)
    if to.exists():
        raise Refused("%s is already there; name a new folder, so that nothing is kept inside an older backup" % to)
    if saves == to or saves in to.parents:
        raise Refused("%s is inside the save folder" % to)
    was, inner = files(saves, saves.name), nests(saves, saves.name)
    if not was:
        raise Refused("%s holds no files" % saves)
    # The list is written last: a keep that broke off has none, and `back` refuses it.
    for rel, p in was.items():
        q = to / FILES / rel
        q.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(str(p), str(q))
    sums = {rel: digest(p) for rel, p in was.items()}
    wrong = [rel for rel in was if digest(to / FILES / rel) != sums[rel]]
    if wrong:
        raise Refused("changed while they were copied (is a game open?): %s" % ", ".join(wrong[:5]))
    (to / LIST).write_text(json.dumps({"saves": str(saves), "files": sums}, indent=1, sort_keys=True), encoding="utf-8")
    out = ["kept: %d files in %s" % (len(was), to)]
    return out + ["left out, not touched: %s" % n for n in inner]


def read_kept(kept):
    kept = Path(kept).resolve()
    try:
        data = json.loads((kept / LIST).read_text(encoding="utf-8"))
    except (OSError, ValueError):
        raise Refused("%s was not written by `keep` (or that broke off): no whole %s" % (kept, LIST))
    for rel, want in data["files"].items():
        p = kept / FILES / rel
        if not p.is_file() or digest(p) != want:
            raise Refused("the kept %s is gone or not as it was kept; nothing was put back" % rel)
    return kept, data


def back(saves, kept):
    saves = Path(saves).resolve()
    kept, data = read_kept(kept)
    if Path(data["saves"]) != saves:
        raise Refused("kept from %s, not from %s" % (data["saves"], saves))
    saves.mkdir(parents=True, exist_ok=True)      # gone altogether: all of it comes back
    want, now, inner = data["files"], files(saves, saves.name), nests(saves, saves.name)
    new = sorted(set(now) - set(want))
    changed = [rel for rel in sorted(want) if rel not in now or digest(now[rel]) != want[rel]]
    stamp, n = time.strftime("before-back-%Y%m%d-%H%M%S"), 1
    aside = kept / stamp
    while aside.exists():
        n += 1
        aside = kept / ("%s-%d" % (stamp, n))
    later = new + [rel for rel in changed if rel in now]
    for rel in later:           # all of it is copied and compared before the first file of the save folder is written
        q = aside / rel
        q.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(str(now[rel]), str(q))
        if digest(q) != digest(now[rel]):
            raise Refused("%s changed while it was copied (is a game open?); nothing was put back" % rel)
    for rel in new:
        now[rel].unlink()
        d = now[rel].parent
        while d != saves and not any(d.iterdir()):
            d.rmdir()
            d = d.parent
    for rel in changed:
        q = saves / rel
        if q.is_dir():
            q.rmdir()           # only an empty one goes, else an error
        q.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(str(kept / FILES / rel), str(q))
    now = files(saves, saves.name)
    if {rel: digest(p) for rel, p in now.items()} != want:
        raise Refused("put back, but the save folder is still not as it was kept: %s stays" % kept)
    out = ["put back: %d of %d files had changed; the save folder is as it was kept" % (len(changed), len(want))]
    out += ["files as they were before a `back`: %s" % p for p in sorted(kept.glob("before-back-*"))]
    return out + ["not touched: %s" % n for n in inner]


def nested(saves, kept=()):
    """(lines, proved): each file in the inner folder against the same path in the save folder and in what `keep` kept."""
    saves = Path(saves).resolve()
    outer, others = files(saves, saves.name), []
    for k in kept:
        k, data = read_kept(k)
        others.append(data["files"])
    found = nests(saves, saves.name)
    if not found:
        return ["no folder %s inside %s" % (saves.name, saves)], True
    out, proved = [], True
    stamp = lambda p: time.strftime("%Y-%m-%d %H:%M:%S", time.localtime(p.stat().st_mtime))
    for n in found:
        if any(o in n.parents for o in found):
            continue            # counted with the one that holds it
        inner = {p.relative_to(n).as_posix(): p for p in (Path(top) / f for top, _, names in walk(n) for f in names)}
        same = elsewhere = 0
        bad = []
        for rel, p in sorted(inner.items()):
            path = rel          # a copy in the copy stands for the same file
            while path.lower().startswith(saves.name.lower() + "/"):
                path = path[len(saves.name) + 1:]
            sha = digest(p)
            if path in outer and digest(outer[path]) == sha:
                same += 1
            elif any(o.get(path) == sha for o in others):
                elsewhere += 1
            elif path not in outer:
                bad.append("  ONLY INSIDE  %s (%s)" % (rel, stamp(p)))
            else:
                word = "NEWER INSIDE" if p.stat().st_mtime > outer[path].stat().st_mtime else "older inside"
                bad.append("  %s %s (inside %s, outside %s)" % (word, rel, stamp(p), stamp(outer[path])))
        out.append("%s: %d files, %d the same as outside it, %d the same as in a kept folder, %d with no equal" % (n, len(inner), same, elsewhere, len(bad)))
        out += bad
        proved = proved and not bad
    out.append("ONLY A COPY: every file in it is also outside it, byte for byte" if proved else
               "NOT PROVED: the files above exist only inside. Delete nothing; NEWER INSIDE may be the state to keep")
    return out, proved


def main(argv=None, saves=None):
    ap = argparse.ArgumentParser(description=__doc__.split("\n\n")[0])
    sub = ap.add_subparsers(dest="what", required=True)
    for name in ("keep", "back"):
        sub.add_parser(name).add_argument("folder")
    sub.add_parser("nested").add_argument("--kept", nargs="*", default=[])
    a = ap.parse_args(argv)
    saves, good = saves or SAVES, True
    try:
        if a.what == "nested":
            lines, good = nested(saves, a.kept)
        else:
            lines = (keep if a.what == "keep" else back)(saves, a.folder)
    except Refused as e:
        lines, good = ["REFUSED: %s" % e], False
    except OSError as e:
        lines, good = ["BROKE OFF: %s. Close every game%s" % (e, ", then run `back` again: it finishes the rest" if a.what == "back" else "; nothing in the save folder was changed")], False
    print("\n".join(lines))
    return 0 if good else 1


if __name__ == "__main__":
    sys.exit(main())
