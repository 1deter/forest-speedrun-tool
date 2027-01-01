SIDP="e2e-2859-sap"; A=S.known(r,SIDP)["at"]; RC=S.runner(r); W=A["walked"]["t"]; T_=A["stood"]["t"]; mk=S.show(r,SIDP); S.view(r,"FirstPerson")
g.run("set %s._clock.T 0.05"%RC,"set %s._camSnap true"%RC,"wait 1"); b("type CapsuleCollider 9 max=6") if False else None
g.run("call %s._clock.TogglePause"%RC,"wait %.2f"%(T_-0.05)); r.shot("sap-played"); S.hold(r); bends("sapling, replay played"); 
V=[l.strip()[:110] for k in ("CapsuleCollider","SphereCollider") for l in g.run("type %s all max=3000"%k,timeout=60)[0].lines if "BushVisitor" in l]; show("the visitor's colliders",V)
for l in V[:1]: b("get %s CapsuleCollider.isTrigger"%l.split()[0],"get %s SphereCollider.isTrigger"%l.split()[0],"call %s CapsuleCollider.GetInstanceID"%l.split()[0],"call %s SphereCollider.GetInstanceID"%l.split()[0])
g.run(*S.stand(r,0.1),"wait 1"); g.run(*S.stand(r,T_),"wait 1.5"); r.shot("sap-jump"); bends("sapling, jumped paused"); g.run("wait 4"); r.shot("sap-jump6"); bends("sapling, 6 s on")
g.run(*S.stand(r,0.1),"wait 1","call %s._clock.TogglePause"%RC,"wait 0.2","set %s._clock.T %.3f"%(RC,W+0.6),"wait 0.8"); r.shot("sap-jplay"); bends("sapling, jumped playing"); S.hold(r); x.leave(r); show([l[-200:] for l in r.said(mk).splitlines() if "not as expected" in l],errs(mk)[:3])
