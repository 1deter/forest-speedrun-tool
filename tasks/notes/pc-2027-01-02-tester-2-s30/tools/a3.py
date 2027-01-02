# T-1210 look 6: a large raft from before the run, rowed from one oar, then from the other
def big():
    """[(push, oar id, driver place)] of the large raft, the raft's own handle, place and turn"""
    o=[];rb=None
    for h,_ in rafts():
        q=g.run("get %s RaftPush._rb"%h,"get %s RaftPush._oarId"%h,"get %s RaftPush._driverPos.position"%h); t=" ".join(q[0].lines)
        if "LargeRaft" in t: rb=re.search(r"#-?\d+",t.split("=",1)[1]).group(0); o.append((h,int(S.number(q[1])),nums(q[2])))
    o.sort(key=lambda v:v[1]); pq=g.run("get %s Transform.position"%rb,"get %s Transform.eulerAngles"%rb) if rb else None
    return o,rb,([round(v,2) for v in nums(pq[0])],[round(v,1) for v in nums(pq[1])]) if pq else None
def prep(r): return ["tp %.2f %.2f %.2f 270"%(F.X,F.Y+.2,F.Z),"wait 1"]
def sit(i):
    o,rb,w=big(); h,_,q=o[i]; g.run("tp %.2f %.2f %.2f 0"%(q[0],q[1]+1.6,q[2]),"wait 1.5"); g.run("call %s RaftPush.GrabEnter"%h,"press Take 3","wait 1.5"); return h
def rows2(r,out):
    out["p"]=[("start",big())]
    for i in (0,1):
        h=sit(i); g.run("hold Fire1 5","axis Horizontal %d 1"%(1 if i else -1),"wait 2.5"); S.moment(r,out,"oar%d"%i); out["p"].append(("oar%d"%i,big()[2])); g.run("wait 1.5","press Take 3","wait 0.6")
        o,rb,w=big(); g.run("set %s Rigidbody.velocity 0,0,0"%rb,"set %s Rigidbody.angularVelocity 0,0,0"%rb); q=o[i][2]; z=o[1-i][2]
        g.run("tp %.2f %.2f %.2f %.0f"%(q[0]+(z[0]-q[0])*.15,q[1]+1.4,q[2]+(z[2]-q[2])*.15,math.degrees(math.atan2(z[0]-q[0],z[2]-q[2]))),*S.tilt(18),"wait 1.2"); w=big()[2]
        BB.seen("rest%d"%i,w[0][0],w[0][2],16)(r,out); out["p"].append(("rest%d"%i,w))
t0=time.time(); o6=S.film(r,"e2e-s30-large",[(1.5,rows2,None),(0,("wait 0.5",),"end")],state={"hands":True,"prepare":prep})
show(round(time.time()-t0),"s",{k:round(v["t"],2) for k,v in o6["at"].items()}); [show(q) for q in o6["p"]]; show([l[:220] for l in o6["said"]])
sheet("a3",["run-"+n for n in ("oar0","rest0","oar1","rest1")],2,".png"); i=Image.open(r.folder/"a3.jpg"); i.thumbnail((1300,800)); i.save("C:/ForestCopies/s30-a3.jpg",quality=85)
