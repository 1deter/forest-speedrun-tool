t0=time.time(); BB.clean(r); R30=r.shared("30_plants_trees"); x=r.shared("replays"); f=x.first(r); y=x.calm(r); SID="e2e-s8-tree5c"
def axed(r):
    q=S.nearest(r,"TreeHealth",90)[0][1]; g.run(*S.before_it(q,7,0),"wait 3"); q=S.nearest(r,"TreeHealth",20,"High")[0][1]
    g.run(*S.before_it(q,1.9,5),"wait 1.5"); g.run(*(["press Fire1 3","wait 1.3"]*3),errors_ok=True,timeout=60); r.shot("axed"); c=[t for t in S.nearest(r,"TreeHealth",16,"Cut") if e2e.dist(t[1],q)<3]; show("chopped",q,len(c)); return [*S.before_it(q,7,0),"wait 1"]
def side_(name,dx,dz,yaw):
    def act(r,o):
        q=o.get("tree") or (S.nearest(r,"TreeHealth",90,"Cut") or [(0,None)])[0][1]; o["tree"]=q
        if not q: show("no cut tree"); return
        g.run("tp %.2f %.2f %.2f %d"%(q[0]+dx,q[1]+1,q[2]+dz,yaw),*S.tilt(5),"wait 3"); S.moment(r,o,name)
    return act
V=[("E",5,0,270),("W",-5,0,90),("N",0,5,180),("S",0,-5,0)]
out=S.film(r,SID,[(1.5,side_(*v),None) for v in V],state={"hands":True,"prepare":axed},at=(f.X,y,f.Z))
show("tree",out.get("tree"),[l for l in out["said"] if "world" in l],"s",round(time.time()-t0)); mk=S.show(r,SID); S.view(r,"FirstPerson")
for v in V:
    if v[0] in out["at"]: g.run(*S.stand(r,out["at"][v[0]]["t"]),"wait 1"); r.shot("t5b-"+v[0])
x.leave(r); show(errs(mk)[:3],"s",round(time.time()-t0))
