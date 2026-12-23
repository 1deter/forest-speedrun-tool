"""hyw.py <suf>: WATCH hy, each moment's drawn list against the run's (scripts/all-blueprints.py's comparison)"""
from hy import *
import sys, importlib.util as u, collections
W=r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\gifted-turing-69ec77\scripts"; sys.path.insert(0,W)
m=u.spec_from_file_location("ab",W+r"\all-blueprints.py"); ab=u.module_from_spec(m); m.loader.exec_module(ab)
suf=sys.argv[1]; j=json.load(open("../out/hy.json")); T=j["T"]; ks=dict(map(tuple,json.load(open("../out/hy_k.json")))); pos=os.path.getsize(quick.LOG)
q(["select "+S,"restart "+S,"waitidle 20","tp 645 95.6 -700 180 0","wait 1"]); print(ask("~Rep Watch %s %s"%(j["f"].replace("\\","/"),S))[:90]); q(["~Rep At 0.1 FirstPerson 1","wait 6"])
L=[]
for k,(t,_) in enumerate(T):
    L+=["~Rep At %.3f FirstPerson 1"%t,"wait .7","shot hy_%s%d"%(suf,k),"wait .05"]
    if k in ks: L.append(PR+"Drawn %s %s 9 %s/%s.%s.%d.txt"%(C[ks[k]]+(D,ks[k],suf,k)))
q(L,100); say(["~Rep Stop"]); log(pos,r"xception|\[Error|not shown|Replay (parts|cards)",260)
for k,n in sorted(ks.items()):
    a,b=(ab.things(open("%s/%s.%s.%d.txt"%(D,n,w,k),encoding="utf-8").read()) for w in ("run",suf))
    d=[x for x in ab.differences(a,b) if x[0]!="layer"]; c=collections.Counter(x[0] for x in d); mv=[float(x[2].split()[0]) for x in d if x[0]=="moved"]
    print("%5.1f %-22s run %d replay %d %s max moved %.2f | %s"%(T[k][0],T[k][1],len(a),len(b),dict(c),max(mv or [0]),"; ".join("%s %s"%(x[0],x[1].mesh) for x in d if x[0] in("missing","too much"))[:150]))
