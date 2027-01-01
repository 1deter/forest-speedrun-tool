t0=time.time(); sid="e2e-t2285-b"; mk=S.show(r,sid); S.view(r,"FirstPerson"); RC=S.runner(r); CK="get %s._clock.T"%RC
def one(tag): h=[a for a in hs()]; v=poll(CK,1,0,h); q=g.run(*["get %s ParticleSystem.main.simulationSpeed"%a for a,c in h],errors_ok=True); show("  ",tag,v[0][0]," ".join(w for w in v[0][1].split() if not w.startswith(tuple("%s:0/0F"%c for a,c in h))),"speed",[S.value(z) for z in q],"big",[ps(a,"main.simulationSpeed") for a in fires()[:1]])
g.run(*S.stand(r,9.0)); show("jumped on, inside:")
for t in (11.0,13.5,15.0,18.5,12.0,16.5,10.8): g.run(*S.stand(r,t)); one("in")
g.run(*S.stand(r,9.0)); show("played 1.6 s in steps, paused")
g.run("call %s._clock.TogglePause"%RC,"wait 1.9"); one("playing"); g.run("wait 0.1"); S.hold(r); one("held"); g.run("wait 1"); one("held +1 s")
g.run("set %s._clock.T 11.0"%RC,"wait 0.5"); g.run("call %s._clock.TogglePause"%RC); one("jumped 11, playing"); g.run("wait 0.4"); one("playing"); g.run("wait 0.4"); one("playing"); S.hold(r)
show("errs",errs(mk)[:4],round(time.time()-t0))
