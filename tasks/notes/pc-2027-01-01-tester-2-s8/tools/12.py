# T-1630: a raft with a lit fire on it, broken in the run
t0=time.time(); SID="e2e-s8-raft2"; X,Y,Z=690.0,44.0,-320.0
def raftat():
    f=S.nearest(r,"RaftPush",60)
    if not f: return None
    q=S.PLACE.search("\n".join(g.run("get %s RaftPush._raft.transform.position"%f[0][0],errors_ok=True)[0].lines)); return tuple(float(v) for v in q.groups()) if q else f[0][1]
def made(r,o):
    g.run("tp %.0f %.0f %.0f 0"%(X,Y,Z),"wait 1.2",BB.probe("Make","Raft"),"wait 0.5",BB.probe("Place"),"wait 0.3",BB.probe("Build",X,Z,24),"wait 2",errors_ok=True,timeout=60)
    a=raftat(); show("raft",a); o["raft"]=a
    if not a: return
    h=S.nearest(r,"RaftPush",60)[0][0]; q=S.PLACE.search("\n".join(g.run("get %s RaftPush._driverPos.position"%h,errors_ok=True)[0].lines)); p=tuple(float(v) for v in q.groups())
    dx,dz=a[0]-p[0],a[2]-p[2]; import math; yaw=math.degrees(math.atan2(dx,dz)) if abs(dx)+abs(dz)>0.1 else 0
    g.run("tp %.2f %.2f %.2f %.0f"%(p[0],p[1]+1.4,p[2],yaw),*S.tilt(35),"wait 1.5",BB.probe("Make","Fire"),"wait 1"); r.shot("ghost-fire")
    z=g.run(BB.probe("Place"),"wait 0.8",errors_ok=True); show("place",BB.said(z[0])); show("ghosts",ghosts(20))
    z=g.run(BB.probe("Build",a[0],a[2],6),"wait 2",errors_ok=True,timeout=60); show("build",BB.said(z[0])[:200]); show("fires",S.nearest(r,"Fire2",15)); r.shot("fire-built"); show("s",round(time.time()-t0))
BB.clean(r)
def lst(name):
    def act(r,o):
        a=o["raft"]; S.moment(r,o,name); to=r.folder/("run-%s-%s.txt"%(SID,name)); q=g.run(S.elapsed(r),BB.probe("Drawn",a[0],a[2],9,to)); o.setdefault("lists",{})[name]={"t":S.number(q[0]),"at":[a[0],a[2],9]}; show(name,"run flames",flames(to)[:5])
    return act
def lightit(r,o): show("lit",BB.light(r,o["raft"][0],o["raft"][2])); g.run("wait 3")
def brk(r,o):
    a=o["raft"]; f=BB.of(r,"Fire2",a[0],a[2])[0][0]; h=BB.of(r,"BuildingHealth",a[0],a[2],8); show("healths",h[:3])
    rf=[q for q in h if "Raft" in g.run("get %s BuildingHealth.name"%q[0],errors_ok=True)[0].lines[0]] or h
    o["t0"]=S.number(g.run(S.elapsed(r))[0]); show("raft fell",g.run("call %s BuildingHealth.Collapse %.2f,%.2f,%.2f"%((rf[0][0],)+tuple(rf[0][1])),errors_ok=True)[0].error)
    S.moment(r,o,"breaks"); o["t1"]=S.number(g.run(S.elapsed(r))[0])
    show("fire now",[q.lines[:1] or q.error for q in g.run("get %s Fire2._lit"%f,errors_ok=True)])
def brk2(r,o):
    a=o["raft"]; f=BB.of(r,"Fire2",a[0],a[2])[0][0]; fl=[h for h,q in S.nearest(r,"Light",12)][:3]
    h=BB.of(r,"BuildingHealth",a[0],a[2],8); w=[]
    b_=g.run(S.elapsed(r),"call %s BuildingHealth.Collapse %.2f,%.2f,%.2f"%((h[0][0],)+tuple(h[0][1])),*([S.elapsed(r),"get %s GameObject.activeInHierarchy"%f,BB.probe("Drawn",a[0],a[2],9,r.folder/"brk.txt")]+[S.elapsed(r),"get %s GameObject.activeInHierarchy"%f,"wait 0.02"]*55),errors_ok=True,timeout=90)
    o["t0"]=S.number(b_[0]); q=b_[2:]; seq=[(S.number(q[i]),"gone" if q[i+1].error else S.value(q[i+1])) for i in range(0,len(q)-2,3)]
    o["gone"]=next((t for t,v in seq if v!="True"),None); show("fall",o["t0"],"fire gone in the run at",o["gone"],"last there",max([t for t,v in seq if v=="True"] or [0]))
out=S.film(r,SID,[(1.5,made,None),(0,lightit,None),(0,lst("burns"),None),(0,brk2,None),(0,("wait 3",),None)],state={"hands":True})
show("s",round(time.time()-t0)); mk=S.show(r,SID); S.view(r,"FirstPerson"); A=(out["raft"][0],out["raft"][2],9)
raftp=lambda p:sum(1 for l in open(str(p),encoding="utf-8") if "Raft" in l)
T0=out["t0"]; prev=None; 
for k in range(-2,46):
    t=T0+k*0.04; to=r.folder/"rep.txt"; g.run("set %s._clock.T %.4f"%(S.runner(r),t),"wait 0.12",BB.probe("Drawn",*A,to)); v=(len(flames(to)),raftp(to))
    if v!=prev: show("%.2f (%+.2f)"%(t,t-T0),"flames, raft's parts",v); prev=v
r.shared("replays").leave(r); show("s",round(time.time()-t0))
import gzip
ls=raw(SID); show([l[:170] for l in ls if re.search(r"Fire_Small|Fire2|FireBuilt|FlamesAll",l)][:8]); show(errs(mk)[:3])
