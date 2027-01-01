t0=time.time(); SID="e2e-s8-caps3"
CP=[(-399.7,130.8,1388.4),(-399.9,128.0,1415.1)]
def capn(w="libertycap",d=6):
    return [(h,a) for h,a in S.nearest(r,"PickUp",d,w)]
def take(name,at,w):
    def act(r,out):
        for back,pitch in ((1.4,45),(1,60),(1.6,35),(0.8,65),(0.6,75)):
            g.run(*S.before_it(at,back,pitch),"wait 1"); n=[q for q in capn(w) if e2e.dist(q[1],at)<1.5]
            S.moment(r,out,name+"-stands"); r.real("key",0,"12",1.2); g.run("wait 0.6")
            left=[q for q in capn(w) if e2e.dist(q[1],at)<1.5]
            if n and len(left)<len(n): break
        S.moment(r,out,name+"-gone"); show(name,"back",back,"before",len(n),"after",len(left)); out.setdefault("took",{})[name]=[len(n),len(left)]
    return act
def stick(r,out):
    g.run("tp 448 76 109 0","wait 3"); q=S.nearest(r,"PickUp",40,"stick"); show("sticks",q[:2])
    if q: out["stick"]=q[0][1]; take("stick",q[0][1],"tick")(r,out)
out=S.film(r,SID,[(1.5,lambda r,o:g.run("tp -398 132 1400 0","wait 3"),None),(0,take("capA",CP[0],"libertycap"),None),(0,take("capB",CP[1],"libertycap"),None),(0,stick,None)],state={"hands":True})
show(out.get("took"),out.get("stick"),[l for l in out["said"] if "world" in l],"s",round(time.time()-t0))
show({k:round(v["t"],2) for k,v in out["at"].items()})
