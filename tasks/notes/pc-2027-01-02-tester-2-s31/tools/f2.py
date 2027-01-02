# T-2892 step 2: a spot WITHOUT a start state; a bird killed live, WATCH, ESC, E takes one
t00=time.time(); S2="e2e-s31-plain"
OP=S.film(r,S2,[(1.0,("tp %g %g %g 90"%AT,"wait 1"),None),(0,("wait 0.3",),"end")])
g.run("release all","tp %g %g %g 90"%AT,"wait 1",*S.tilt(5),"wait 0.3"); q=g.run(CAM%"position",CAM%"forward"); p,f=nums(q[0]),nums(q[1]); N=hit("f2-live",p,f,4); g.run("wait 2.5"); K_={z[0] for z in N or []}; FL=[z for z in feathers() if z[0] in K_]; show("lie",FL)
c=[sum(z[2][i] for z in FL)/len(FL) for i in range(3)]; me_=me(); look(me_,c); r.shot("f2-before")
mk=S.show(r,S2); S.view(r,"Free"); q=g.run("get %s._replayCam.Camera.transform.position"%RC); g.run("set %s._replayCam.Camera.transform.position %.2f,%.2f,%.2f"%(RC,me_[0],me_[1]+1.5,me_[2]),errors_ok=True)
S.view(r,"FirstPerson"); g.run(*S.stand(r,OP["at"]["end"]["t"]-0.1)); r.shot("f2-in"); show("eye",eye(),"still there",[z for z in feathers() if z[0] in K_]); show([l[21:330] for l in r.said(mk).splitlines() if "Replay actors: live" in l])
x.leave(r); g.run("wait 1"); show("after ESC",[z for z in feathers() if z[0] in K_]); look(me_,c); r.shot("f2-after")
FF=[z for z in feathers() if z[0] in K_]
CNT="call %s Inventory.AmountOf 42 false"%LP; n0=g.run(CNT,errors_ok=True)[0]; h=FF[0]; g.run("tp %.2f %.2f %.2f 90"%(h[2][0]-.6,h[2][1]+1,h[2][2]),"wait 0.5",*S.tilt(50),"wait 0.5"); r.shot("f2-e"); g.run("press Take 0.1","wait 1"); n1=g.run(CNT,errors_ok=True)[0]
show("feathers in the bag",n0.error or n0.lines,"->",n1.error or n1.lines,"left",[z for z in feathers() if z[0] in K_],errs(mk),"total",round(time.time()-t00,1)); crop(["f2-before","f2-in","f2-after","f2-e"],"f2")
