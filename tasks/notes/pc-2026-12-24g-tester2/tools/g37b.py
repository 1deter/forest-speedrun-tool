"""g37.py : T-1588 37: logs into a holder, sticks into a blueprint, a log off a cabin; when each changes, run against replay"""
import sys; sys.argv[1:]=["x"]
from b23 import *
W={"rack":"DryingRackLite","cabin":"LogCabin"}
def sig(f): return collections.Counter((v.sort,v.mesh,v.mats) for v in ab.things(f.read_text(encoding="utf-8")) if v.sort=="mesh" and not v.root.startswith(SKIP) and "Bush" not in v.mesh)
def delta(a,b): return "+%d -%d %s"%(sum((b-a).values()),sum((a-b).values()),sorted({"%s:%s"%(k[1][:14],k[2][:14]) for k in ((b-a)+(a-b))})[:3])
with Session("g37b",sorted(set(W.values()))) as S:
    T=S.T; T.spread(); layout(T,W); T.spot(); R=Rec(S,None); ev=[]; R.begin()
    def step(label,x,z,r,line):
        fs=[R.f/("%s_%d.txt"%(label,i)) for i in range(4)]
        L=["wait .5",T.clock(),probe("Drawn",x,z,r,fs[0]),T.clock(),line]
        for f in fs[1:]: L+=[T.clock(),probe("Drawn",x,z,r,f)]
        q=R.do(*L); c=[float(e2e.parse_value(y.lines[0]).split()[0]) for y in q if y.cmd.startswith("get ") and "Elapsed" in y.cmd]
        b=[y for y in q if y.cmd==line]; s0=sig(fs[0]); print(label,"act %.3f..%.3f"%(c[1],c[2]),said(b[0])[:120] if b else "", "| run:",[("%+.3f"%(t-c[1]),delta(s0,sig(f))) for t,f in zip(c[2:],fs[1:])],flush=True); ev.append((label,x,z,r,c[1],c[2]))
    # the blueprint, only placed
    x,z=T.plots["rack"]; w=T.width["rack"]; r=w/2+3
    R.do(probe("Stand",x,z-4,0),"wait .8",probe("Make",W["rack"]),"wait .6",probe("Aim",x,z,4),"wait .2",probe("Place"),"wait .8",probe("Stand",x,z-w/2-3,0),"wait .7",probe("Away"),"wait .3")
    print([said(b)[:90] for b in R.do(probe("Away"))],G.run("type Craft_Structure")[0].lines[:2],(x,z)); h=near("Craft_Structure",x,z,14); print("blueprint",h[:2]); x,z=h[0][1][0],h[0][1][2]
    n=int(e2e.parse_value(R.do("get %s Craft_Structure._requiredIngredients.Count"%h[0][0])[0].lines[0])); ids=[e2e.parse_value(b.lines[0]) for b in R.do(*["get %s Craft_Structure._requiredIngredients[%d]._itemID"%(h[0][0],i) for i in range(n)])]; print("needs",ids)
    i=next((k for k,v in enumerate(ids) if str(v).split()[0]=="57"),0)
    for k in range(3): step("stick%d"%k,x,z,r,"call %s Craft_Structure.AddIngrendient_Actual %d true null"%(h[0][0],i))
    x,z,w=put(R,"cabin","LogCabin"); r=w/2+4; R.do(probe("Stand",x,z-w/2-3,0),"wait 1"); ch=near("BuildingHealthChunk",x,z,w/2+3); print("chunks",len(ch))
    for k,(hh,p) in enumerate(ch[:1]): step("off%d"%k,x,z,r,"call %s BuildingHealthChunk.Collapse %.2f,%.2f,%.2f"%((hh,)+tuple(p)))
    R.do("shot run_off","wait .1"); print("cubes in the run",sum(v.mesh.startswith("Cube") for v in ab.things((R.f/"off0_3.txt").read_text(encoding="utf-8"))))
    if not ch:
        hb=near("BuildingHealth",x,z,w/2+3); print("health",len(hb))
    R.finish()
    for a,x,z,r,c0,c1 in ev:
        o=[-.3]+[round(-.02+.01*i,2) for i in range(12)]; L=[]; fs=[]
        for i,d in enumerate(o):
            f=R.f/("%s_r%d.txt"%(a,i)); fs.append(f); L+=["set %s %s.Paused true"%(P,R.c),"set %s %s.T %.3f"%(P,R.c,c0+d),"wait %s"%(.6 if i==0 else .12),probe("Drawn",x,z,r,f)]
        R.do(*L); s0=sig(fs[0]); g=[(d,delta(s0,sig(f))) for d,f in zip(o,fs)]; g=[v for i,v in enumerate(g) if i==0 or v[1]!=g[i-1][1]]; print(a,"act within 0..%.3f"%(c1-c0),"replay:",g,flush=True)
    c0=ev[-1][4]; R.do("set %s %s.T %.3f"%(P,R.c,c0+.2),"wait .7","shot rep_off"); print("cubes in the replay",len(near("ForestOverlay_Part",x,z,1)) if 0 else ""); import n; n.pic("run_off","rep_off",cols=2,w=800,out="off_"+os.environ["V"])
    T.stop(); logs(); print(S.f)
