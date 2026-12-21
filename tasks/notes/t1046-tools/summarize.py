"""Summarises quick.py output: per run the restart length, held-item changes (s after the restart
command returned), the spikes read at the end, and the restore's log lines."""
import re, sys

def runs(text):
    parts = re.split(r"\n===== ", text)
    for p in parts[1:]:
        head, rest = p.split("\n", 1)
        bridge, _, log = rest.partition("\n--- log\n")
        yield head, bridge, log

def main(path):
    text = open(path, encoding="utf-8", errors="replace").read()
    for head, bridge, log in runs(text):
        print("## " + head)
        lines = bridge.splitlines()
        t0 = None; held = None; restarts = []
        rt = None
        for i, l in enumerate(lines):
            m = re.match(r"> #\d+ restart (\S+)", l)
            if m:
                for k in range(i + 1, min(i + 4, len(lines))):
                    mm = re.match(r"< #\d+ ok \(([\d.]+) s\)", lines[k])
                    if mm: restarts.append(float(mm.group(1))); break
            m = re.search(r"realtimeSinceStartup = ([\d.]+)", l)
            if m:
                rt = float(m.group(1))
                if t0 is None and restarts: t0 = rt
            if "HeldIds() returned" in l:
                ids = []
                for k in range(i + 1, i + 6):
                    mm = re.match(r"\s+\[\d+\] (-?\d+)", lines[k]) if k < len(lines) else None
                    if not mm: break
                    ids.append(mm.group(1))
                cur = ",".join(ids) or "empty"
                if cur != held:
                    print("  hands %s at +%.2f s" % (cur, (rt - t0) if t0 is not None and rt else -1))
                    held = cur
        print("  restart command took: " + ", ".join("%.2f s" % r for r in restarts))
        spk = [l for l in lines if "Spikes() returned" in l]
        if spk: print("  spikes after: " + spk[-1].split("returned ", 1)[1][:600])
        for l in log.splitlines():
            if re.search(r"Savestate|Load timing|Restart '|ReEquip|hands|Inventory full|Spikes:|Plane wreck|Performance:", l):
                print("  log: " + l.strip()[:260])
        print()

if __name__ == "__main__":
    main(sys.argv[1])
