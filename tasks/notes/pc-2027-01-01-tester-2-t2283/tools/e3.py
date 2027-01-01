# played through: the numbers by the clock; paused in it
t0=time.time(); RC=S.runner(r); mk=r.mark(); L0=10.697; o=[]
g.run(*S.stand(r,L0-0.6)); g.run("call %s._clock.TogglePause"%RC,"wait 1.9"); S.hold(r); rep("eheld"); g.run("wait 1.5"); rep("eheld2")
g.run("call %s._clock.TogglePause"%RC)
for k in range(5): o.append((S.value(g.run("get %s._clock.T"%RC)[0])[:6],[ps(h)[:2] for h in fires()[:4]]))
S.hold(r); show(*["\n  %s"%(v,) for v in o]); x.leave(r); show([l.strip()[:80] for l in g.run("find Fire(Clone)",errors_ok=True)[0].lines]); show("errs",errs(mk),round(time.time()-t0))
