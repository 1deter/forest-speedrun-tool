fresh(); x.calm(r); before=None
A=s.known(r,"e2e-tap-d")["at"]; m=s.show(r,"e2e-tap-c"); s.view(r,"FirstPerson"); show("watcher",d.here(r))
g.run(*s.stand(r,A["shut"]["t"]-0.1)); g.run("wait 3"); r.shot("6-shut")
def look(t): show(t,vals("get %s._clock.T"%RU)[0]); [show("   ",c[0],c[1][-20:],solid(c[0])) for c in cases()]
look("shut"); show(shoved(m)); g.run(TOG)
for i in range(5):
    g.run("wait 0.6"); r.shot("6-play%d"%i); v=float(vals("get %s._clock.T"%RU)[0]); show("  play%d"%i,v)
    if v>A["one"]["t"]+0.5: break
g.run(TOG); g.run(*s.stand(r,A["flare"]["t"])); g.run("wait 3"); r.shot("6-flare"); show("at the flare cases",zz())
g.run(*s.stand(r,A["one"]["t"])); g.run("wait 3"); r.shot("6-again"); look("back"); show(shoved(m),errs(m))
