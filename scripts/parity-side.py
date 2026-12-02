"""Switch the author's install between T-0533's two parity sides (game closed).

    python scripts/parity-side.py status            # which side, every file's SHA-256, the state hash
    python scripts/parity-side.py vanilla           # ForestOverlay.dll(.bak/...) + the Updater patcher aside
    python scripts/parity-side.py tool              # put them back, byte for byte (hashes checked)
    python scripts/parity-side.py sampler install   # copy tools/ParitySampler's build into plugins/
    python scripts/parity-side.py sampler remove    # delete it from plugins/

Vanilla = BepInEx + the sampler only: every file named ForestOverlay* in
BepInEx/plugins and BepInEx/patchers moves to BepInEx/parity-aside/
(BepInEx loads neither folder's neighbours), with a manifest of their
hashes; `tool` moves them back and refuses if a byte changed. The state
hash is the SHA-256 of every file under plugins/ and patchers/ (path +
hash, sorted), printed before and after each switch. The game must be
closed (a loaded DLL cannot move, and BepInEx reads these folders at
start). --game-root, or FOREST_ROOT, names the install. tasks/notes/T-0533.md.
"""
import argparse
import hashlib
import json
import os
import shutil
import subprocess
import sys
import time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DEFAULT_GAME = r"C:\Program Files (x86)\Steam\steamapps\common\The Forest"
SAMPLER_BUILD = os.path.join(ROOT, "tools", "ParitySampler", "bin", "Release", "net35", "ParitySampler.dll")
SAMPLER_NAME = "ParitySampler.dll"
TOOL_PREFIX = "ForestOverlay"
FOLDERS = ("plugins", "patchers")
ASIDE = "parity-aside"
MANIFEST = "manifest.json"


class SideError(Exception):
    pass


