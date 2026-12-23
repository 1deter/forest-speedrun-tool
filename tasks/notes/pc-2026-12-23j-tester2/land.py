"""a walk on level ground: how far the replay's camera is from the run's"""
from s7wr import *
with Session("land",[]) as S:
    T=S.T; x,_,z=G.pos(); T.centre=T.gate=(round(x),round(z)); T.width={}; T.plots={}; T.spot(); R=Rec(S,None); R.begin()
    B=Boat(R,"walk",0,""); B.c=(x,z); B.root="-"
    R.do(probe("Stand",x,z,0),"wait 1.5"); B.smp+=B.sample(14,"walk",["axis Vertical .4 1.5","wait .4"]); shots(R.f,["run_walk"]); R.at=[]; R.finish()
    for q in B.smp[::3]:
        r=R.do("set %s %s.Paused true"%(P,R.c),"set %s %s.T %.4f"%(P,R.c,q["tc"]),"set %s %s._camSnap true"%(P,S.M),"wait .3","get %s %s._replayCam.Camera.transform.position"%(P,S.M)); print("  t %.2f camera off by"%q["t"],[round(v,3) for v in sub(vec(r[-1]),q["cam"])],"moved",round(ln(sub(q["cam"],B.smp[0]["cam"])),2))
    T.stop()
