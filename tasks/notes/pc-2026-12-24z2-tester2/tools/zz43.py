"""T-1588 43: SEL=alias:Kind,... each broken by Collapse; every flying piece compared"""
import sys; sys.argv[1:]=["b"]
from b23 import *
from br import breakit,pieces
W=dict(q.split(":") for q in os.environ["SEL"].split(","))
with Session("z43",sorted(set(W.values()))) as S:
    T=S.T; A.reach=90; T.spread(); layout(T,W); T.spot(); R=Rec(S,None); pl={a:put(R,a,k) for a,k in W.items() if a in T.plots}
    R.begin()
    for a,(x,z,w) in pl.items():
        r=w/2+6; R.do(probe("Stand",x,z-w/2-4,0),"wait .9")
        b=near("BuildingHealth",x,z,w/2+float(os.environ.get("RAD","2"))); b=[q+(str(G.run("get %s Transform.name"%q[0])[0].lines),) for q in b]; b=[q for q in b if os.environ.get("NM","") in q[2]]; p=min(b,key=lambda q:abs(q[1][0]-x)+abs(q[1][2]-z)) if b else None; print(a,[q[2][18:50] for q in b],"break",p and p[2],flush=True)
        c=["call %s BuildingHealth.Collapse %.2f,%.2f,%.2f"%((p[0],)+tuple(p[1]))] if p else collapse(R,x,z,w/2+3,"BuildingHealthChunk"); breakit(R,a,x,z,r,c)
    R.finish(); replay(R,"rep"); T.stop(); logs() if os.environ.get("LOG") else None; print(S.f)
