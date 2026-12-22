"""frames.py <label> <surface n> <cave n>: restarts, then the log's spikes and done lines"""
import sys,os,re,time
import quick as q
SP=open("SURF").read(); CAVE=open("CAVE").read()
O=os.path.join(r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\loving-ellis-b04b2a\tasks\notes\pc-2026-12-22b","pr107-frames.txt")
lab=sys.argv[1]; pos=os.path.getsize(q.LOG)
c=["set %s SpikeMs 10"%q.FT,q.SPK]
for i in range(int(sys.argv[2])): c+=["restart "+SP,"wait 5",q.SPK]
for i in range(int(sys.argv[3])): c+=["restart "+CAVE,"wait 6",q.SPK]
q.bridge(c,110); time.sleep(2)
t=q.log_since(pos); out="\n######## %s\n"%lab
for l in t.splitlines():
    if "Spikes:" in l:
        g=[(int(b),int(a)) for a,b in re.findall(r"(\d+) ms \(frame (\d+)",l)]
        if g: f=g[0][0]; out+="FRAMES %d >=10 ms, sum %d, >=50: %d, max %d: %s\n"%(len(g),sum(x[1] for x in g),sum(x[1]>=50 for x in g),max(x[1] for x in g),", ".join("+%d:%d"%(a-f,b) for a,b in g))
        else: out+="SPIKES "+l[:200]+"\n"
    elif re.search(r"in place: |held map|after restoring|Full load|Exception|NOT ",l): out+=l+"\n"
open(O,"a",encoding="utf-8").write(out)
print("\n".join(l[:1500] if l.startswith("FRAMES") else l[:260] for l in out.splitlines()))
