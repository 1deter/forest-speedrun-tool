"""breaking things: aliases on their own plots, samples round the break, piece-by-piece comparison"""
from s7 import *
W=[(-1)]
SKIP=("Pooling","char","tortoise","Nature","squirrel","rabbit","Terrain","bird","lizard","Lizard")
def layout(T,want):
    """want: {alias: kind}. a plot of its own for each"""
    kinds={k[0]:k for k in ab.kinds_of((T.folder/"kinds.txt").read_text(encoding="utf-8"))}
    h=[tuple(round(float(v),2) for v in l.split("|")) for l in (T.folder/"heights.txt").read_text(encoding="utf-8").splitlines()]
    ks=[(a,kinds[k][1],kinds[k][2],kinds[k][3]) for a,k in want.items()]
    T.plots=ab.plots(h,ks,T.centre,6); T.width={k[0]:k[3] for k in ks}
    miss=[a for a in want if a not in T.plots]; print("  plots",len(T.plots),"no place:",miss,flush=True)
def put(R,alias,kind):
    T=R.T; x,z=T.plots[alias]; w=T.width[alias]
    R.do(probe("Stand",x,z-4,0),"wait 0.8",probe("Make",kind),"wait 0.6",probe("Aim",x,z,4),"wait 0.2",probe("Place"),probe("Stand",x,z-w/2-5,0),"wait 0.8",probe("Build",x,z,max(9.0,w/2+3)),"wait 1",probe("Away"))
    return x,z,w
def pieces(f,run,rep,label,t):
    a,b=[ab.things((f/n).read_text(encoding="utf-8")) for n in(run,rep)]
    parts=[p for p in b if p.root.startswith("ForestOverlay_Part")]
    flies=[p for p in a if "|" not in p.root]; used=set(); bad=[]; far=0
    for p in parts:
        c=[(e2e.dist(p.p,q.p),i) for i,q in enumerate(a) if i not in used and q.sort==p.sort and q.mesh==p.mesh and q.verts==p.verts and e2e.dist(p.p,q.p)<=1.0 and (p.sort!="mesh" or all(abs(abs(m)-abs(n))<=.03*max(abs(m),.05) for m,n in zip(p.s,q.s)))]
        same=[x for x in c if a[x[1]].mats==p.mats] or c
        if not same: bad.append((p.sort,p.mesh,p.verts,p.mats[:40],[round(v,2) for v in p.s],[round(v,2) for v in p.p])); continue
        d,i=min(same); used.add(i); far=max(far,d)
        if a[i].mats!=p.mats: bad.append(("material",p.mesh,p.mats[:50],"run "+a[i].mats[:50]))
        if a[i].layer!=p.layer: bad.append(("layer",p.mesh,p.layer,a[i].layer))
    ds=[d for d in ab.differences(a,b) if not d[1].root.startswith(SKIP) and "Bush" not in d[1].mesh]
    print("  %-22s t %7.2f parts %3d, wrong %d, furthest %.2f m | all: %s"%(label,t,len(parts),len(bad),far,ab.line_of(ds)[:260] or "same"),flush=True)
    for q in bad[:6]: print("        BAD",q)
    return parts,bad
def compare(R,tag):
    n=w=0
    for (label,x,z,rad,c,shot) in R.at:
        p,b=pieces(R.f,"%s.run.txt"%label,"%s.%s.txt"%(label,tag),label,c[1]); n+=len(p); w+=len(b)
    print("  == %s: %d flying pieces looked at, %d wrong"%(tag,n,w),flush=True)
def replay(R,tag,only=None):
    keep=R.at
    if only: R.at=[a for a in R.at if only(a[0])]
    for (label,x,z,rad,c,shot) in R.at:
        R.do("set %s %s.Paused true"%(P,R.c),"set %s %s._camSnap true"%(P,R.S.M),"set %s %s.T %.4f"%(P,R.c,c[0]+.004),"wait 0.8",probe("Drawn",x,z,rad,R.f/("%s.%s.txt"%(label,tag))),*(["shot %s_%s"%(tag,label),"wait 0.15"] if shot else []))
    shots(R.f,["%s_%s"%(tag,a[0]) for a in R.at if a[5]]); compare(R,tag); R.sheet(tag); R.at=keep
def gone(R,x,z,rad): return not near("BuildingHealth",x,z,rad)
def collapse(R,x,z,rad,name="BuildingHealth"):
    b=near(name,x,z,rad); return ["call %s %s.Collapse %.2f,%.2f,%.2f"%((h,name)+tuple(p)) for h,p in b[:1]]
AFTER=(("a",.12),("b",.3),("c",.8),("d",1.5))
def breakit(R,label,x,z,rad,lines):
    L=list(lines)
    for k,a in AFTER: L+=["wait %s"%a,R.T.clock(),probe("Drawn",x,z,rad,R.f/("%s_%s.run.txt"%(label,k))),"shot run_%s_%s"%(label,k)]
    r=R.do(*L); c=[float(e2e.parse_value(b.lines[0]).split()[0]) for b in r if b.cmd.startswith("get ") and "Elapsed" in b.cmd]
    for (k,a),v in zip(AFTER,c): R.at.append(("%s_%s"%(label,k),x,z,rad,[v,v],True))
def logs():
    for l in open(r"C:\ForestCopies\2\BepInEx\LogOutput.log",encoding="utf-8",errors="replace"):
        if "Replay buildings" in l or "Exception" in l or "is not shown" in l or "Replay parts" in l: print("  LOG",l.strip()[:260])
