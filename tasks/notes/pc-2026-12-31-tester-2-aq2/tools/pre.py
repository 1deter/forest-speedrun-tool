import re, json, math
from PIL import Image, ImageStat, ImageChops
s=r.shared("side_by_side"); x=r.shared("replays"); d=r.shared("14_cave_doors"); RU=s.runner(r); TOG="call %s._clock.TogglePause"%RU
CASE=(728,607); FLARE=(747,622); KEEP=r.folder/"aq2.json"; UT="get static:UnityEngine.Time "
def lum(n): return [round(v,1) for v in ImageStat.Stat(Image.open(r.folder/(n+".png")).convert("RGB")).mean]
def diff(a,c): return [round(v,2) for v in ImageStat.Stat(ImageChops.difference(*[Image.open(r.folder/(n+".png")).convert("RGB") for n in (a,c)])).mean]
def errs(m): return [l[:230] for l in r.said(m).splitlines() if ("[Error" in l or "Exception" in l or "[Warning" in l) and "SteamAPI" not in l]
def vals(*l): return [s.value(q) if not q.error else "ERR "+q.error[:80] for q in g.run(*l,errors_ok=True)]
def keep(**k):
    o=json.loads(KEEP.read_text()) if KEEP.exists() else {}; o.update(k); KEEP.write_text(json.dumps(o)); return o
def zone(h): return vals("get %s GreebleZone.currentlyVisible"%h,"get %s GreebleZone.MpSync"%h)
def zones(): return {n:zone(keep()[n]) for n in ("case","flare")}
def st(): return dict(zip(("T","behind","scale","time","silent","paused"),vals("get %s._clock.T"%RU,"get %s._lightBehind"%RU,UT+"timeScale",UT+"time","get static:ForestOverlay.Game.WorldPace Silent","get %s._clock.Paused"%RU)))
def jump(t): return ("set %s._clock.T %.4f"%(RU,t),"set %s._camSnap true"%RU)
def world(secs,every=0.1):
    """Game time given to a paused replay from now on: [(real s, timeScale, game time)] -> total and when it last ran."""
    n=int(secs/every); q=g.run(*([UT+"realtimeSinceStartup",UT+"timeScale",UT+"time","wait %.2f"%every]*n),timeout=secs*4+60); q=[s.value(a) for a in q if a.cmd.startswith("get")]
    f=lambda v: float(v.split()[0]); rows=[tuple(map(f,q[i:i+3])) for i in range(0,len(q),3)]; last=[a[0] for a in rows if a[1]>0]
    return "game time given %.2f s, last ran at %.2f s of %.2f watched"%(rows[-1][2]-rows[0][2],(last[-1]-rows[0][0]) if last else 0,rows[-1][0]-rows[0][0])
def inst(h,most=10):
    n=int(vals("get %s GreebleZone.InstanceCount"%h)[0] or 0); out=[]
    for i in range(min(n,most)):
        a=vals("get %s GreebleZone.instances[%d]"%(h,i),"get %s GreebleZone.instances[%d].transform.position"%(h,i),"get %s GreebleZone.InstanceData[%d].Destroyed"%(h,i)); out.append(a)
    return n,out
BZ=(1048.4,57.11,521.65)
def closed(metres=60): return s.nearest(r,"SuitCase",metres)
def look_at(p,back,pitch): g.run("tp %.2f %.2f %.2f 270"%(p[0]+back,p[1]+1.5,p[2]),"wait 1.2",*s.tilt(pitch)); g.run("wait 0.4")
def parts(root):
    q=g.run("inspect %s"%root,errors_ok=True)[0]; return {w:("inactive" not in l) for l in q.lines for w in ("trigger","Interior","LidAnim") if " %s "%w in l or l.strip().endswith(" "+w)},[re.search(r"parent (#-?\d+)",l).group(1) for l in q.lines if "parent #" in l]
