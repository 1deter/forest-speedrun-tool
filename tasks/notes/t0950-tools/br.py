"""Tiny bridge client + cave cycle driver (scratch)."""
import os, re, sys, time, random
DIR = r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\bridge"
IN, OUT = os.path.join(DIR, "in.txt"), os.path.join(DIR, "out.txt")
LOG = r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\LogOutput.log"

def bridge(cmds, timeout=120):
    for _ in range(40):
        if not os.path.exists(IN): break
        time.sleep(0.25)
    else:
        raise SystemExit("in.txt still there")
    marker = "__done_%d_%d" % (os.getpid(), random.randint(0, 1 << 30))
    start = os.path.getsize(OUT) if os.path.exists(OUT) else 0
    tmp = os.path.join(DIR, "in.tmp")
    with open(tmp, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(list(cmds) + ["echo " + marker]) + "\n")
    os.replace(tmp, IN)
    end = time.time() + timeout
    while True:
        if os.path.exists(OUT):
            size = os.path.getsize(OUT)
            if size < start: start = 0
            with open(OUT, "rb") as f:
                f.seek(start); text = f.read().decode("utf-8", "replace")
            if marker in text:
                return text
        if time.time() > end:
            raise SystemExit("bridge timeout; so far:\n" + text[-2000:])
        time.sleep(0.2)

def blocks(text):
    """[(cmd, [reply lines])]"""
    out = []; cur = None
    for line in text.splitlines():
        if line.startswith("> "):
            cur = (re.sub(r"^#\d+ ", "", line[2:]), []); out.append(cur)
        elif line.startswith("< #"):
            pass
        elif cur is not None:
            cur[1].append(line)
    return out

def num(lines):
    for l in lines:
        m = re.search(r"(?:returned|=)\s*(-?[\d.]+(?:E[+-]?\d+)?)", l)
        if m: return float(m.group(1))
    return None

def mem():
    import subprocess
    o = subprocess.run(["powershell.exe", "-NoProfile", "-Command", "$p = Get-Process TheForest; '{0} {1}' -f $p.PrivateMemorySize64, $p.WorkingSet64"], capture_output=True, text=True).stdout.split()
    return float(o[0]) / 1048576, float(o[1]) / 1048576

def log_size():
    return os.path.getsize(LOG)

def log_since(pos, pattern):
    with open(LOG, "rb") as f:
        f.seek(pos); t = f.read().decode("utf-8", "replace")
    rx = re.compile(pattern)
    return [l.strip() for l in t.splitlines() if rx.search(l)]

SPK = "call static:ForestOverlay.Game.FrameTimer Spikes"
GCC = "call static:System.GC CollectionCount 0"
HEAP = "call static:System.GC GetTotalMemory false"
FR = "get static:UnityEngine.Time frameCount"
RT = "get static:UnityEngine.Time realtimeSinceStartup"
CAVE = "tp 1283.92 -70.59 612.88"
SURF = "tp 428 78 -4"

