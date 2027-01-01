import re, json, math
from PIL import Image, ImageStat, ImageChops
s=r.shared("side_by_side"); x=r.shared("replays"); d=r.shared("14_cave_doors"); RU=s.runner(r); TOG="call %s._clock.TogglePause"%RU
CASE=(728,607); FLARE=(747,622); KEEP=r.folder/"t545.json"; UT="get static:UnityEngine.Time "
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
L="static:TheForest.Utils.LocalPlayer"; AW=(620,95.05,-693)
def feet():
    v=vals("get player Transform.position","get %s FpCharacter.Grounded"%L,"get %s IsInCaves"%L); return v[0],"Grounded",v[1],"IsInCaves",v[2]
def inplace(m): return [l.split("] ",1)[-1][:420] for l in r.said(m).splitlines() if "avestate restore" in l or "put back at the captured" in l or "surface state set" in l]
def home(): g.run("release all","tp 650 95.25 -693 270","wait 2.5"); return feet()
def incave(t=None):
    """WATCH the run, paused at its cave moment"""
    s.show(r,"e2e-t545-c"); s.view(r,"FirstPerson"); c=s.known(r,"e2e-t545-c")["at"]["cave"]["t"]; g.run(*s.stand(r,c if t is None else t)); g.run("wait 2")
def load(tag,n,before=()):
    for i in range(n):
        h=home(); incave(); m=r.mark(); q=g.run(*before,"restore t545b-away","wait 3",timeout=120,errors_ok=True); f=feet(); e=[a.error for a in q if a.error]
        show(tag,i+1,"| from",h[0],"| calls before the load",[(a.error or "ok") for a in q[:len(before)]],"| ->",*f,"| err",e,"replay on",x.on(r)); [show("    ",l) for l in inplace(m)]
        if i==0: r.shot("%s-%d"%(tag,i+1))
CALL=("call %s Stats.IgnoreCollisionWithTerrain false"%L,)
def short(m): return [" | ".join(re.findall(r"done in \d+ ms|player put back[^|]*|cave: [^|]*|fall ended[^|]*|problems \d+",l)) for l in inplace(m) if "done in" in l]
def one(tag,before=(),at=650,cave=True):
    """one load: from a place on the surface, over the replay's cave moment"""
    g.run("release all","tp %d 95.25 -693 270"%at,"wait 2"); h=feet(); incave(); m=r.mark(); q=g.run(*before,"restore t545b-away","wait 3",timeout=120,errors_ok=True); f=feet(); y=e2e.parse_vec(f[0])[1]
    show(tag,"RIGHT" if y>94.5 and f[2]=="True" else "WRONG","y",y,"Grounded",f[2],"| from y",e2e.parse_vec(h[0])[1],"caves",f[4],"call:",[(a.error or "ok") for a in q[:len(before)]],[a.error for a in q if a.error],*short(m)); return y
CN=(-15,251.5,-1665); FAR=(650,95.25,-693)
def camp(w="Coins|Meds|FlareCase",m=45):
    """the camp's zones: name+place -> handle, in the order of their names"""
    q=g.run("type GreebleZone all max=6000",timeout=120)[0]; o=[]
    for l in q.lines:
        h=re.match(r"\s*(#-?\d+)",l); a=s.PLACE.search(l); n=re.search(r"Greeble_\w+( \(\d+\))?",l)
        if h and a and n and "WorldStory" in l and re.search(w,n.group(0)):
            p=tuple(float(v) for v in a.groups())
            if e2e.dist(p,CN)<m: o.append((n.group(0),h.group(1),p))
    return sorted(o)
def state(h):
    a=zmarks(h); return (a["seed"],a["marks"],a["destroyed"])
def camps(tag,w="Coins|Meds|FlareCase"):
    o={n:(h,)+state(h)+(zmarks(h)["spawned"],) for n,h,p in camp(w)}; show(tag,*["%s: id %s seed %s marks %s destroyed %s spawned %s;"%((n.replace("Greeble_",""),)+v) for n,v in o.items()]); return o
