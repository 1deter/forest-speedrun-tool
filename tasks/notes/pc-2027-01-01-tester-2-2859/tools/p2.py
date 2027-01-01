SIDP="e2e-2859-sap"; out=S.known(r,SIDP); A=out["at"]; RC=S.runner(r); W=A["walked"]["t"]; T_=A["stood"]["t"]
mk=S.show(r,SIDP); S.view(r,"FirstPerson")
def play(frm,to,pace=1):
    g.run("set %s._clock.T %.3f"%(RC,frm),"set %s._camSnap true"%RC,"wait 1.5"); g.run("call %s._clock.TogglePause"%RC); g.run("wait %.2f"%((to-frm)/pace)); 
play(0.05,T_); r.shot("rp-stood"); S.hold(r); show("T",g.run("get %s._clock.T"%RC)[0].lines,"of",T_); bends("replay, played")
g.run("set %s._clock.T 0.1"%RC,"set %s._camSnap true"%RC,"wait 1.5"); bends("back before the walk")
g.run(*S.stand(r,T_),"wait 1.5"); r.shot("rp-jump"); bends("jumped, paused"); g.run("wait 5"); r.shot("rp-jump6"); bends("6 s later")
play(0.05,0.2); g.run("set %s._clock.T %.3f"%(RC,W+0.6),"wait 0.8"); r.shot("rp-jplay"); bends("jumped while playing"); S.hold(r); show(errs(mk)[:3])
