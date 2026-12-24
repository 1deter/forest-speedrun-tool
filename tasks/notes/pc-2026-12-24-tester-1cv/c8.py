"""c8.py <tag>: T-1588 32 and 35. A base, ten lit fires and a large cabin from before the run; what SceneWatch's readings cost"""
from br import *
W_={"f0":"Platform","cab2":"LogCabin"}; W_.update({k:k for k in ab.BASE if k not in("Platform",)})
ab.LARGE=18.; ab.SMALL=8.
def spent(R,l): print("  %-34s %s"%(l,said(R.do("call static:ForestOverlay.Game.SceneWatch Spent",quiet=True)[0])),flush=True)
with Session("c8"+sys.argv[1],sorted(set(W_.values())|{"Fire"})) as S:
    T=S.T; T.spread(); layout(T,W_); fx,fz=T.plots["f0"]
    for i in range(10): T.plots["f%d"%i]=(fx+3*(i%5)-6,fz+3*(i//5)-1.5); T.width["f%d"%i]=2.; W_["f%d"%i]="Fire"
    import math; print("  from the fires, m:",sorted((round(math.hypot(x-fx,z-fz)),a) for a,(x,z) in T.plots.items())[10:],flush=True)
    T.spot(); R=Rec(S,None); t0=time.time()
    for a in T.plots: put(R,a,W_[a])
    print("  built %d in %.0f s"%(len(T.plots),time.time()-t0),flush=True)
    G.run("capture c8base","waitidle 40","wait 1")
    fs=[h for h,p in near("Fire2",fx,fz,12)]; print("  fires",len(fs))
    cx,cz=T.plots["cab2"]; w=T.width["cab2"]
    for n in range(3):
        G.run(*["call %s Fire2.Action_LightFire"%h for h in fs],errors_ok=True); G.run("wait 5.5")
        print("  lit", [G.run("get %s Fire2.Lit"%h,errors_ok=True)[0].lines[-1:] for h in fs[:1]])
        R.begin(); spent(R,"run %d: up to its start"%n); R.do(probe("Stand",fx,fz-6,0)); R.do("wait 3"); spent(R,"first 3 s beside the fires")
        R.do("wait 10"); spent(R,"10 s more"); R.do(probe("Stand",cx,cz-w/2-4,0),"wait 6"); spent(R,"to the cabin, 6 s")
        if n==2:
            c=collapse(R,cx,cz,w/2+2) or collapse(R,cx,cz,w/2+3,"BuildingHealthChunk"); print("  ",c); R.do(*c,"wait .5"); spent(R,"the cabin breaks, 0.5 s")
            for k in range(4): R.do("wait 15"); spent(R,"after it, 15 s")
        else: R.do("wait 10"); spent(R,"10 s more")
        R.finish(); R.at=[]; R.do('call %s %s.ToggleReplayCamera'%(P,S.M),'wait 2')
    T.stop(); logs()
