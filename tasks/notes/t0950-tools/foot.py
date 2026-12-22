import sys, re, time
from br import *
INC = "get static:TheForest.Utils.LocalPlayer IsInCaves"
def phase(label, walk, skip, hold=14.0):
    pos = log_size()
    pre = [SPK]
    if skip:
        rt = num(blocks(bridge([RT]))[0][1])
        pre.append("call static:ForestOverlay.Game.PerfPatches SweepWindow.Open null %.2f" % (rt + 3.5))
    cmds = pre + [GCC, HEAP, "axis Vertical %s" % walk[0], "wait %.1f" % walk[1], FR, "press Take", "wait %g" % hold, FR, SPK, GCC, HEAP, INC, "player"]
    if skip: cmds.append("get static:ForestOverlay.Game.PerfPatches SweepWindow.Blocked")
    b = blocks(bridge(cmds, timeout=hold * 3 + 120))
    time.sleep(3)
    frs = [num(x[1]) for x in b if x[0] == FR]; gcs = [num(x[1]) for x in b if x[0] == GCC]; hs = [num(x[1]) for x in b if x[0] == HEAP]
    f0 = frs[0]
    sp = log_since(pos, r"Spikes: ")[-1].split("Spikes: ", 1)[1]
    inc = [x[1] for x in b if x[0] == INC][0]; pl = [x[1] for x in b if x[0] == "player"][0]
    print("== %s%s  Take at frame %d, %d frames after" % (label, "  [SKIP SWEEP]" if skip else "", f0, frs[-1] - f0))
    print("   spikes (offset from Take:ms): " + ", ".join("%+d:%s" % (int(f) - f0, ms) for ms, f in re.findall(r"(\d+) ms \(frame (\d+)\)", sp)))
    print("   GC +%d, heap %.0f -> %.0f MB; %s; %s" % (gcs[-1] - gcs[0], hs[0] / 1048576, hs[-1] / 1048576, " ".join(inc).strip(), pl[0][:80]))
    print("   process: private %.0f MB, working set %.0f MB" % mem())
    if skip: print("   sweeps blocked: %s" % num([x for x in b if "SweepWindow.Blocked" in x[0]][-1][1]))
    for l in log_since(pos, r"Load timing: (UnloadUnused|GC\.Collect|hitch|scene)|Performance: (asset|one more)|Game event: cave"):
        print("   log: " + re.sub(r"^\[Info\s*:ForestOverlay\] ", "", l)[:200])
    sys.stdout.flush()

for n, c in enumerate(sys.argv[1]):
    bridge(["tp 598.94 69.11 940.89 104", "wait 6"])
    phase("foot entry %d" % n, ("1 2.5", 2.7), c == "O")
    phase("foot exit %d" % n, ("-1 1.5", 1.7), False)
