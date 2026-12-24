"""repc.py: a cabin repaired whole, frame by frame in the run and in the replay"""
from b23 import *
with Session("repc",["LogCabin"]) as S:
    T=S.T; T.spread(); layout(T,{"cabin":"LogCabin"}); T.spot(); R=Rec(S,None); x,z,w=0,0,0; x,z,w=put(R,"cabin","LogCabin"); R.begin(); r=w/2+4; hit=lambda:R.do(probe("Use",x,z,w/2+3,R.f/"c.log"),"wait .8"); R.do(probe("Stand",x,z-w/2-3,0),"wait 1");hit();hit(); print((R.f/"c.log").read_text()[:200])
    pick=lambda:sorted(near("BuildingHealth",x,z,8),key=lambda q:e2e.dist(q[1],(x,q[1][1],z)))[0][0]; b=pick(); print("health",b,R.do("get %s Transform.root.name"%b,"get %s BuildingHealth.Hp"%b,"get %s BuildingHealth._maxHP"%b,"get %s BuildingHealth._type"%b,quiet=True)); ev=[]
    for k in range(2):
        n=14; L=["wait .5"]
        for i in range(n):
            if i==4: L.append("call %s BuildingHealth.RespawnBuilding"%b)
            L+=[T.clock(),probe("Drawn",x,z,r,R.f/("r%d_%d.txt"%(k,i)))]
        q=R.do(*L); c=[float(e2e.parse_value(y.lines[0]).split()[0]) for y in q if y.cmd.startswith("get ")]; m=[sum(v.sort=="mesh" and "LogCabin" in v.root for v in ab.things((R.f/("r%d_%d.txt"%(k,i))).read_text(encoding="utf-8"))) for i in range(n)]; print("run",k,[("%.3f"%a,v) for a,v in zip(c,m)]); ev.append((c[4],c)); hit(); hit(); b=pick()
    R.finish()
    for t0,c in ev:
        o=[]
        for i in range(16):
            f=R.f/"q.txt"; f.exists() and f.unlink(); R.do("set %s %s.Paused true"%(P,R.c),"set %s %s.T %.3f"%(P,R.c,t0-.12+.02*i),"wait .15",probe("Drawn",x,z,r,f)); o.append(("%+.2f"%(-.12+.02*i),sum(v.sort=="mesh" and v.root=="ForestOverlay_Building" for v in ab.things(f.read_text(encoding="utf-8")))))
        print("replay jumps",o); s=play(R,t0-.2,x,z,r,30,.0,"rp",False); o=[("%+.3f"%(a-t0),sum(v.sort=="mesh" and v.root=="ForestOverlay_Building" for v in l)) for a,l in s]; print("replay 1x",[v for i,v in enumerate(o) if i==0 or v[1]!=o[i-1][1]])
    T.stop()
