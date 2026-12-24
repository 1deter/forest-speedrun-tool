"""rx.py <tag>: does leaving the replay of a run with four repairs throw? one cabin, hits, RespawnBuilding x4, WATCH, ESC, twice"""
from br import *
with Session("rx"+sys.argv[1],["LogCabin"]) as S:
    T=S.T; T.spread(); layout(T,{"c":"LogCabin"}); T.spot(); R=Rec(S,None); x,z,w=put(R,"c","LogCabin"); TG="call %s %s.ToggleReplayCamera"%(P,S.M)
    ex=lambda l:print("  %-22s"%l,sum("xception" in y for y in open(e2e.LOG,encoding="utf-8",errors="replace")),flush=True)
    hit=lambda:R.do(probe("Use",x,z,w/2+3,R.f/"c.log"),"wait .8",quiet=True); pick=lambda:sorted(near("BuildingHealth",x,z,8),key=lambda q:e2e.dist(q[1],(x,q[1][1],z)))[0][0]
    ex("start"); R.begin(); R.do(probe("Stand",x,z-w/2-4,0),"wait 1")
    for k in range(4): hit(); hit(); b=pick(); R.do("call %s BuildingHealth.RespawnBuilding"%b,"wait 2.5"); ex("repair %d"%k)
    R.finish(); R.at=[]; ex("in the replay")
    for k in range(3): G.run(TG,"wait 4"); ex("switched, on "+G.get(P,S.M+"._camOn"))
    T.stop(); print("\n".join(l[:200] for l in open(e2e.LOG,encoding="utf-8",errors="replace").read().split("\n") if "xception" in l))
