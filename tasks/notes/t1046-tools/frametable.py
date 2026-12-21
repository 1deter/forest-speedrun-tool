"""Frame table for quick.py 'frames' runs: frames of >= 10 ms after each restart, by frame offset
from the restart (frameCount read just before it). Spikes come from LogOutput.log's 'Spikes:' lines."""
import re, sys
LOG = r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\LogOutput.log"

def main(path):
    text = open(path, encoding="utf-8", errors="replace").read()
    starts = [int(x) for x in re.findall(r"===== frames[^\n]*\n--- bridge\n(?:[^\n]*\n){0,4}?frameCount = (\d+)", text)]
    log = open(LOG, encoding="utf-8", errors="replace").read()
    spikes = []
    for line in re.findall(r"Spikes: (\d+ frame\(s\)[^\n]*)", log):
        spikes.append([(int(f), float(ms)) for ms, f in re.findall(r"(\d+) ms \(frame (\d+)\)", line)])
    for n, s in enumerate(starts):
        end = starts[n + 1] if n + 1 < len(starts) else s + (starts[-1] - starts[0]) // max(1, len(starts) - 1)
        got = [(f - s, ms) for sp in spikes for f, ms in sp if s < f < end]
        got.sort()
        big = [x for x in got if x[1] >= 50]
        tot = sum(ms for _, ms in got)
        last25 = max([o for o, ms in got if ms >= 25] or [0])
        print("run %d (start frame %d): %d frames >= 10 ms, sum %.0f ms; >= 50 ms: %s; last >= 25 ms at +%d frames"
              % (n + 1, s, len(got), tot, ", ".join("+%d:%.0f" % x for x in big), last25))
        print("   all: " + ", ".join("+%d:%.0f" % x for x in got))

if __name__ == "__main__":
    main(sys.argv[1])
