fresh(); x.calm(r); A=s.known(r,"e2e-tap-r1")["at"]; m=s.show(r,"e2e-tap-r1"); s.view(r,"FirstPerson"); show("watcher",d.here(r))
def at(k,n,dt=-0.1): g.run(*s.stand(r,A[k]["t"]+dt)); g.run("wait 1.5"); r.shot(n)
g.run(*s.stand(r,A["shut"]["t"]-0.1)); g.run("wait 3"); r.shot("2-shut")
at("open","2-open"); at("one","2-one"); at("two","2-two"); at("open","2-back"); at("shut","2-back-shut"); at("two","2-again-two"); at("open","2-open2"); g.run(TOG); 
for i in range(6): g.run("wait 0.7"); r.shot("2-play%d"%i); show("  play%d"%i,vals("get %s._clock.T"%RU)[0])
g.run(TOG); show([l for l in rel(m) if "suitcase" in l.lower() or "start" in l][:6],errs(m)); end(); g.run("wait 1"); show("after ESC",d.here(r),"on",x.on(r))
