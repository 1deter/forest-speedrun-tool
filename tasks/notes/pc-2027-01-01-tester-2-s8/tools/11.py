# T-1630: a raft with a lit fire on it, broken in the run
t0=time.time(); SID="e2e-s8-raft"; X,Y,Z=690.0,44.0,-320.0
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
out=S.film(r,SID,[(1.5,made,None),(0,lst("unlit"),None),(0,lightit,None),(0,lst("burns"),None),(0,brk,None),(0,("wait 0.3",),None),(0,lst("after"),None),(0,("wait 6",),None),(0,lst("gone"),None)],state={"hands":True})
show("t0",out.get("t0"),out.get("t1"),{k:round(v["t"],2) for k,v in out["at"].items()},"s",round(time.time()-t0)); t0=time.time()
mk=S.show(r,SID); S.view(r,"FirstPerson")
A=(out["raft"][0],out["raft"][2],9)
def n_(t,tag):
    to=r.folder/("rep-%s.txt"%tag); g.run(*S.stand(r,t),BB.probe("Drawn",*A,to)); return len(flames(to))
for n in ("unlit","burns","breaks","after","gone"):
    t=out["at"][n]["t"]; k=n_(t,n); r.shot("rf-"+n); show(n,round(t,2),"replay flames",k)
for d in (-0.1,-0.03,0,0.03,0.06,0.1,0.2): show("break%+.2f"%d,n_(out["t0"]+d,"d"))
r.shared("replays").leave(r); show(errs(mk)[:4],"s",round(time.time()-t0))
