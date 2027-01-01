# T-1891 2: a raft and a log sled, each moved 10 m and then broken in the run
r.step="5c-3"; BB.clean(r); SP={}
def ready(r): SP["at"]=up("LogSled",618,-711); return M.to_start(r)
def sled(r,out):
    f=BB.of(r,"activateSledPush",*SP["at"],9)
    if not f: show("no sled"); return
    a=f[0][1]; g.run(BB.ALL.probe("Stand",a[0],a[2]-1.5,0),"wait 1","call %s activateSledPush.enableSled"%f[0][0],"wait 2","axis Vertical 1 4","wait 4.5","press Take","wait 1.5","axis Vertical -1 2","wait 2.5",errors_ok=True,timeout=60)
    n=S.nearest(r,"activateSledPush",15)[0][1]; out["sled"]=(a,n,e2e.dist(a,n)); show("sled moved",round(out["sled"][2],1)); brk(r,out,"sled",(n[0],n[2]))
def brk(r,out,k,p):
    BB.seen(k+"-moved",*p,7)(r,out); h=BB.of(r,"BuildingHealth",*p,8)
    if not h: show(k,"has no BuildingHealth"); return
    BB.through(r,out,k+"-breaks",p,9,["call %s BuildingHealth.Collapse %.2f,%.2f,%.2f"%((h[0][0],)+h[0][1])],30,0.05); S.moment(r,out,k+"-flies"); g.run("wait 7"); BB.seen(k+"-gone",*p,7)(r,out)
def raft(r,out):
    x,y,z=M.SEA; g.run("tp %.0f %.0f %.0f 0"%M.SEA,"wait 1.2",BB.probe("Make","Raft"),"wait 0.5",BB.probe("Place"),"wait 0.3",BB.probe("Build",x,z,24),"wait 2",errors_ok=True,timeout=60)
    pos=lambda h: e2e.parse_vec(e2e.parse_value(g.run("get %s RaftPush._raft.transform.position"%h)[0].lines[0])); h=S.nearest(r,"RaftPush",60)[0][0]; a=pos(h)
    d=S.PLACE.search("\n".join(g.run("get %s RaftPush._driverPos.position"%h)[0].lines)); d=[float(v) for v in d.groups()]
    g.run("tp %.2f %.2f %.2f 0"%(d[0],d[1]+1.6,d[2]),"wait 1.5","call %s RaftPush.GrabEnter"%h,"press Take 3","wait 1.5","hold Fire1 3","wait 3.5","press Take 3","wait 1.2",errors_ok=True,timeout=60); n=pos(h); show("raft moved",round(e2e.dist(a,n),1)); brk(r,out,"raft",(n[0],n[2]))
out=S.film(r,"e2e-5c-rides2",[(1.5,sled,None),(0,raft,None),(0,("wait 0.5",),"end")],state={"hands":True,"prepare":ready})
mk=S.show(r,"e2e-5c-rides2"); N=[n for n in ("sled-moved","sled-gone","raft-moved","raft-gone") if n in out["lists"]]; BB.same(r,out,N,"sled and raft moved, then broken")
for k in ("sled","raft"):
    if k+"-breaks" in out.get("through",{}): BB.never_missing(r,out,k+"-breaks","the %s while it breaks"%k)
S.beside(r,out,[n for n in ("sled-moved","sled-flies","sled-gone","raft-moved","raft-flies","raft-gone") if n in out["at"]],"whole until the break, no log twice",crop=None); S.over(r,mk)
