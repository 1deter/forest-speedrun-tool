"""the replay's half of s7w: paused at each sample, then played at 1x and half speed"""
from s7w import *
def pairs(a,b):
    """each run part with the nearest like it in the replay: list of (offset vector, turn)"""
    out=[]; by={}
    for q in b: by.setdefault((q.mesh,q.verts),[]).append(q)
    used=set()
    for q in a:
        c=[(ln(sub(q.p,o.p)),i,o) for i,o in enumerate(by.get((q.mesh,q.verts),[])) if (q.mesh,q.verts,i) not in used]
        if not c: out.append((None,None,q.mesh)); continue
        d,i,o=min(c,key=lambda v:v[0]); used.add((q.mesh,q.verts,i)); out.append((d,ab.turned(q,o),q.mesh))
    return out,len(b)-len(used)
def lerp(a,b,u): return tuple(p+(r-p)*u for p,r in zip(a,b))
def replay(R,boats):
    for B in boats:
        B.R=R; print("==",B.name); cam="get %s %s._replayCam.Camera.transform.position"%(P,R.S.M); T_="set %s %s.T %%.4f"%(P,R.c)
        R.do("set %s %s.Paused true"%(P,R.c),"set %s %s._camSnap true"%(P,R.S.M),T_%B.smp[0]["t"],"wait 1.2")
        L=[]; fs=[]; ix=range(0,len(B.smp),2)
        for i in ix:
            q=B.smp[i]; f=R.f/("%s_rep_%04d.txt"%(B.name,i)); fs.append(f); L+=["set %s %s._camSnap true"%(P,R.S.M),T_%q["tc"],"wait .08",cam,T_%q["t"],"wait .08",probe("Drawn",q["at"][0],q["at"][1],26,f)]
        cs=[vec(b) for b in R.do(*L,timeout=90) if b.cmd==cam]
        for i,f,c in zip(ix,fs,cs):
            q=B.smp[i]; a=[x for x in boat_parts(q["f"],B.root) if B.root in x.root]; pr,more=pairs(a,boat_parts(f,B.root)); ds=sorted(x[0] for x in pr if x[0] is not None)
            print("   t %.2f parts %d missing %s extra %d off median %.3f worst %.3f turned %.1f camera %.3f"%(q["t"],len(a),[x[2] for x in pr if x[0] is None and x[2] not in OWN],more,ds[len(ds)//2],ds[-1],max(x[1] for x in pr if x[0] is not None),ln(sub(c,q["cam"]))))
        for si,sp in((3,"1x"),(2,"half")):
            for k in B.runs:
                S_=B.smp[k:k+6]; R.do("set %s %s.Paused true"%(P,R.c),T_%(S_[0]["t"]-.02),"set %s %s._camSnap true"%(P,R.S.M),"wait .3","set %s %s.SpeedIndex %d"%(P,R.c,si)); B.c=S_[0]["at"]; line=[]
                for g in B.sample(6 if si==3 else 9,pre=["set %s %s.Paused false"%(P,R.c)],who="rep"):
                    lo=[x for x in S_ if x["t"]<=g["t"]]; hi=[x for x in S_ if x["t"]>g["t"]]
                    if not lo or not hi: continue
                    a,b=lo[-1],hi[0]; u=(g["t"]-a["t"])/(b["t"]-a["t"]); pa,pb=[[x for x in boat_parts(z["f"],B.root) if B.root in x.root and x.mesh not in OWN] for z in(a,b)]
                    if [x.mesh for x in pa]!=[x.mesh for x in pb]: line.append("other parts"); continue
                    want=[x._replace(p=lerp(x.p,y.p,u)) for x,y in zip(pa,pb)]; d,more=pairs(want,boat_parts(g["f"],B.root)); ds=sorted(x[0] for x in d if x[0] is not None)
                    lc=[x for x in S_ if x["tc"]<=g["tc"]]; hc=[x for x in S_ if x["tc"]>g["tc"]]; cm=-1
                    if lc and hc: cm=ln(sub(g["cam"],lerp(lc[-1]["cam"],hc[0]["cam"],(g["tc"]-lc[-1]["tc"])/(hc[0]["tc"]-lc[-1]["tc"]))))
                    line.append("%.2f: off %.3f/%.3f miss %d extra %d cam %.3f"%(g["t"],ds[len(ds)//2],ds[-1],sum(1 for x in d if x[0] is None),more,cm))
                print("   %s: "%sp+" | ".join(line))
        R.do("set %s %s.Paused true"%(P,R.c),"set %s %s.SpeedIndex 3"%(P,R.c))
        for name,tm in B.shots: R.do(T_%(tm+.006),"wait .6","shot rep_"+name,"wait .1")
        R.do("set %s %s._camView ThirdPerson"%(P,R.S.M))
        for name,tm in B.shots: R.do(T_%(tm+.006),"wait .9","shot third_"+name,"wait .1")
        R.do("set %s %s._camView FirstPerson"%(P,R.S.M))
        shots(R.f,[w+n for n,_ in B.shots for w in("rep_","third_")])
    sheet(R.f,[n for B in boats for n,_ in B.shots])
OWN=("default","new_modernaxe","polySurface1","HalfLog:HalfLog","SnowShoe_Right","SnowShoe_Left","Quad")
def sheet(f,n,w=640):
    from PIL import Image,ImageDraw
    h=w*9//16
    for k in range(0,len(n),4):
        m=n[k:k+4]; o=Image.new("RGB",(3*w,len(m)*h))
        for i,q in enumerate(m):
            for j,p in enumerate(("run","rep","third")):
                im=Image.open(f/("%s_%s.png"%(p,q))).convert("RGB").resize((w,h)); ImageDraw.Draw(im).text((8,30),p+" "+q,fill="yellow",stroke_width=2,stroke_fill="black"); o.paste(im,(j*w,i*h))
        o.save(f/("sheet_%d.jpg"%(k//4)),quality=85); print("  sheet",f/("sheet_%d.jpg"%(k//4)))
