"""21, 23 (two fires), 27: run pictures, dense samples, then the replay at 1x across each break"""
from s18 import *
WANT={"stand":"FireStand","f1":"Fire","cabin":"LogCabin"}
def dense(R,label,x,z,rad,lines,shots_at=(1,4,8)):
    L=list(lines)
    for k in range(17):
        L+=["wait %s"%(.05 if k<2 else .16 if k<16 else 5),R.T.clock(),probe("Drawn",x,z,rad,R.f/("%s_%d.run.txt"%(label,k)))]+(["shot run_%s_%d"%(label,k)] if k in shots_at else [])
    r=R.do(*L); c=[float(e2e.parse_value(b.lines[0]).split()[0]) for b in r if b.cmd.startswith("get ") and "Elapsed" in b.cmd]
    for k,v in enumerate(c): R.at.append(("%s_%d"%(label,k),x,z,rad,[v,v],k in shots_at))
def fl(l): return (sum(t.sort=="particles" and "Fire" in t.mesh for t in l),sum(t.mesh=="Smoke" for t in l),sum(t.sort=="light" for t in l))
def twice(l):
    B=[t for t in l if t.root=="ForestOverlay_Building" and t.sort=="mesh"]; F=[t for t in l if t.root=="ForestOverlay_Part"]
    return sum(any(p.mesh==t.mesh and p.verts==t.verts and e2e.dist(p.p,t.p)<.6 for p in F) for t in B),len(B),sum(t.sort=="mesh" for t in F)
if __name__=="__main__":
    with Session("b27",sorted(set(WANT.values()))) as S:
        T=S.T; T.spread(); layout(T,WANT); T.plots["f2"]=(T.plots["f1"][0]+2.5,T.plots["f1"][1]); T.width["f2"]=T.width["f1"]
        T.spot(); R=Rec(S,None); R.begin(); pl={}
        for a in ("stand","f1","cabin"):
            k=WANT[a]; x,z,w=put(R,a,k)
            if a=="f1": put(R,"f2","Fire")
            R.do(probe("Stand",x,z-w/2-3,0),"wait .7"); r=max(8,w/2+4)
            if a!="cabin":
                fs=near("Fire2",x,z,w/2+3.5); print(a,"fires",fs)
                for h,p in fs: R.do("call %s Fire2.Action_LightFire"%h)
                R.do("wait 6")
            R.look(a+"_before",x,z,r); pl[a]=(x,z,r)
            c=collapse(R,x,z,1.1 if a=="f1" else w/2+2) or collapse(R,x,z,w/2+3,"BuildingHealthChunk"); print("  ",a,c,flush=True); dense(R,a,x,z,r,c)
        R.finish(); at={q[0]:q for q in R.at}
        for a,(x,z,r) in pl.items():
            t0=at[a+"_0"][4][0]; n=[i for i in range(17)]
            print("==",a,"break at about %.2f"%t0); print("  run    ",[("%.2f"%(at["%s_%d"%(a,i)][4][0]-t0),)+fl(ab.things((R.f/("%s_%d.run.txt"%(a,i))).read_text(encoding="utf-8"))) for i in n])
            s=play(R,t0-.35,x,z,r,45,.0,"fine_"+a,False); print("  fine 1x (t, twice, building, pieces, flames):",[("%.3f"%(c-t0),)+twice(l)+fl(l) for c,l in s])
            s=play(R,t0-1.2,x,z,r,18,.17,"slow_"+a); print("  1x flames",[("%.2f"%(c-t0),)+fl(l) for c,l in s]); sheet(R,"slow_"+a,18,6,480)
            s=play(R,t0+6,x,z,r,1,.2,"late_"+a,False); print("  +6 s",[(round(c-t0,2),)+fl(l) for c,l in s]); s=play(R,t0-2,x,z,r,1,.3,"back_"+a,True); print("  back before",[(round(c-t0,2),)+fl(l)+twice(l) for c,l in s])
        from PIL import Image
        for a in pl:
            n=["run_%s_before"%a]+["run_%s_%d"%(a,i) for i in (1,4,8)]; o=Image.new("RGB",(4*480,270))
            for i,q in enumerate(n): o.paste(Image.open(R.f/(q+".png")).convert("RGB").resize((480,270)),(i*480,0))
            o.save(R.f/("run_%s.jpg"%a),quality=80)
        T.stop(); logs(); print(S.f)
