"""27: how long broken pieces stand there twice, and how far the flying one is by then; by jumps of 0.02 s and in the run"""
from b23 import *
W2={"stand":"FireStand","cabin":"LogCabin"}
with Session("dbl",sorted(W2.values())) as S:
    T=S.T; T.spread(); layout(T,W2); T.spot(); R=Rec(S,None); R.begin(); ev=[]
    for a,k in W2.items():
        x,z,w=put(R,a,k); R.do(probe("Stand",x,z-w/2-3,0),"wait 1"); r=max(8,w/2+4); c=collapse(R,x,z,w/2+2)
        s=dens(R,a,x,z,r,c,14,.0); ev.append((a,x,z,r,s[1:] if False else s))
    R.do("wait 2"); R.finish()
    for a,x,z,r,s in ev:
        t0=s[0][0]; print(a,"in the run: loose pieces / still in the building",[("%+.2f"%(c-t0),sum(t.sort=="mesh" and "|" not in t.root and "Built" not in t.root for t in l),sum(t.sort=="mesh" and "Built" in t.root for t in l)) for c,l in s][:10])
        L=["set %s %s.Paused true"%(P,R.c)]; fs=[]
        for i in range(24):
            f=R.f/("d%s%02d.txt"%(a,i)); fs.append(f); L+=["set %s %s.T %.3f"%(P,R.c,t0-.1+.02*i),"set %s %s._camSnap true"%(P,S.M),"wait .15",probe("Drawn",x,z,r,f)]+(["shot d%s%02d"%(a,i)] if i in(6,9,12) else [])
        R.do(*L,timeout=90); shots(R.f,["d%s%02d"%(a,i) for i in(6,9,12)]); out=[]
        for i,f in enumerate(fs):
            l=ab.things(f.read_text(encoding="utf-8")); B=[t for t in l if t.root=="ForestOverlay_Building" and t.sort=="mesh"]; F=[t for t in l if t.root=="ForestOverlay_Part" and t.sort=="mesh"]
            m=[min([e2e.dist(q.p,t.p) for q in F if q.mesh==t.mesh and q.verts==t.verts] or [99]) for t in B]; m=[v for v in m if v<3]
            out.append(("%+.2f"%(-.1+.02*i),len(B),len(F),round(max(m or [0]),2)))
        print("  replay (t, in the building, flying, a flying one's furthest from its own):",out)
    T.stop(); print(S.f)
