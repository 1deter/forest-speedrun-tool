# the mushrooms from the free camera: from the side away from him, and from the north
t0=time.time(); PS="e2e-s9-caps"; o=S.known(r,PS); BB.clean(r); g.run("tp -418.4 129 1444.7 270","wait 4"); cap=lambda: [(tuple(round(v,1) for v in a)) for h,a in S.nearest(r,"PickUp",90,"cap")]
show("own before",cap()); mk=S.show(r,PS); show(WL.findall(r.said(mk))); S.view(r,"Free"); FC=RC+"._replayCam"
b("get %s"%FC)
import math
def eye(p,at): d=[at[i]-p[i] for i in range(3)]; return math.degrees(math.atan2(d[0],d[2])),-math.degrees(math.atan2(d[1],math.hypot(d[0],d[2])))
for n,at in (("capA",CP[0]),("capB",CP[1])):
    for side_,off in (("w",(-2.2,1.6,0)),("n",(-0.6,1.8,2.2))):
        p=[at[i]+off[i] for i in range(3)]; yw,pt=eye(p,at)
        for k in ("stands","gone","stands"):
            g.run(*S.stand(r,o["at"]["%s-%s"%(n,k)]["t"]),"set %s._pos %.2f,%.2f,%.2f"%(FC,*p),"set %s._yaw %.1f"%(FC,yw),"set %s._pitch %.1f"%(FC,pt),"wait 1.2"); nm="f-%s-%s-%s"%(n,side_,k); r.shot(nm if not (r.folder/(nm+".png")).exists() else nm+"2")
x.leave(r); g.run("wait 1.5"); show("after ESC",cap(),errs(mk)[:3],"s",round(time.time()-t0))
