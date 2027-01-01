t0=time.time(); sid="e2e-t2285-n2"; out=S.known(r,sid); mk=S.show(r,sid); S.view(r,"FirstPerson"); RC=S.runner(r); CK="get %s._clock.T"%RC
g.run("set static:TheForestAtmosphere Instance.TimeOfDay 130",errors_ok=True)
for n in ("k1","k2","k3"):
    t=out["at"][n]["t"]; g.run(*S.stand(r,t-6)); g.run(*S.stand(r,t)); show(n,"jumped",poll(CK,1,0,[a for a in hs()])); r.shot("repj-"+n)
    g.run(*S.stand(r,t-4.5)); g.run("call %s._clock.TogglePause"%RC,"wait 4.4","call %s._clock.TogglePause"%RC); show(n,"played",round(t,2),poll(CK,1,0,[a for a in hs()])); r.shot("repp-"+n)
show("errs",errs(mk)[:4],round(time.time()-t0)); x.leave(r)
