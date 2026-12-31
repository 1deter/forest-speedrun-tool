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
g.run("capture e2e-tap-q1","wait 1",timeout=60); show("zones 150 m",[(n) for _,n in zn(150,"")])
