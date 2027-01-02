# step 2 again: the three feathers held still 3 m before the run's eye, so the same view shows them live, in the replay, and after ESC
t00=time.time(); ids=lambda K: [z for z in feathers() if z[0] in K]
g.run("release all","tp %g %g %g 90"%AT,"wait 1",*S.tilt(0),"wait 0.5"); q=g.run(CAM%"position",CAM%"forward"); p,f=nums(q[0]),nums(q[1]); N=hit("f3-live0",p,f,4); K_={z[0] for z in N}
for i,h in enumerate(sorted(K_)): g.run("set #%d Rigidbody.isKinematic true"%h,"set #%d Transform.position %.2f,%.2f,%.2f"%(h,654.1,97.0,-673.5+.5*i),errors_ok=True)
g.run("wait 0.4"); show("eye live",p,f,ids(K_)); r.shot("f3-live")
mk=S.show(r,S2); S.view(r,"FirstPerson"); g.run(*S.stand(r,OP["at"]["end"]["t"]-0.1)); r.shot("f3-in"); show("eye",eye(),ids(K_),[l[21:330] for l in r.said(mk).splitlines() if "Replay actors: live" in l]); x.leave(r)
g.run("wait 1","tp %g %g %g 90"%AT,"wait 1",*S.tilt(0),"wait 0.5"); show("after ESC",ids(K_)); r.shot("f3-after")
CNT="call %s Inventory.AmountOf 42 false"%LP; n0=g.run(CNT,errors_ok=True)[0]; h=sorted(K_)[1]; g.run("set #%d Transform.position 652.4,96.6,-673"%h,"tp 651.4 96 -673 90","wait 0.5",*S.tilt(20),"wait 0.6"); r.shot("f3-e"); g.run("press Take 3","wait 1"); n1=g.run(CNT,errors_ok=True)[0]
show("in the bag",n0.error or n0.lines,"->",n1.error or n1.lines,"left",ids(K_),errs(mk),"total",round(time.time()-t00,1)); [g.run("destroy #%d"%z[0],errors_ok=True) for z in ids(K_)]; crop(["f3-live","f3-in","f3-after","f3-e"],"f3",(.3,.25,.7,.75))
i=Image.open(r.folder/"f1-hit.png").convert("RGB"); i.crop((int(i.width*.4),int(i.height*.35),int(i.width*.6),int(i.height*.6))).resize((900,633)).save("C:/ForestCopies/s31-f1c.jpg",quality=85)
