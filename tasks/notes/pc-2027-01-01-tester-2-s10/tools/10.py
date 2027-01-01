t0=time.time(); sid="e2e-s10-throw10b"; out=S.known(r,sid); RC=S.runner(r); S.show(r,sid); S.view(r,"FirstPerson")
# played from before the break, then held soon after: what is there at 15, 16, 17 of the run
g.run(*S.stand(r,13.9)); g.run("call %s._clock.TogglePause"%RC)
for k in range(6): r.shot("pl-%d"%k)
S.hold(r)
g.run(*S.stand(r,13.9)); g.run("call %s._clock.TogglePause"%RC,"wait 1.9","call %s._clock.TogglePause"%RC,"wait 0.5"); show("held at",S.value(g.run("get %s._clock.T"%RC)[0])); r.shot("pl-held")
for t in (15,17,18.3): g.run(*S.stand(r,13.9)); g.run(*S.stand(r,t)); r.shot("dir-%d"%t)
x.leave(r); show(round(time.time()-t0))
