"""rep2.py <kind>...: repc.py for other kinds: hit twice, repaired whole, run against replay (jumps of 0.02 s and 1x)"""
import sys; KS=sys.argv[1:]; sys.argv[1:]=["x"]
from b23 import *
with Session("rep2",KS) as S:
    T=S.T; T.spread(); layout(T,{k:k for k in KS}); T.spot(); R=Rec(S,None); ev=[]; pl={}
    for a in KS: pl[a]=put(R,a,a)
    R.begin()
    for a in KS:
        x,z,w=pl[a]; r=w/2+4; R.do(probe("Stand",x,z-w/2-3,0),"wait 1"); hb=near("BuildingHealth",x,z,w/2+3)
        if not hb: print(a,"no BuildingHealth"); continue
        b=sorted(hb,key=lambda q:e2e.dist(q[1],(x,q[1][1],z)))[0][0]
        for i in (1,2): R.do(probe("Use",x,z,w/2+3,R.f/(a+".log")),"wait .6")
        print(a,(R.f/(a+".log")).read_text()[:110].replace("\n"," / "),[y.lines[-1][-22:] for y in R.do("get %s BuildingHealth.Hp"%b,quiet=True) if y.lines])
        cnt=lambda l:sum(v.sort=="mesh" and "ForestOverlay" not in v.root for v in l); n=12; L=["wait .5"]
        for i in range(n):
            if i==4: L.append("call %s BuildingHealth.RespawnBuilding"%b)
            L+=[T.clock(),probe("Drawn",x,z,r,R.f/("%s_%d.txt"%(a,i)))]
        q=R.do(*L); c=[float(e2e.parse_value(y.lines[0]).split()[0]) for y in q if y.cmd.startswith("get ")]
        m=[cnt(ab.things((R.f/("%s_%d.txt"%(a,i))).read_text(encoding="utf-8"))) for i in range(n)]; print("  run",[("%+.2f"%(p-c[4]),v) for p,v in zip(c,m)],flush=True); ev.append((a,x,z,r,c[4]))
    R.finish(); fc=lambda l:sum(v.sort=="mesh" and v.root=="ForestOverlay_Building" for v in l)
    for a,x,z,r,t0 in ev:
        L=[]; fs=[]
        for i in range(16):
            f=R.f/("%s_q%d.txt"%(a,i)); fs.append(f); L+=["set %s %s.Paused true"%(P,R.c),"set %s %s.T %.3f"%(P,R.c,t0-.12+.02*i),"wait .15",probe("Drawn",x,z,r,f)]
        R.do(*L); print(a,"jumps",[fc(ab.things(f.read_text(encoding="utf-8"))) for f in fs]); s=play(R,t0-.2,x,z,r,30,.0,a,False); o=[("%+.3f"%(p-t0),fc(l)) for p,l in s]; print("  1x",[v for i,v in enumerate(o) if i==0 or v[1]!=o[i-1][1]],flush=True)
    T.stop(); logs()
