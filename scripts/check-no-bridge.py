#!/usr/bin/env python3
"""Release DLLs hold no test bridge (T-0693; docs/decisions.md *A Dev build of
the run file carries the bridge*). Reads the .NET metadata strings of each DLL
given (default: bin/Release/net35/ForestOverlay*.dll) and fails when a type of
the dev tooling is named there. `--dev` checks the other way: the run file's
Dev build must carry BridgeModule and the practice file's PracticeBridgeModule. Needs a build first."""
import sys, pathlib

TYPES = ["BridgeModule", "PracticeBridgeModule", "BridgeChoice", "BridgeCommand",
         "InputInject", "InputSeam", "InjectedInputs", "TasInput", "ObjectProbe", "LiveLinkModule",
         "QaModule", "DeveloperModule", "TasModule", "StartNewGameFromBridge"]

def hits(path):
    data = pathlib.Path(path).read_bytes()
    return [t for t in TYPES if t.encode() in data]

def main(argv):
    dev = "--dev" in argv
    paths = [a for a in argv if not a.startswith("--")]
    root = pathlib.Path(__file__).resolve().parent.parent
    if not paths:
        d = root / "bin" / ("Dev" if dev else "Release") / "net35"
        paths = [str(p) for p in sorted(d.glob("ForestOverlay*.dll"))]
    if not paths:
        print("no DLLs found - build first"); return 2
    bad = 0
    for p in paths:
        found = hits(p)
        if dev:
            # The run file's Dev build carries the bridge; the practice file's, its practice commands.
            want = "PracticeBridgeModule" if p.endswith("ForestOverlay.Practice.dll") else "BridgeModule"
            ok = want in found
            print(("ok   " if ok else "FAIL ") + p + ": " + (", ".join(found) or "none"))
            bad += 0 if ok else 1
        else:
            print(("FAIL " if found else "ok   ") + p + ": " + (", ".join(found) or "no bridge or dev type"))
            bad += 1 if found else 0
    return 1 if bad else 0

if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
