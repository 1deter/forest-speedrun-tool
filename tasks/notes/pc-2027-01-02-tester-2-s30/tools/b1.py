# look 6 again: he stands where the oar's trigger is (a3 stood outside it and never rowed)
def sit(i):
    h=big()[0][i][0]; c=nums(g.run("get %s SphereCollider.bounds.center"%h)[0]); g.run("tp %.2f %.2f %.2f 180"%(c[0],c[1]+.5,c[2]),"wait 1"); g.run("call %s RaftPush.GrabEnter"%h,"press Take 3","wait 1.5"); return h
def rows3(r,out):
    out["p"]=[("start",big())]
    for i in (0,1):
        h=sit(i); out["p"].append(("state",S.value(g.run("get %s RaftPush._state"%h)[0]),fr_("oar %d"%i))); g.run("axis Horizontal %d 1"%(1 if i else -1),"hold Fire1 5","wait 2.5"); S.moment(r,out,"oar%d"%i); out["p"].append(("oar%d"%i,big()[2])); g.run("wait 2","press Take 3","wait 0.6")
        o,rb,w=big(); g.run("set %s Rigidbody.velocity 0,0,0"%rb,"set %s Rigidbody.angularVelocity 0,0,0"%rb); q=o[i][2]; z=o[1-i][2]
        g.run("tp %.2f %.2f %.2f %.0f"%(q[0]+(z[0]-q[0])*.15,q[1]+2,q[2]+(z[2]-q[2])*.15,math.degrees(math.atan2(z[0]-q[0],z[2]-q[2]))),*S.tilt(18),"wait 1.2"); w=big()[2]
        BB.seen("rest%d"%i,w[0][0],w[0][2],16)(r,out); out["p"].append(("rest%d"%i,w))
SL="e2e-s30-large2"; o6=S.film(r,SL,[(1.5,rows3,None),(0,("wait 0.5",),"end")],state={"hands":True,"prepare":prep})
show({k:round(v["t"],2) for k,v in o6["at"].items()}); [show(q) for q in o6["p"]]; show([l[30:240] for l in o6["said"] if "uilding" in l or "raft" in l or "Warn" in l])
sheet("a3",["run-"+n for n in ("oar0","rest0","oar1","rest1")],2,".png"); i=Image.open(r.folder/"a3.jpg"); i.thumbnail((1300,800)); i.save("C:/ForestCopies/s30-a3.jpg",quality=85)