YB=(1048.9,49.11,519.05)
def fresh():
    q=g.run("restore e2e-tap-s0 load","wait 3",timeout=200); show("full load of s0:",(q[0].error or " | ".join(q[0].lines))[:120],d.here(r)); refind()
def refind():
    q=g.run("type GreebleZone all max=6000",timeout=120)[0]; o={}
    for l in q.lines:
        h=re.match(r"\s*(#-?\d+)",l); p=s.PLACE.search(l)
        if not (h and p): continue
        p=tuple(float(v) for v in p.groups())
        for n,a,w in (("case",(728.11,607.38),"SuitcaseReal"),("flare",(746.86,622.22),"FlareCase"),("b",(1048.4,521.65),"SuitcaseReal"),("c",(955.47,-607.48),"SuitcaseReal")):
            if w in l and math.hypot(p[0]-a[0],p[2]-a[1])<1: o[n]=h.group(1)
    keep(**o); return o
def zz(): k=keep(); return {n:vals("get %s GreebleZone.currentlyVisible"%k[n])[0] for n in ("case","flare","b","c")}
def stuff(p,metres=1.6):
    """what stands within `metres` of a place (not the player's own), active"""
    q=g.run("type Transform 12 max=3000",errors_ok=True)[0]; out=[]
    for l in q.lines:
        a=s.PLACE.search(l)
        if a and e2e.dist(tuple(float(v) for v in a.groups()),p)<metres and "player/" not in l: out.append(re.sub(r"\s+"," ",l.strip()).split(" (")[0].split("/",2)[-1] if "Pool_" in l else re.sub(r"\s+"," ",l.strip())[:90])
    return out
def bend(tag,at=(456.7,76.8,109.6)):
    """the sapling's own bending script nearest to `at`"""
    for h,p in s.nearest(r,"touchBendingCollisionGS",16)[:2]: show(tag,h,p,vals(*["get %s touchBendingCollisionGS.%s"%(h,k) for k in ("intialTouchForce","timer","touched")]))
def end(): x.leave(r)
def sap(tag):
    q=g.run("type touchBendingCollisionGS all max=6000",timeout=60)[0]
    for l in q.lines:
        h=re.match(r"\s*(#-?\d+)",l); p=s.PLACE.search(l)
        if h and p:
            p=tuple(float(v) for v in p.groups())
            if math.hypot(p[0]-448.7,p[2]-111.2)<1.5: show("  ",tag,h.group(1),p,vals(*["get %s touchBendingCollisionGS.%s"%(h.group(1),k) for k in ("intialTouchForce","timer","touched")]))
P4=(974.63,62.34,-593.71)
def case4():
    h,p=min(closed(40),key=lambda z:e2e.dist(z[1],P4)); return h,p,parts(h)[1][0]
def items(root):
    q=g.run("inspect %s"%root,errors_ok=True)[0]; return [re.sub(r"\s+"," ",l.strip())[:110] for l in q.lines[1:]]
def mine(tag):
    k=keep(); root=k.get("p4r"); c,o=inst(k["c"]); a=[z for z in o if e2e.dist(e2e.parse_vec(z[1]) if "ERR" not in str(z[1]) else (0,0,0),P4)<4]
    show(tag,"zone",zone(k["c"]),"count",c,"the case:",a); 
    for z in a: show("   parts",parts(z[0].split()[0])[0],"same object:",z[0].split()[0]==root)
def tree(root):
    """every child under the case: name and whether it is drawn"""
    q=g.run("type Transform 8 all max=3000",errors_ok=True)[0]; return q
def inside(root):
    def kids(h):
        q=g.run("inspect %s"%h,errors_ok=True)[0]; on=False; o=[]
        for l in q.lines:
            if "children (" in l: on=True; continue
            z=re.match(r"\s*(#-?\d+) (.*)",l)
            if on and z: o.append((z.group(1),re.sub(r"\s+"," ",z.group(2))))
        return o
    i=[h for h,n in kids(root) if n.startswith("Interior")]; out=[]
    for h,n in (kids(i[0]) if i else []):
        out.append(n[:60]); out+=["  "+m[:75] for _,m in kids(h)]
    return out
