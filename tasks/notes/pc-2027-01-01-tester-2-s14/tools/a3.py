r.real("click",0.1,521,266); g.run("wait 0.3"); p.turn(r,six.FIVE); g.run("teleport player 660 96 -690","wait 0.5",errors_ok=True)
at0=g.get("player","transform.position"); r.real("click",0.1,300,266); g.run("wait 0.3"); show(stt(),"at",at0); mk=r.mark()
one("a3-restart","RESTART"); g.run("wait 1"); show("at",g.get("player","transform.position")); r.flush(); show([l[22:200] for l in r.said(mk).splitlines()][-14:])
show(errs(mk),round(time.time()-t0))
