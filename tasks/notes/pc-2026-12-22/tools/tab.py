import re
L=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\LogOutput.log"
O=r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\fervent-wing-232a50\tasks\notes\pc-2026-12-22\pr107-e10a144b-frames.txt"
t=open(L,encoding="utf-8",errors="replace").read()
rows=[]
for l in re.findall(r"Spikes: (\d+ frame\(s\)[^\n]*)",t):
    g=[(int(b),int(a)) for a,b in re.findall(r"(\d+) ms \(frame (\d+)",l)]
    if len(g)<5 or "more not kept" in l: continue
    f=g[0][0]; rows.append("%d frames >= 10 ms, sum %d ms, >= 50 ms: %d: %s"%(len(g),sum(x[1] for x in g),sum(x[1]>=50 for x in g),", ".join("+%d:%d"%(a-f,b) for a,b in g)))
s="\n".join(rows); print(s)
open(O,"w",encoding="utf-8").write("Offsets in frames from the first slow frame of each restart; restarts in order.\n"+s+"\n\n===== log =====\n"+"\n".join(l for l in t.splitlines() if re.search(r"Spikes:|in place: done|after restoring|Perf \(|NoEnemiesInternal|Bridge #\d+: restart",l)))
