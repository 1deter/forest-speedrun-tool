# L1, L2: paused jumps from before the fire into its dying seconds, against the same object's numbers as played; then played on
t0=time.time(); sid="e2e-t2283-m"; out=S.known(r,sid); mk=S.show(r,sid); S.view(r,"FirstPerson"); RC=S.runner(r); L0=10.744
show("speed",S.value(g.run("get %s._clock.Speed"%RC,errors_ok=True)[0]))
g.run(*S.stand(r,L0-0.6)); g.run("call %s._clock.TogglePause"%RC); o=[]; end=time.time()+13
while time.time()<end:
    f=fires(); o.append((S.value(g.run("get %s._clock.T"%RC)[0])[:6],[ps(h)[:2] for h in f[:3]])); g.run("wait 0.15")
S.hold(r); show("played",*["\n  %s"%(v,) for v in o])
for d in (5.1,6.1,6.8,8.5): g.run(*S.stand(r,L0-1)); rep("x%d"%(d*10),L0+d)
for i,d in enumerate((8.5,3,6.1)): rep("in%d"%i,L0+d)
for n in ("p6","p8"): g.run(*S.stand(r,L0-1)); rep(n,out["at"][n]["t"])
show("errs",errs(mk),round(time.time()-t0))