def lid(root):
    q=[h for h in re.findall(r"(#-?\d+)  ?LidAnim"," ".join(g.run("inspect %s"%root)[0].lines))]; return vals("get %s Transform.GetChild 0"%q[0]) and vals(*["inspect %s"%q[0]]) if 0 else (q[:1] and [l.strip()[:90] for l in g.run("inspect %s"%q[0])[0].lines if "rotation" in l or "children" in l])
def near_items(m=1.3):
    root=keep()["p4r"]; p=e2e.parse_vec(vals("get %s Transform.position"%root)[0]); pl=d.here(r); return sorted(re.sub(r"\s+"," ",re.sub(r" [\d.]+ m$","",l.strip()))[-95:] for K in ("PickUp",) for l in g.run("type %s 9 max=200"%K)[0].lines if s.PLACE.search(l) and e2e.dist(tuple(float(v) for v in s.PLACE.search(l).groups()),p)<m)
def sub(root):
    for l in g.run("inspect %s"%root)[0].lines:
        z=re.search(r"(#-?\d+) (SuitCaseSpawnPos)",l)
        if z: return [n.strip()[:90] for n in g.run("inspect %s"%z.group(1))[0].lines[-3:]]
def snap(tag):
    root=keep()["p4r"]; r.shot(tag); a=(vals("get %s Transform.position"%root,"get %s GameObject.activeInHierarchy"%root),parts(root)[0],near_items()); show(tag,zone(keep()["c"]),*a); show("   ",[z for z in inside(root) if not z.startswith("  ")],sub(root)[-1]); return a
Y3=(1052.84,49.21,521.88)
def solid(root):
    """the suitcase as it lies: place, turn, body, its solid box"""
    return vals("get %s Transform.position"%root,"get %s Transform.eulerAngles"%root,"get %s Rigidbody.isKinematic"%root,"get %s BoxCollider.enabled"%root,"get %s GameObject.activeInHierarchy"%root)
def cases(z="b"):
    """every suitcase of the zone: root, name, place, what is on"""
    o=[]
    for a in inst(keep()[z],12)[1]:
        if "ERR" in str(a[0]) or a[0]=="null": continue
        h=a[0].split()[0]; o.append((h,a[0].split("/")[-1][-32:],a[1],parts(h)[0]))
    return o
def rel(m,w="Replay"): return [l.split("] ",1)[-1][:230] for l in r.said(m).splitlines() if w in l]
def shoved(m): return [l.split("] ",1)[-1][:230] for l in r.said(m).splitlines() if "from where the run opened it" in l]
SP=(1041.73,49.20,522.62)
M="static:TheForest.Utils.Scene GreebleZonesManager._greebleZonesData[%d]"; ID=735
def mg(i=ID): 
    v=vals("get static:UnityEngine.Time realtimeSinceStartup",*["get "+M%i+"._instancesState[%d]"%j for j in range(8)],"get "+M%i+"._seed"); return v[0].split()[0],",".join(str(a)[:9] for a in v[1:9]),v[9]
def zn(m=60,w="SuitcaseReal 3"):
    q=g.run("type GreebleZone %d max=60"%m,errors_ok=True)[0]; return [(h.group(1),l.split("  ")[1][-34:]) for l in q.lines for h in [re.match(r"\s*(#-?\d+)",l)] if h and w in l]
