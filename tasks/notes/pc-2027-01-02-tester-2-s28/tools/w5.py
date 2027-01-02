# RESTART in the middle of a ride: the platform 40 m up
g.run("restart e2e-s28-cr2","wait 1",timeout=300); c=S.nearest(r,"CraneTrigger",90)[0][0]; g.run("call %s CraneTrigger._platformTr.Translate 0 40 0"%c,"wait 0.5",errors_ok=True); on2(); cs("on it, 40 m up")
mk=r.mark(); q=g.run("axis Vertical -1 0.6","wait 0.5","get %s CraneTrigger._state"%c,"get %s CraneTrigger._platformTr.position.y"%c,"restart e2e-s28-cr2","wait 1",timeout=300,errors_ok=True); show("while ridden",q[2].lines,q[3].lines); fr_("RESTART"); show(errs(mk)[:3],tells(mk)); walk(); cs("the platform")
on2(); cs("used again"); T_(); cs("let go")
