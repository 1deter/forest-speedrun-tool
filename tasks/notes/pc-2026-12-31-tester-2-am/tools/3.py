T=s.known(r,FAR)["at"]["830-m"]["t"]; x.calm(r); g.run("wait 2"); show("watcher",d.here(r),falls()); m=s.show(r,FAR); s.view(r,"FirstPerson"); g.run(*s.stand(r,0.5)); g.run("wait 1"); show("replay at the run's start",falls())
g.run("set %s._clock.T %.4f"%(RU,T),"set %s._camSnap true"%RU); follow("s2",7,(2,5)); show("paused",st())
T2=s.known(r,FAR)["at"]["830-m"]["t"]
g.run(*s.stand(r,T2-4.5)); show("before playing",st(),falls()); g.run(TOG); follow("s2play",3.5,(),0.05); g.run(TOG,"wait 0.5"); show("after",st(),falls()); r.shot("s2-played")
g.run(*s.stand(r,T)); g.run("wait 1"); show("in the replay, before ESC",falls())
x.leave(r); show("ESC"); follow("s3",5.5,(),0.4); show("after ESC",falls(),d.here(r)); r.shot("s3-after"); show(errs(m)); r.unwind()