def lines54(m): return [l for l in rel(m,"zone") if "plant zone" in l or "came in" in l]
def grab(zone,i,tag=None):
    """stands by thing i of a zone of the camp, looks at it and presses Take"""
    h=dict((n,h) for n,h,_ in camp())[zone]; a=inst(h,12)[1][i]
    if "ERR" in str(a[1]) or a[0]=="null": show("  ",zone,i,"is not there"); return
    p=e2e.parse_vec(a[1])
    for back,tilt in ((1.3,62),(1.6,55),(1.0,70)):
        g.run("tp %.2f %.2f %.2f 270"%(p[0]+back,p[1]+2.4,p[2]),"wait 1",*s.tilt(tilt)); g.run("wait 0.3")
        if tag: r.shot(tag)
        g.run("press Take","wait 0.8"); z=state(h)
        if z[2][i]=="T": break
    show("   took",zone,i,"at",a[1],"->",z)
def there(tag,zones=("Meds","Coins (1)")):
    """which of the camp's things stand, zone by zone: 1 = an active thing, 0 = none"""
    o={}
    for n,h,p in camp("Coins|Meds"):
        k=n.replace("Greeble_","")
        if k in zones:
            c=int(vals("get %s GreebleZone.InstanceCount"%h)[0] or 0); o[k]="".join("1" if a=="True" else "0" for a in vals(*["get %s GreebleZone.instances[%d].gameObject.activeInHierarchy"%(h,j) for j in range(c)]))
    show("  ",tag,o); return o
def far(t=4): g.run("release all","tp %.2f %.2f %.2f 270"%FAR,"wait %s"%t)
def visit(tag): g.run("tp %.2f %.2f %.2f 270"%CN,"wait 4"); o=there(tag); return o
UTS="set static:UnityEngine.Time timeScale %s"
def compact(tag,o=None):
    o={n:(h,)+state(h) for n,h,p in camp("Coins|Meds")} if o is None else o; show("  ",tag,*["%s: %s seed %s %s %s;"%((n.replace("Greeble_",""),)+tuple(v[:4])) for n,v in o.items()] or ["no zone of the camp is there"]); return o
def same(a,b_,who=("Greeble_Meds","Greeble_Coins (1)","Greeble_Coins")): return {n.replace("Greeble_",""):("another id" if a[n][0]!=b_[n][0] else "SAME id")+(", marks alike" if list(a[n][1:4])==list(b_[n][1:4]) else ", MARKS DIFFER") if n in b_ else "missing" for n in who}
def esc_cave(before,freeze=True,times=(2,10,30)):
    """ESC in the replay's cave; frozen at once, so the zones are read before anything can give them their marks back; then let go"""
    m=r.mark(); g.run("call %s %s.ToggleReplayCamera"%(e2e.PLUGIN,g.mod(x.RUN)),*([UTS%0] if freeze else []),timeout=60)
    if freeze:
        for i in range(12):
            z=camp("Coins|Meds")
            if len(z)>=3: break
            g.run("wait 0.5")
        o=compact("frozen right after ESC, look %d, timeScale %s:"%(i+1,vals(UT+"timeScale")[0])); 
        if o: show("     ",same(before,o))
        show("     log so far:",lines54(m)); g.run(UTS%1)
    t0=float(vals(UT+"time")[0].split()[0]); 
    for t in times:
        g.run("wait %.2f"%max(0.01,t-(float(vals(UT+"time")[0].split()[0])-t0))); o=compact("%d s:"%t); show("     ",same(before,o))
    show("   log:",lines54(m),errs(m)); return o
def state(h):
    """seed and marks straight from the zone's data: a new zone has no things, so no count, before it is filled"""
    P="get %s GreebleZone."%h; v=vals(P+"Data._seed",P+"InstanceCount",*[P+"Data._instancesState[%d]"%j for j in range(8)]); k=[a for a in v[2:] if "ERR" not in a and a!="null"]
    return (v[0],",".join(k) or "no marks at all","things %s"%v[1])
def same(a,b_,who=("Greeble_Meds","Greeble_Coins (1)","Greeble_Coins")): return {n.replace("Greeble_",""):("another id" if a[n][0]!=b_[n][0] else "SAME id")+(", seed and marks alike" if list(a[n][1:3])==list(b_[n][1:3]) else ", SEED OR MARKS DIFFER") if n in b_ else "missing" for n in who}
BY=(-14.0,252.4,-1668.0)
def beside(): g.run("release all","tp %.2f %.2f %.2f 270"%BY,"wait 1.5")
