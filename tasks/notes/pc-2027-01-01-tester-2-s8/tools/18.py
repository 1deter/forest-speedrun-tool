t0=time.time(); BB.clean(r); R30=r.shared("30_plants_trees"); x=r.shared("replays"); f=x.first(r); y=x.calm(r); SID="e2e-s8-tree5b"
def side_(name,dx,dz,yaw):
    def act(r,o):
        q=o.get("tree") or (S.nearest(r,"TreeHealth",90,"Cut") or [(0,None)])[0][1]; o["tree"]=q
        if not q: show("no cut tree"); return
        g.run("tp %.2f %.2f %.2f %d"%(q[0]+dx,q[1]+1,q[2]+dz,yaw),*S.tilt(5),"wait 3"); S.moment(r,o,name)
    return act
V=[("E",5,0,270),("W",-5,0,90),("N",0,5,180),("S",0,-5,0)]
out=S.film(r,SID,[(1.5,side_(*v),None) for v in V],state={"hands":True,"prepare":R30.chopped},at=(f.X,y,f.Z))
show("tree",out.get("tree"),[l for l in out["said"] if "world" in l],"s",round(time.time()-t0)); mk=S.show(r,SID); S.view(r,"FirstPerson")
for v in V:
    if v[0] in out["at"]: g.run(*S.stand(r,out["at"][v[0]]["t"]),"wait 1"); r.shot("t5b-"+v[0])
x.leave(r); show(errs(mk)[:3],"s",round(time.time()-t0))
