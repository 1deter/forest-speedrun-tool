# where the trigger is after RESTART; the ride and the WATCH again, he put on the floor beside the trigger by its real height
g.run("restart e2e-s28-cr2","wait 1",timeout=300); c=S.nearest(r,"CraneTrigger",90)[0][0]; show("after RESTART: trigger",tc(),me()); cs("")
g.run("set %s CraneTrigger._floor.enabled true"%c,"wait 0.5",errors_ok=True); show("floor on: trigger",tc()); atc(); show("came",me()); onit(); show("at it",me(),tc()); T_(); cs("on it")
