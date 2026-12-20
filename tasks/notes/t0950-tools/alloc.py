import sys, re, time
from br import *
MB = "get static:ForestOverlay.Game.AllocationTracker MainBytes"
TOG = "call BepInEx_Manager OverlayPlugin._host._modules[debugview].ToggleAllocations"
CNT = "get static:ForestOverlay.Game.AllocationTracker Counting"

def run(tp, hold=8.0, sample=0.02, label="", profiler=False):
    pos = log_size()
    c = blocks(bridge([CNT]))[0][1]
    pre = []
    if "True" in " ".join(c): pre.append(TOG)   # close an open window first
    pre += [TOG, SPK, GCC, HEAP, FR, tp]
    body = []
    for _ in range(int(hold / sample)):
        body += [FR, GCC, MB, HEAP, "wait %.3f" % sample]
    post = [FR, SPK, GCC, TOG]
    b = blocks(bridge(pre + body + post, timeout=hold * 6 + 120))
    time.sleep(3)
    i_tp = [i for i, (cc, _) in enumerate(b) if cc == tp][0]
    f0, gc0 = num(b[i_tp - 1][1]), num(b[i_tp - 3][1])
    rows = []; k = i_tp + 1
    while k + 3 < len(b) and b[k][0] == FR and b[k + 1][0] == GCC:
        rows.append((num(b[k][1]) - f0, num(b[k + 1][1]) - gc0, num(b[k + 2][1]) / 1048576, num(b[k + 3][1]) / 1048576)); k += 5
    print("== %s %s tp frame %d; %d samples" % (label, tp, f0, len(rows)))
    sp = log_since(pos, r"Spikes: ")[-1].split("Spikes: ", 1)[1]
    print("   spikes: " + ", ".join("+%d:%s" % (int(f) - f0, ms) for ms, f in re.findall(r"(\d+) ms \(frame (\d+)\)", sp) if int(f) >= f0))
    last = None; seg_start = (0, 0.0)
    for f, g, mb, h in rows:
        if last is not None and g != last[1]:
            print("   GC #%d between +%d and +%d: main-thread bytes since previous GC %.1f MB over %d frames (%.2f MB/frame); heap %.0f -> %.0f MB"
                  % (g, last[0], f, last[2] - seg_start[1], last[0] - seg_start[0], (last[2] - seg_start[1]) / max(1, last[0] - seg_start[0]), last[3], h))
            seg_start = (f, mb)
        last = (f, g, mb, h)
    print("   after last GC: %.1f MB over %d frames; total main bytes %.1f MB" % (last[2] - seg_start[1], last[0] - seg_start[0], last[2]))
    # allocation per frame trace
    tr = []; prev = None
    for j, (f, g, mb, h) in enumerate(rows):
        if prev is not None and f > prev[0]:
            tr.append((f, (mb - prev[2]) / (f - prev[0])))
        prev = (f, g, mb, h)
    step = max(1, len(tr) // 50)
    print("   MB/frame trace: " + " ".join("+%d:%.2f" % (f, r) for j, (f, r) in enumerate(tr) if j % step == 0))
    for l in log_since(pos, r"Allocations \(|by type:|overlay |Load timing: (UnloadUnused|GC\.Collect|hitch)|Performance: (asset|one more)"):
        print("   log: " + re.sub(r"^\[Info\s*:ForestOverlay\] ", "", l)[:1500])

if __name__ == "__main__":
    for n, c in enumerate(sys.argv[1]):
        run(SURF if c == "x" else CAVE, label=("exit" if c == "x" else "entry") + " %d" % n, hold=float(sys.argv[2]) if len(sys.argv) > 2 else 8.0)
        if n + 1 < len(sys.argv[1]): time.sleep(12)
