t0=time.time(); sid="e2e-t2285-b"; out=S.known(r,sid); mk=S.show(r,sid); S.view(r,"FirstPerson"); RC=S.runner(r); CK="get %s._clock.T"%RC
g.run(*S.stand(r,11.0)); hh=hs(); show(hh); g.run(*S.stand(r,9.5)); g.run("call %s._clock.TogglePause"%RC); rows=poll(CK,16,0.45,hh); S.hold(r); show(*["\n  %s"%(v,) for v in rows])
show("jumped, paused, each from before:")
for t in (11.0,12.0,13.5,15.0,16.5,18.5): g.run(*S.stand(r,9.0)); g.run(*S.stand(r,t)); show("  ",t,poll(CK,1,0,hs()))
show("errs",errs(mk)[:4],round(time.time()-t0)); x.leave(r)