def sha256(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def bepinex(game):
    return os.path.join(game, "BepInEx")


def files_under(base):
    """{relative path with '/': sha256} of every file under base (empty when absent)."""
    out = {}
    if not os.path.isdir(base):
        return out
    for dirpath, _dirs, files in os.walk(base):
        for name in files:
            full = os.path.join(dirpath, name)
            out[os.path.relpath(full, base).replace("\\", "/")] = sha256(full)
    return out


def state(game):
    """{'plugins/x.dll': sha, 'patchers/y.dll': sha, ...} - what BepInEx sees."""
    out = {}
    for folder in FOLDERS:
        for rel, h in files_under(os.path.join(bepinex(game), folder)).items():
            out[folder + "/" + rel] = h
    return out


def state_hash(files):
    h = hashlib.sha256()
    for rel in sorted(files):
        h.update(("%s\t%s\n" % (rel, files[rel])).encode("utf-8"))
    return h.hexdigest()


def tool_files(game):
    """Relative paths ('plugins/ForestOverlay.dll', ...) of every ForestOverlay* file in plugins/ and patchers/."""
    out = []
    for folder in FOLDERS:
        base = os.path.join(bepinex(game), folder)
        if not os.path.isdir(base):
            continue
        for name in sorted(os.listdir(base)):
            if name.startswith(TOOL_PREFIX) and os.path.isfile(os.path.join(base, name)):
                out.append(folder + "/" + name)
    return out


def aside_dir(game):
    return os.path.join(bepinex(game), ASIDE)


def read_manifest(game):
    path = os.path.join(aside_dir(game), MANIFEST)
    if not os.path.isfile(path):
        return None
    with open(path, encoding="utf-8") as f:
        return json.load(f)


def side(game):
    """'vanilla' (tool files aside, none loaded), 'tool' (ForestOverlay.dll loaded, nothing aside) or 'mixed'."""
    m = read_manifest(game)
    loaded = tool_files(game)
    if m is None and "plugins/ForestOverlay.dll" in loaded:
        return "tool"
    if m is not None and not loaded:
        return "vanilla"
    return "mixed"


def game_running():
    if os.name != "nt":
        return False
    r = subprocess.run(["tasklist", "/FI", "IMAGENAME eq TheForest.exe", "/NH"], capture_output=True, text=True)
    return "TheForest.exe" in r.stdout


def need_closed(running):
    if running():
        raise SideError("The Forest is running - close it first (the game holds the DLLs and BepInEx reads these folders at start)")


def to_vanilla(game, running=game_running, log=print):
    need_closed(running)
    if read_manifest(game) is not None:
        raise SideError("already vanilla: %s exists - run `tool` first" % os.path.join(aside_dir(game), MANIFEST))
    moved = tool_files(game)
    if "plugins/ForestOverlay.dll" not in moved:
        raise SideError("no BepInEx/plugins/ForestOverlay.dll - not the tool side")
    before = state(game)
    manifest = {"at": time.strftime("%Y-%m-%dT%H:%M:%S"), "state_before": state_hash(before),
                "files": {rel: before[rel] for rel in moved}}
    os.makedirs(aside_dir(game), exist_ok=True)
    with open(os.path.join(aside_dir(game), MANIFEST), "w", encoding="utf-8") as f:
        json.dump(manifest, f, indent=1)
    for rel in moved:
        dst = os.path.join(aside_dir(game), rel)
        os.makedirs(os.path.dirname(dst), exist_ok=True)
        shutil.move(os.path.join(bepinex(game), rel), dst)
    after = state(game)
    log("vanilla: moved %d file(s) aside" % len(moved))
    for rel in moved:
        log("  %s  %s" % (manifest["files"][rel], rel))
    log("state before %s (tool)" % manifest["state_before"])
    log("state after  %s (vanilla)" % state_hash(after))
    return manifest, after


def to_tool(game, running=game_running, log=print):
    need_closed(running)
    m = read_manifest(game)
    if m is None:
        raise SideError("not vanilla: no %s" % os.path.join(aside_dir(game), MANIFEST))
    vanilla = state(game)
    for rel, want in sorted(m["files"].items()):
        src = os.path.join(aside_dir(game), rel)
        if not os.path.isfile(src):
            raise SideError("%s is missing from %s" % (rel, aside_dir(game)))
        got = sha256(src)
        if got != want:
            raise SideError("%s changed while aside (%s, manifest %s)" % (rel, got, want))
        if os.path.exists(os.path.join(bepinex(game), rel)):
            raise SideError("%s exists again in the install - refusing to overwrite it" % rel)
    for rel in sorted(m["files"]):
        shutil.move(os.path.join(aside_dir(game), rel), os.path.join(bepinex(game), rel))
    os.remove(os.path.join(aside_dir(game), MANIFEST))
    for folder in FOLDERS:
        d = os.path.join(aside_dir(game), folder)
        if os.path.isdir(d) and not os.listdir(d):
            os.rmdir(d)
    if os.path.isdir(aside_dir(game)) and not os.listdir(aside_dir(game)):
        os.rmdir(aside_dir(game))
    after = state(game)
    log("tool: put back %d file(s), hashes as moved" % len(m["files"]))
    for rel in sorted(m["files"]):
        log("  %s  %s" % (after.get(rel), rel))
    log("state before %s (vanilla)" % state_hash(vanilla))
    log("state after  %s (tool; %s when it went vanilla%s)" % (
        state_hash(after), m["state_before"],
        "" if state_hash(after) == m["state_before"] else " - other files changed meanwhile, e.g. the sampler"))
    return after


def sampler(game, action, build=SAMPLER_BUILD, running=game_running, log=print):
    need_closed(running)
    dst = os.path.join(bepinex(game), "plugins", SAMPLER_NAME)
    if action == "install":
        if not os.path.isfile(build):
            raise SideError("no sampler build at %s - dotnet build tools/ParitySampler -c Release first" % build)
        shutil.copyfile(build, dst)
        log("sampler: installed %s %s" % (sha256(dst), dst))
    elif action == "remove":
        if os.path.isfile(dst):
            os.remove(dst)
            log("sampler: removed %s" % dst)
        else:
            log("sampler: not installed")
    else:
        raise SideError("sampler install | sampler remove")


def status(game, log=print):
    files = state(game)
    log("side: %s" % side(game))
    log("sampler: %s" % ("installed" if "plugins/" + SAMPLER_NAME in files else "not installed"))
    for rel in sorted(files):
        log("  %s  %s" % (files[rel], rel))
    m = read_manifest(game)
    if m:
        for rel in sorted(m["files"]):
            log("  %s  aside: %s" % (m["files"][rel], rel))
    log("state %s" % state_hash(files))


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("action", choices=("status", "vanilla", "tool", "sampler"))
    ap.add_argument("what", nargs="?", help="install | remove (with sampler)")
    ap.add_argument("--game-root", default=os.environ.get("FOREST_ROOT") or DEFAULT_GAME)
    a = ap.parse_args(argv)
    game = a.game_root
    if not os.path.isdir(bepinex(game)):
        print("ERROR: no BepInEx folder under %s (--game-root)" % game, file=sys.stderr)
        return 2
    try:
        if a.action == "status":
            status(game)
        elif a.action == "vanilla":
            to_vanilla(game)
        elif a.action == "tool":
            to_tool(game)
        else:
            sampler(game, a.what)
    except SideError as e:
        print("ERROR: %s" % e, file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
