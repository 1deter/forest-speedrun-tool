# T-1214, 5 then 4: a raft at sea and a sled on the meadow, both moved, one Quick load; then a Quick load while he rows
import math
b=BB; SEA=M.SEA; x_,y_,z_=SEA; SP_=(654.0,-711.0); P_=b.ALL.probe; SID="t1214-both"; b.clean(r)
def rafts(): return [(h,tuple(round(v,1) for v in map(float,S.PLACE.search("\n".join(g.run("get %s RaftPush._raft.transform.position"%h,errors_ok=True)[0].lines)).groups()))) for h,_ in S.nearest(r,"RaftPush",900)]
sleds=lambda:[(h,tuple(round(v,1) for v in p)) for h,p in S.nearest(r,"activateSledPush",900)]
me=lambda:[round(v,1) for v in nums(g.run("get %s Transform.position"%LP)[0])]
ride=lambda:[("?" if q.error else S.value(q)) for q in g.run("get %s AnimControl.onRaft"%LP,"get %s FpCharacter.PushingSled"%LP,"get %s FpCharacter.enabled"%LP,"get %s FpCharacter.Locked"%LP,errors_ok=True)]
def says(mk): return [l[:210] for l in r.said(mk).splitlines() if re.search(r"rafts and sleds|Exception|\[Error|ms.*(restor|load)|(restor|[Ll]oad).*ms",l)][:14]
def quick(tag):
    mk=r.mark(); t=time.time(); g.run("restore "+SID,"wait 2",timeout=240); show(tag,"s",round(time.time()-t,1),"rafts",rafts(),"sleds",sleds(),"me",me(),"ride",ride()); r.shot("ql-"+tag); show(says(mk))
def seat():
    h=rafts()[0][0]; q=[float(v) for v in S.PLACE.search("\n".join(g.run("get %s RaftPush._driverPos.position"%h)[0].lines)).groups()]; g.run("tp %.2f %.2f %.2f 0"%(q[0],q[1]+1.6,q[2]),"wait 2"); return h
def row(h,sec=6): g.run("call %s RaftPush.GrabEnter"%h,"press Take 3","wait 1.5","axis Horizontal 1 1.2","hold Fire1 %g"%sec,"wait %g"%(sec-.5),errors_ok=True,timeout=60)
g.run("tp %.0f %.0f %.0f 0"%SEA,"wait 1.2",P_("Make","Raft"),"wait 0.5",P_("Place"),"wait 0.3",P_("Build",x_,z_,24),"wait 2",errors_ok=True,timeout=60); show("raft",rafts())
g.run("tp %.1f %.1f %.1f 0"%(SP_[0],F.Y+1,SP_[1]-8),"wait 1.5"); b.must(r,"LogSled",*SP_,back=8); show("sled",sleds())
g.run("capture "+SID,timeout=240); g.run("wait 1"); show("captured",rafts(),sleds(),me()); cap=me()
h,at=S.nearest(r,"activateSledPush",60)[0]
g.run(P_("Stand",at[0]-1.5,at[2],90),"wait 0.8","call %s activateSledPush.enableSled"%h,"wait 1.8","axis Vertical 1 3.2","wait 3.4","call %s.SpecialActions"%LP if 0 else "press Take","wait 1",errors_ok=True)
show("sled pushed",sleds(),ride())
