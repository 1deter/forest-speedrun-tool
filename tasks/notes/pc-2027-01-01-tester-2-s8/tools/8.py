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
b_=made(r,{})
