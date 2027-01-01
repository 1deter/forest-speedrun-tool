t0=time.time(); sid="e2e-s10-hand3"; out=S.known(r,sid); RC=S.runner(r); mk=S.show(r,sid); S.view(r,"FirstPerson"); fire=lambda: len([l for l in g.run("find Fire(Clone)",errors_ok=True)[0].lines if re.search(r"Fire\(Clone\)\s",l)])
g.run(*S.stand(r,11.5)); g.run("call %s._clock.TogglePause"%RC); 
for k in range(6): r.shot("hp-%d"%k)
S.hold(r)
for t in (12.3,12.45,14.32,16.17,18.3,18.45,14.32,11,16.17): g.run(*S.stand(r,t)); show(t,"fires",fire()); r.shot("hj-%d"%(t*100))
# a pause in the fire stands still
g.run(*S.stand(r,12.0)); g.run("call %s._clock.TogglePause"%RC,"wait 2.6"); S.hold(r); r.shot("still-a"); g.run("wait 1.5"); r.shot("still-b"); show("held at",S.value(g.run("get %s._clock.T"%RC)[0]))
x.leave(r); b("find ForestOverlay_Prop","find Fire(Clone)"); show([l[22:200] for l in r.said(mk).splitlines() if "is not shown" in l or "[Warning" in l],errs(mk)); show(round(time.time()-t0))
