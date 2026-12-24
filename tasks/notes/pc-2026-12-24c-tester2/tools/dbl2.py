"""dbl2.py: T-1588 34. pieces once: stand, cabin, noose, church (over 350 meshes); jumps of 0.02 s round the break"""
from b23 import *
W2={"stand":"FireStand","cabin":"LogCabin","noose":"TrapRope","church":"Church"}
if len(sys.argv)>1: W2={k:v for k,v in W2.items() if k in sys.argv[1:]}
key=lambda t:(t.mesh,t.verts)
with Session("dbl2",sorted(W2.values())) as S:
    T=S.T; T.spread(); layout(T,W2); T.spot(); R=Rec(S,None); R.begin(); ev=[]
    for a,k in W2.items():
        if a not in T.plots: continue
        x,z,w=put(R,a,k); R.do(probe("Stand",x,z-w/2-3,0),"wait 1"); r=max(8,w/2+4)
        if a=="noose": q=near("trapTrigger",x,z,r); R.do(*["call %s trapTrigger.SprungTrap"%i[0] for i in q[:1]],"wait 3")
        c=collapse(R,x,z,w/2+2) or collapse(R,x,z,w/2+3,"BuildingHealthChunk"); print("  ",a,c,flush=True); s=dens(R,a,x,z,r,c,14,.0); ev.append((a,x,z,r,s))
    R.do("wait 2"); R.finish()
    for a,x,z,r,s in ev:
        t0=s[0][0]; print("==",a,"run: loose / in the building",[("%+.2f"%(c-t0),sum(t.sort=="mesh" and "|" not in t.root and "Built" not in t.root for t in l),sum(t.sort=="mesh" and "Built" in t.root for t in l)) for c,l in s][:8])
        out=[]; L=["set %s %s.Paused true"%(P,R.c)]; fs=[]
        for i in range(30):
            f=R.f/("d%s%02d.txt"%(a,i)); fs.append(f); L+=["set %s %s.T %.3f"%(P,R.c,t0-.3+.02*i),"set %s %s._camSnap true"%(P,S.M),"wait .15",probe("Drawn",x,z,r,f)]
        R.do(*L,timeout=120)
        def tally(l):
            B=[t for t in l if t.root=="ForestOverlay_Building" and t.sort=="mesh"]; F=[t for t in l if t.root=="ForestOverlay_Part" and t.sort=="mesh"]; return len(B),len(F),twice(l)[0]
        full=0
        for i,f in enumerate(fs): v=tally(ab.things(f.read_text(encoding="utf-8"))); out.append(("%+.2f"%(-.3+.02*i),)+v)
        last=None
        print("  jumps (t, building, flying, twice):",[o for i,o in enumerate(out) if i in(0,len(out)-1) or o[1:]!=out[i-1][1:]])
        q=play(R,t0-.3,x,z,r,40,.0,"p"+a,False); o=[("%+.3f"%(c-t0),)+tally(l) for c,l in q]; print("  1x:",[v for i,v in enumerate(o) if i in(0,len(o)-1) or v[1:]!=o[i-1][1:]])
    T.stop(); logs(); print(S.f)
