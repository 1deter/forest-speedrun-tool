# step 3: played from before the light, then paused in it; and the flame's numbers while it plays
t0=time.time(); RC=S.runner(r); mk=r.mark(); L0=11.810
g.run(*S.stand(r,L0-0.6)); g.run("call %s._clock.TogglePause"%RC); o=[]
for k in range(22):
    f=fires(); o.append((S.value(g.run("get %s._clock.T"%RC)[0])[:6],f[:3],[ps(h)[:2] for h in f[:3]])); g.run("wait 0.1")
S.hold(r); show(*["\n  %s"%(v,) for v in o]); rep("held"); g.run("wait 1.5"); rep("held2")
show("errs",errs(mk),round(time.time()-t0))