def zd(h):
    P="get %s GreebleZone."%h
    v=vals(P+"currentlyVisible",P+"nextVisible",P+"scheduledSpawnIndex",P+"Data._seed",P+"Data.GZMid",*[P+"Data._instancesState[%d]"%j for j in range(8)]); i=vals(*[P+"instances[%d]"%j for j in range(8)]); sd=vals(*[P+"InstanceData[%d].%s"%(j,k) for j in range(8) for k in ("Destroyed","Spawned")])
    return "vis %s next %s sched %s seed %s id %s | marks %s | there %s | destr/spawned %s"%(*v[:5],",".join(v[5:]),"".join("0" if a in("null","None") or "ERR" in a else "1" for a in i)," ".join(a[0]+b_[0] for a,b_ in zip(sd[::2],sd[1::2])))
def rd(tag):
    a=mg(); z=zn(); show(tag,"t",a[0],"MGR",a[1],a[2]); show("    ZONE",z[0][0] if z else "no zone",zd(z[0][0]) if z else "")
def r1(): return s.known(r,"e2e-tap-r1")["at"]
def at(k,n,dt=-0.1): g.run(*s.stand(r,r1()[k]["t"]+dt)); g.run("wait 1.5"); r.shot(n)
def walkup():
    p=SP; g.run("tp %.2f %.2f %.2f 270"%(p[0]+5.5,p[1]+2,p[2]),"wait 2"); q=d.here(r); g.run("axis Vertical 0.6 %.2f"%max(0.1,(q[0]-p[0]-2.0)/3.8),"wait 1.2","release all",*s.tilt(40)); g.run("wait 0.5")
def own(tag):
    root=keep()["p4r"]; r.shot(tag); show(tag,vals("get %s Transform.position"%root),parts(root)[0],near_items()); show("    inside",inside(root))
def watch(): m=s.show(r,"e2e-tap-r1"); s.view(r,"FirstPerson"); return m
def esc(tag): end(); g.run("wait 1"); show("ESC; replay on:",x.on(r)); own(tag)
def batch(l):
    o=[]
    for i in range(0,len(l),100): o+=vals(*l[i:i+100])
    return o
ZP=(423.22,51.38,791.12)
def zh():
    q=g.run("type GreebleZone all max=6000",timeout=120)[0]
    for l in q.lines:
        h=re.match(r"\s*(#-?\d+)",l); a=s.PLACE.search(l)
        if h and a and e2e.dist(tuple(float(v) for v in a.groups()),ZP)<1 and "Suitcase" in l: return h.group(1)
def zmarks(h):
    P="get %s GreebleZone."%h; n=int(vals(P+"InstanceCount")[0]); v=batch([P+"Data.GZMid",P+"Data._seed",P+"currentlyVisible"]+[P+"Data._instancesState[%d]"%j for j in range(n)]+[P+"InstanceData[%d].Destroyed"%j for j in range(n)]+[P+"InstanceData[%d].Spawned"%j for j in range(n)])
    return {"id":v[0],"seed":v[1],"vis":v[2],"marks":",".join(v[3:3+n]),"destroyed":"".join(a[0] for a in v[3+n:3+2*n]),"spawned":"".join(a[0] for a in v[3+2*n:])}
def zcases(h):
    o=[]
    for a in inst(h,12)[1]:
        if "ERR" in str(a[0]) or a[0]=="null": o.append(None); continue
        k=a[0].split()[0]; o.append((k,a[0].split("/")[-1][-34:],a[1],parts(k)[0]))
    return o
ZC=(428.39,48.83,793.48)
def by_z():
    g.run("tp %.2f %.2f %.2f 270"%(ZC[0]+3.2,ZC[1]+2.2,ZC[2]),"wait 2.5"); q=d.here(r); g.run("axis Vertical 0.6 %.2f"%max(0.1,(q[0]-ZC[0]-2.0)/3.8),"wait 1",*("release all",),*s.tilt(40)); g.run("wait 0.4")
def zown(tag,h):
    r.shot(tag); show(tag,d.here(r),zmarks(h)); c=zcases(h); show("   ",c)
    if c and c[0]: show("    inside",[z for z in inside(c[0][0]) if not z.startswith("  ")]); keep(p4r=c[0][0]); show("    near",near_items())
