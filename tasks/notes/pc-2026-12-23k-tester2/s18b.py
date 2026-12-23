from s18 import *
import io,contextlib
W_=dict(SETS["b"],stand="FireStand")
def brief(R,tag):
    """one line a building: pieces, wrong ones by reason, the worst look"""
    buf=io.StringIO()
    for a in W_:
        qs=[q for q in R.at if q[0].startswith(a+"_") and "before" not in q[0]]; n=0; why=collections.Counter(); ex=None
        for q in qs:
            with contextlib.redirect_stdout(buf): p,b=pieces(R.f,"%s.run.txt"%q[0],"%s.%s.txt"%(q[0],tag),q[0],0)
            n+=len(p)
            for x in b: why[x[0] if x[0] in("material","layer","light") else "no such piece in the run"]+=1; ex=ex or (x if x[0]!="layer" else None)
        print("  %s %-8s pieces looked at %d, wrong %s %s"%(tag,a,n,dict(why),ex or ""),flush=True)
def samples(R,tag):
    for q in R.at: R.do("set %s %s.Paused true"%(P,R.c),"set %s %s._camSnap true"%(P,R.S.M),"set %s %s.T %.4f"%(P,R.c,q[4][0]+.004),"wait %s"%(.8 if "before" in q[0] else .3),probe("Drawn",q[1],q[2],q[3],R.f/("%s.%s.txt"%(q[0],tag))))
def flames(R,tag):
    q=[q for q in R.at if q[0]=="stand_0"][0]; s=play(R,q[4][0]-.3,q[1],q[2],q[3],5,.6,tag)
    for c,l in s: print("  %s %+.2f s from the break: flames %d, lights %d"%(tag,c-q[4][0],sum(t.sort=="particles" and "Fire" in t.mesh and "ForestOverlay" in t.root for t in l),sum(t.sort=="light" for t in l)))
    sheet(R,tag,5,cols=5,w=384)
if __name__=="__main__":
    with Session("s18b",sorted(set(W_.values()))) as S:
        T=S.T; T.spread(); layout(T,W_); T.spot(); R=Rec(S,None); R.begin()
        for a,k in W_.items():
            if a in T.plots: act(R,a,k)
        R.do("wait 5"); R.finish(); samples(R,"rep"); brief(R,"rep")
        ds=[]
        for q in R.at:
            if q[0].startswith("dead_"):
                a,b=[[t for t in ab.things((R.f/("%s.%s.txt"%(q[0],w))).read_text(encoding="utf-8")) if "stick_geo_temp2" in t.mesh] for w in("run","rep")]
                ds.append(round(max([min([e2e.dist(t.p,o.p) for o in b] or [9]) for t in a] or [0]),2))
        print("  deadfall sticks, furthest off in each look",ds)
        flames(R,"newway"); G.run("call %s %s.ToggleReplayCamera"%(P,S.M),"wait 1","set %s %s._replayBuildingSceneCfg.Value false"%(P,S.M),"call %s %s.ToggleReplayCamera"%(P,S.M),"wait 3","set %s %s._camView FirstPerson"%(P,S.M))
        try: flames(R,"oldway")
        finally: T.stop(); G.run("set %s %s._replayBuildingSceneCfg.Value true"%(P,S.M),errors_ok=True)
        print(S.f)
