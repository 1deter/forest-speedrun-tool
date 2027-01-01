x=r.shared("replays"); SIDB="e2e-2859-bush"; out=S.known(r,SIDB); q=out["bush"][0]; RC=S.runner(r); t=out["at"]["bush-in"]["t"]; t2=out["at"]["bush-later"]["t"]
g.run("tp %.1f %.1f %.1f 270"%(q[0]+70,q[1]+12,q[2]+70),"wait 4")
mk=S.show(r,SIDB); S.view(r,"FirstPerson")
g.run("set %s._clock.T %.3f"%(RC,max(0,t-4)),"set %s._camSnap true"%RC,"wait 1.5"); g.run("call %s._clock.TogglePause"%RC,"wait %.2f"%(t2-max(0,t-4))); r.shot("bu-played"); S.hold(r); show("fps in the replay",fps(),"T",S.number(g.run("get %s._clock.T"%RC)[0]),"of",t2)
g.run(*S.stand(r,max(0,t-4)),"wait 1"); g.run(*S.stand(r,t2),"wait 1.5"); r.shot("bu-jump"); g.run("wait 5"); r.shot("bu-jump6")
S.hold(r); x.leave(r); g.run("tp %.2f %.2f %.2f 270"%(q[0]+6,q[1]+1.5,q[2]),*S.tilt(10),"wait 2.5"); r.shot("bu-own"); show([l[:160] for l in r.said(mk).splitlines() if "bushes stay upright" in l],errs(mk)[:3])
