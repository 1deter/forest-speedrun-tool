import sys; sys.argv[1:]=["b"]
from b23 import *
from br import breakit,pieces
with Session("raft2",["Raft"]) as S:
    T=S.T; T.spread(); layout(T,{"r":"Raft"}); T.spot(); R=Rec(S,None); x,z=642,-722; m=t.log.mark()
    n=lambda:[ (h,p) for h,p in near("BuildingHealth",x,z,4) if "FoodHolder" in str(G.run("get %s Transform.name"%h)[0].lines)]
    R.begin(); R.do(probe("Stand",x,z-9,0),"wait 1.2"); R.look("0",x,z,8); h,p=n()[0]
    breakit(R,"b",x,z,8,["call %s BuildingHealth.Collapse %.2f,%.2f,%.2f"%((h,)+tuple(p))]); print("holder left",n(),"raft",len(near("BuildingHealth",642.75,-724.9,1)))
    R.finish(); replay(R,"rep"); T.stop(); print("\n".join(l[25:300] for l in t.log.since(m).splitlines() if re.search("Replay (build|parts)|without|xception",l) and "Bridge #" not in l)); print(S.f)
