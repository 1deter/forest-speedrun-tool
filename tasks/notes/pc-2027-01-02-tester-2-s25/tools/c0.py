# T-2889, what the steps share
import math
W_,H_=1920,1080; b=BB; SEA=M.SEA; x_,y_,z_=SEA; P_=b.ALL.probe; R33=r.shared("33_fires_food"); RC=S.runner(r)
def small(n,out=None,box=None,w=800):
    i=Image.open(r.folder/(n+".png")).convert("RGB"); i=i.crop(box) if box else i; i=i.resize((w,int(i.height*w/i.width)),Image.LANCZOS); i.save("C:/ForestCopies/s25-%s.jpg"%(out or n),quality=85)
def rafts(): return [(h,tuple(round(v,1) for v in map(float,S.PLACE.search("\n".join(g.run("get %s RaftPush._raft.transform.position"%h,errors_ok=True)[0].lines)).groups()))) for h,_ in S.nearest(r,"RaftPush",900)]
me=lambda:[round(v,2) for v in nums(g.run("get %s Transform.position"%LP)[0])]
QN=["parent","currRaft","fpc.enabled","kinematic","sitting","lockGravity","hand"]
QQ=["get %s Transform.parent"%LP,"get %s AnimControl.currRaft"%LP,"get %s FpCharacter.enabled"%LP,"get %s AnimControl.controller.isKinematic"%LP,"get %s AnimControl.sitting"%LP,"get %s AnimControl.lockGravity"%LP,"get %s Inventory.RightHand._itemId"%LP]
def fr_(tag):
    q=g.run(*QQ,errors_ok=True); d_={n:(v.error or " ".join(v.lines)).split("=",1)[-1].strip()[:34] for n,v in zip(QN,q)}; show(tag,me(),d_); return d_
def walk(tag="walks",s=1):
    p=me(); g.run("axis Vertical 1 %g"%s,"wait %g"%(s+.1)); q=me(); show(tag,p,"->",q,"metres",round(math.hypot(p[0]-q[0],p[2]-q[2]),2))
def raft():
    g.run("tp %.0f %.0f %.0f 0"%SEA,"wait 1.2",P_("Make","Raft"),"wait 0.5",P_("Place"),"wait 0.3",P_("Build",x_,z_,24),"wait 2",errors_ok=True,timeout=60); show("raft",rafts())
def seat():
    h=rafts()[0][0]; q=[float(v) for v in S.PLACE.search("\n".join(g.run("get %s RaftPush._driverPos.position"%h)[0].lines)).groups()]; g.run("tp %.2f %.2f %.2f 0"%(q[0],q[1]+1.6,q[2]),"wait 2"); return h
def row(h,sec=3): g.run("call %s RaftPush.GrabEnter"%h,"press Take 3","wait 1.5","hold Fire1 %g"%(sec+2),"wait %g"%sec,errors_ok=True,timeout=60)
def says(mk): return [l[21:330] for l in r.said(mk).splitlines() if "Bridge" not in l and re.search(r"oar|from the seat|NOT RESTORED|not restored|could not be|rafts and sleds|Exception|\[Error",l)][:8]
LAND=(F.X,x.calm(r),F.Z); clock=r.shared("05_clock_start")
