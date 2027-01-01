import re, json, math
from PIL import Image, ImageStat, ImageChops
s=r.shared("side_by_side"); x=r.shared("replays"); d=r.shared("14_cave_doors"); RU=s.runner(r); TOG="call %s._clock.TogglePause"%RU
CASE=(728,607); FLARE=(747,622); KEEP=r.folder/"544a.json"; UT="get static:UnityEngine.Time "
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

C0=(955.47,62,-607.48)
def cut(): return vals("get static:ForestOverlay.Game.PoolFade Cut")[0]
def ld(k="e2e-544-q1"):
    t=time.time(); q=g.run("restore %s"%k,timeout=60)[0]; return "%.2f s %s"%(time.time()-t,q.error or "")
def c8(tag,z="c"):
    """the zone's suitcases: how many, which stand open"""
    refind(); c=cases(z); op_=[a[0]+a[1] for a in c if a[3].get("Interior")]; show(tag,"zone count",len(c),"open:",op_,"Cut",cut()); return c
def ms(m): return [l.split("] ",1)[-1][:260] for l in r.said(m).splitlines() if re.search(r"in place|longest|hitch",l,re.I)]
def tm(m):
    """of each Quick load: done in, and the hitches between its start and 2 s after"""
    o=[]; 
    for l in r.said(m).splitlines():
        if "in place: starting" in l: o.append(["?",[]])
        elif o and "in place: done in" in l: o[-1][0]=re.search(r"done in (\d+) ms",l).group(1)
        elif o and "Load timing: hitch" in l: o[-1][1].append(int(re.search(r"hitch (\d+)",l).group(1)))
    return o
def whole(n):
    """the picture's folder name for a look"""
    r.shot(n)
PK=(964.39,62.07,-599.31)
def standp():
    p=PK; g.run("tp %.2f %.2f %.2f 270"%(p[0]+2.6,p[1]+2.4,p[2]),"wait 2.0",*s.tilt(40)); g.run("wait 0.4")
def pink(tag):
    a=[z for z in cases("c") if e2e.dist(e2e.parse_vec(z[2]),PK)<1]; r.shot(tag)
    if not a: show(tag,"NONE THERE"); return
    keep(p4r=a[0][0]); show(tag,a[0],"inside",[z.strip() for z in inside(a[0][0])][:14]); show("    near",near_items(1.6)); return a[0]
def sc(): return min(closed(30),key=lambda z:e2e.dist(z[1],PK))[0]
def posb(): return min(closed(),key=lambda z:e2e.dist(z[1],SP))
def cz(tag,z,shot=True):
    """a zone's suitcases, one line"""
    refind(); 
    try: c=cases(z)
    except ValueError: refind(); c=cases(z)
    if shot: r.shot(tag)
    show(tag,"zone",z,"count",len(c),"kinds",sorted(re.search(r"Spawn(\w+)",a[1]).group(1) for a in c),"OPEN:",[(a[1][-32:],a[2]) for a in c if a[3].get("Interior")]); return c
GO={"b":(1047,51.3,522.6),"case":(731.5,80,607.4),"c":(981.5,64.5,-593.7)}
def go(z,w=5): g.run("tp %.2f %.2f %.2f 270"%GO[z],"wait %s"%w,*s.tilt(30)); g.run("wait 0.4")
R1="e2e-544-r1"
def rr(): return s.known(r,R1)["at"]
def w1(): m=s.show(r,R1); s.view(r,"FirstPerson"); return m
def a1(k,n,dt=1.0): g.run(*s.stand(r,rr()[k]["t"]+dt)); g.run("wait 1.5"); r.shot(n); show(n,"T",st()["T"])
def fails(m): return [l[24:260] for l in r.said(m).splitlines() if "moving parts" in l or "uitcase" in l]
CP=(-186.83,53.45,1011.40); C0="e2e-544-cave"; ME=s.ME; BC=None
def cr(k=C0): return s.known(r,k)["at"]
def cave(): g.run("tp %.2f %.2f %.2f 270"%CP,"wait 3")
def burns(): return vals("get %s Inventory.IsWeaponBurning"%ME)[0]
def wc(k=C0,name="stand"):
    m=s.show(r,k); g.run(*s.stand(r,cr(k)[name]["t"])); g.run("wait 1.5"); return m
def look(tag,own=None):
    s.view(r,"FirstPerson"); g.run("wait 0.6"); r.shot(tag+"-player"); s.view(r,"Free"); g.run("wait 0.6"); r.shot(tag+"-free"); show(tag,"lum",lum(tag+"-player"),lum(tag+"-free"),"burning",burns())
def cloth(): return re.search(r"(#-?\d+)"," ".join(g.run("type BurnableCloth 5 max=10",errors_ok=True)[0].lines)).group(1)
def fuel(v): g.run("set %s BurnableCloth._fuel %s"%(cloth(),v))
def flyto(tag,x_,y,z,yaw=-90,pitch=10):
    g.run("set %s._replayCam._pos %.2f,%.2f,%.2f"%(RU,x_,y,z),"set %s._replayCam._yaw %s"%(RU,yaw),"set %s._replayCam._pitch %s"%(RU,pitch),"wait 0.8"); r.shot(tag); show(tag,"lum",lum(tag),vals("get %s._replayCam.Camera.transform.position"%RU))
def turn(tag,dy=20):
    yw=float(vals("get %s._replayCam._yaw"%RU)[0].split()[0]); g.run("set %s._replayCam._yaw %.1f"%(RU,yw+dy),"wait 0.8"); r.shot(tag)
def marks():
    """which drawn things of the throw's mark are there, and on"""
    o=[]
    for l in g.run("type MeshRenderer all max=6000",timeout=60)[0].lines:
        if "RangedWeapon" in l: o.append(re.sub(r"\s+"," ",l.strip())[:110])
    return o
def thrown(n,item,ready=()):
    g.run(*s.STASH); g.run(s.add(item),s.equip(item),"wait 2.5",*ready); cave(); g.run("wait 0.5"); r.shot(n+"-own"); show("in hand",vals("get %s Inventory.RightHand._itemId"%ME)); m=wc(); look(n); turn(n+"-turn"); r.shot(n+"-turn"); end(); r.shot(n+"-esc"); g.run("wait 1"); r.shot(n+"-esc1"); show("lum",*[(k,lum(n+k)) for k in ("-own","-turn","-esc","-esc1")],errs(m)); show("diff to empty",diff(n+"-player","19-empty-player"),diff(n+"-free","19-empty-free"))
def relight():
    g.run(*s.STASH); g.run(s.equip(s.AXE),"wait 2"); c=re.search(r"(#-?\d+)"," ".join(g.run("type BurnableCloth 5 all max=10")[0].lines)).group(1); g.run("call %s BurnableCloth.EnableBurnableCloth"%c,"wait 1",errors_ok=True)
    for _ in range(4):
        if burns()=="True": break
        g.run("hold Lighter 1.2","wait 3")
    fuel(900); show("burning",burns())
def loose(): return [re.sub(r"\s+"," ",l.strip())[:120] for l in g.run("type weaponFireParticleController all max=10",errors_ok=True)[0].lines]