def step(tp, skip=False, hold=25.0, sample=0.0, extra_before=(), label=""):
    """One tp with Spikes around; skip = open the restore's SweepWindow first (emulates the switch).
    sample > 0: poll GC count / heap / frame every `sample` s during the hold."""
    pos = log_size()
    pre = [SPK]
    if skip:
        rt = num(blocks(bridge([RT]))[0][1])
        pre.append("call static:ForestOverlay.Game.PerfPatches SweepWindow.Open null %.2f" % (rt + 0.5))
    pre += list(extra_before) + [GCC, HEAP, FR, tp]
    body = []
    if sample > 0:
        n = int(hold / sample)
        for _ in range(n):
            body += [FR, GCC, HEAP, "wait %.3f" % sample]
    else:
        body = ["wait %g" % hold]
    post = [FR, SPK, GCC, HEAP]
    if skip: post.append("get static:ForestOverlay.Game.PerfPatches SweepWindow.Blocked")
    text = bridge(pre + body + post, timeout=hold * 3 + 120)
    b = blocks(text)
    time.sleep(3.0)  # the log flushes every ~2 s
    # find tp index
    i_tp = [i for i, (c, _) in enumerate(b) if c == tp][0]
    gc0, heap0, f0 = num(b[i_tp - 3][1]), num(b[i_tp - 2][1]), num(b[i_tp - 1][1])
    tail = b[-(5 if skip else 4) - 1:]  # includes echo marker at the end
    f1 = num([x for x in b if x[0] == FR][-1][1])
    gc1 = num([x for x in b if x[0] == GCC][-1][1]); heap1 = num([x for x in b if x[0] == HEAP][-1][1])
    spikes = log_since(pos, r"Spikes: ")[-1]
    spikes = spikes.split("Spikes: ", 1)[1]
    sp = [(int(f), int(ms)) for ms, f in re.findall(r"(\d+) ms \(frame (\d+)\)", spikes)]
    print("== %s %s%s  tp frame %d, %d frames in window" % (label, tp, "  [SKIP SWEEP]" if skip else "", f0, f1 - f0))
    print("   spikes (offset:ms): " + ", ".join("+%d:%d" % (f - f0, ms) for f, ms in sp if f >= f0) )
    print("   GC count %d -> %d (+%d), heap %.1f -> %.1f MB" % (gc0, gc1, gc1 - gc0, heap0 / 1048576, heap1 / 1048576))
    print("   process: private %.0f MB, working set %.0f MB" % mem())
    if skip:
        print("   sweeps blocked: %s" % num([x for x in b if "SweepWindow.Blocked" in x[0]][-1][1]))
    for l in log_since(pos, r"Load timing: (UnloadUnused|GC\.Collect|hitch)|Performance: (asset|one more)|GC\.Collect"):
        print("   log: " + re.sub(r"^\[Info\s*:ForestOverlay\] ", "", l))
    for l in log_since(pos, r"Perf \(30 s\)"):
        print("   " + re.sub(r"^\[Info\s*:ForestOverlay\] ", "", l)[:230])
    if sample > 0:
        # per-sample table: frame offset, gc count, heap MB; print only around GC changes + coarse
        rows = []
        k = i_tp + 1
        while k + 2 < len(b) and b[k][0] == FR:
            rows.append((num(b[k][1]) - f0, num(b[k + 1][1]) - gc0, num(b[k + 2][1]) / 1048576)); k += 4
        last = None; out = []
        for j, (f, g, h) in enumerate(rows):
            if last is not None and g != last[1]:
                out.append("GC#%d between +%d (%.1f MB) and +%d (%.1f MB)" % (g, last[0], last[2], f, h))
            last = (f, g, h)
        print("   samples %d; " % len(rows) + "; ".join(out))
        # allocation rate between GCs: print heap every ~10th sample
        print("   heap trace (+frame:MB): " + " ".join("+%d:%.0f" % (f, h) for j, (f, g, h) in enumerate(rows) if j % max(1, len(rows) // 60) == 0))
    sys.stdout.flush()

if __name__ == "__main__":
    # args: sequence like "x" exit, "e" entry off, "E" entry on(skip), with optional sample
    seq = sys.argv[1]; sample = float(sys.argv[2]) if len(sys.argv) > 2 else 0.0
    hold = float(sys.argv[3]) if len(sys.argv) > 3 else 25.0
    for n, c in enumerate(seq):
        if c == "x": step(SURF, label="exit %d" % n, sample=sample, hold=hold)
        elif c == "X": step(SURF, skip=True, label="exit %d" % n, sample=sample, hold=hold)
        elif c == "e": step(CAVE, label="entry %d" % n, sample=sample, hold=hold)
        elif c == "E": step(CAVE, skip=True, label="entry %d" % n, sample=sample, hold=hold)
