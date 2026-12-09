"""Rebuild the forest MCP server (tools/BridgeMcp) while copies of it run.

    python scripts/build-mcp.py          # rebuild if older than its source
    python scripts/build-mcp.py --force  # rebuild anyway
    python scripts/build-mcp.py --check  # only say whether it is stale (exit 1 if so)

Every Claude session starts its own server from
tools/BridgeMcp/bin/Release/net8.0/forest-bridge-mcp.dll, and each running
copy holds that file, so a plain `dotnet build` fails while any session is
open - and the server went unrebuilt for 9 days (2026-11-30 .. 12-09: the
launch's no-bridge early exit never reached the running tool, so `game
launch` with the Release build waited its full 5 minutes). Windows lets a
loaded file be renamed: the running copies keep the old file, the build
writes a new one, and the next server start (a new session, or reconnecting
`forest`) runs it. Old copies no process holds any more are deleted.
"""
import argparse
import glob
import os
import subprocess
import sys
import time

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
SRC = os.path.join(ROOT, "tools", "BridgeMcp")
OUT = os.path.join(SRC, "bin", "Release", "net8.0")
DLL = os.path.join(OUT, "forest-bridge-mcp.dll")
NAMES = ("forest-bridge-mcp.dll", "forest-bridge-mcp.exe", "forest-bridge-mcp.pdb")


def source_time(src=SRC):
    """Newest write time of the server's own sources (.cs / .csproj), bin and obj left out."""
    newest = 0.0
    for dirpath, dirs, files in os.walk(src):
        dirs[:] = [d for d in dirs if d not in ("bin", "obj")]
        for f in files:
            if f.endswith((".cs", ".csproj")):
                newest = max(newest, os.path.getmtime(os.path.join(dirpath, f)))
    return newest


def stale(dll_time, src_time):
    """The built server is missing or older than a source file."""
    return dll_time is None or dll_time < src_time


def staleness(src=SRC, dll=DLL):
    """(is stale, one-line reason)."""
    d = os.path.getmtime(dll) if os.path.exists(dll) else None
    s = source_time(src)
    if d is None:
        return True, "not built"
    if stale(d, s):
        return True, "built %s, source changed %s" % (time.strftime("%Y-%m-%d %H:%M", time.localtime(d)),
                                                    time.strftime("%Y-%m-%d %H:%M", time.localtime(s)))
    return False, "current"


def move_aside(out=OUT):
    stamp = str(int(time.time()))
    for n in NAMES:
        p = os.path.join(out, n)
        if os.path.exists(p):
            os.replace(p, p + ".old-" + stamp)


def delete_old(out=OUT):
    """Deletes the moved-aside copies no running server holds; returns how many stay."""
    kept = 0
    for p in glob.glob(os.path.join(out, "forest-bridge-mcp.*.old-*")):
        try:
            os.remove(p)
        except OSError:
            kept += 1
    return kept


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("--force", action="store_true")
    ap.add_argument("--check", action="store_true")
    a = ap.parse_args(argv)
    is_stale, why = staleness()
    if a.check:
        print("forest MCP server: " + ("STALE (" + why + ")" if is_stale else why))
        return 1 if is_stale else 0
    if not is_stale and not a.force:
        print("forest MCP server: current - nothing to build")
        return 0
    move_aside()
    r = subprocess.run(["dotnet", "build", SRC, "-c", "Release", "-nologo", "-v", "q"], cwd=ROOT,
                       capture_output=True, text=True)
    if r.returncode != 0:
        print((r.stdout + r.stderr)[-3000:])
        print("ERROR: the build failed - the moved-aside copy is still in %s (rename it back to run the old one)" % OUT)
        return 1
    kept = delete_old()
    print("forest MCP server: rebuilt%s. Running sessions keep the old copy until `forest` is reconnected "
          "(or the session restarts)." % ("" if not kept else " (%d old file(s) still held by running copies)" % kept))
    return 0


if __name__ == "__main__":
    sys.exit(main())
