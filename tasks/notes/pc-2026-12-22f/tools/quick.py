"""Quick load baseline (T-1046 / T-1047): frames and held items after a spot restart."""
import os, re, sys, time, random
ROOT=r"C:\ForestCopies\2" if os.environ.get("QGAME")=="2" else r"C:\Program Files (x86)\Steam\steamapps\common\The Forest"
DIR = os.path.join(ROOT,r"BepInEx\config\ForestOverlay\bridge")
IN, OUT = os.path.join(DIR, "in.txt"), os.path.join(DIR, "out.txt")
LOG = os.path.join(ROOT,r"BepInEx\LogOutput.log")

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
        elif line.startswith("< #") and "error" not in line:
            pass
        elif cur is not None:
            cur[1].append(line)
    return out


def num(lines):
    for l in lines:
        m = re.search(r"(?:returned|=)\s*(-?[\d.]+(?:E[+-]?\d+)?)", l)
        if m: return float(m.group(1))
    return None

FT = "static:ForestOverlay.Game.FrameTimer"
SPK = "call " + FT + " Spikes"
FR = "get static:UnityEngine.Time frameCount"
RT = "get static:UnityEngine.Time realtimeSinceStartup"
HELD = "call BepInEx_Manager OverlayPlugin._host._modules[savestates]._bridge.HeldIds"

def log_since(pos):
    with open(LOG, "rb") as f:
        f.seek(pos); return f.read().decode("utf-8", "replace")

def one(cmds, hold, poll):
    """Runs `cmds`, then holds `hold` s (reading the hands every 0.1 s when `poll`)."""
    pos = os.path.getsize(LOG)
    batch = [SPK, FR, RT] + cmds
    if poll:
        for _ in range(int(hold / 0.1)): batch += [RT, HELD, "wait 0.1"]
    else: batch.append("wait %.1f" % hold)
    batch += [SPK]
    text = bridge(batch, hold + 60)
    return text, log_since(pos)

def main():
    # quick.py <out file> frames|hands|twice <spot id> [n]
    out, mode, spot = sys.argv[1:4]
    n = int(sys.argv[4]) if len(sys.argv) > 4 else 5
    bridge(["set " + FT + " SpikeMs 10"])
    with open(out, "a", encoding="utf-8") as f:
        for i in range(n):
            cmds = ["restart " + spot]
            if mode == "twice": cmds += ["wait 0.8", "restart " + spot]
            text, log = one(cmds, 10.0 if mode == "frames" else 4.0, mode != "frames")
            f.write("\n===== %s %s #%d\n--- bridge\n%s\n--- log\n%s\n" % (mode, spot, i + 1, text, log))
            print("%s %s #%d done" % (mode, spot, i + 1))
    bridge(["set " + FT + " SpikeMs 25"])

if __name__ == "__main__":
    main()
