# step 3: played in and paused at about 2 s; then jumps into its dying end, against the played numbers of b3
t0=time.time(); sid="e2e-t2283-b"; S.known(r,sid); mk=S.show(r,sid); S.view(r,"FirstPerson"); RC=S.runner(r); L0=11.810
g.run(*S.stand(r,L0-0.6)); g.run("call %s._clock.TogglePause"%RC,"wait 2.2"); S.hold(r); rep("held"); g.run("wait 1.5"); rep("held2")
for t in (16.869,17.875,18.5): g.run(*S.stand(r,L0-1)); rep("late%d"%(t*10),t)
g.run(*S.stand(r,L0-0.6)); g.run("call %s._clock.TogglePause"%RC,"wait 7.2"); S.hold(r); rep("endplayed")
show("errs",errs(mk),round(time.time()-t0))
