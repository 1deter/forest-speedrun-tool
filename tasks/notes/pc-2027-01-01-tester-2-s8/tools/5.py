t0=time.time(); SID="e2e-s8-caps2"
CP=[(-399.7,130.8,1388.4),(-399.9,128.0,1415.1)]
def capn(w="libertycap",d=6):
    return [(h,a) for h,a in S.nearest(r,"PickUp",d,w)]
def take(name,at,w):
    def act(r,out):
        for back,pitch in ((1.2,55),(1.6,45),(0.7,75)):
            g.run(*S.before_it(at,back,pitch),"wait 1.5"); n=[q for q in capn(w) if e2e.dist(q[1],at)<1.5]
            if n and S.value(g.run("get %s PickUp._myPickUp.activeInHierarchy"%n[0][0],errors_ok=True)[0])=="True": break
        S.moment(r,out,name+"-stands"); g.run("press Take 3","wait 1.5"); S.moment(r,out,name+"-gone")
        left=[q for q in capn(w) if e2e.dist(q[1],at)<1.5]; show(name,"before",len(n),"after",len(left)); out.setdefault("took",{})[name]=[len(n),len(left)]
    return act
def stick(r,out):
    g.run("tp 448 76 109 0","wait 3"); q=S.nearest(r,"PickUp",40,"stick"); show("sticks",q[:2])
    if q: out["stick"]=q[0][1]; take("stick",q[0][1],"tick")(r,out)
out=S.film(r,SID,[(1.5,lambda r,o:g.run("tp -398 132 1400 0","wait 3"),None),(0,take("capA",CP[0],"libertycap"),None),(0,take("capB",CP[1],"libertycap"),None),(0,stick,None)],state={"hands":True})
show(out.get("took"),out.get("stick"),out["said"],"s",round(time.time()-t0))
show({k:round(v["t"],2) for k,v in out["at"].items()})
