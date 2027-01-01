# half and double speed through the bush (6), and ESC while the runner stands in it, the watcher 14 m off (5)
SIDB="e2e-2860-bush"; o=S.known(r,SIDB); q=o["bush"][0]; TB=(q[0],q[2]); A=o["at"]; t0=A["bush-in"]["t"]-3.5; t=A["bush-later"]["t"]
g.run("tp %.1f %.1f %.1f 270"%(q[0]+14,q[1]+1.5,q[2]),"wait 3"); mk=S.show(r,SIDB); S.view(r,"FirstPerson"); b("get %s._clock.SpeedIndex"%RC,"get %s._clock.Speed"%RC)
i0=3; sp={2:0.5,4:2.0}     # the first try asked for a speed past the last one and broke its replay
for want in (0.5,2.0):
    i=[k for k,v in sp.items() if v==want]
    if not i: continue
    g.run("set %s._clock.SpeedIndex %d"%(RC,i[0]),*S.stand(r,t0),"wait 5.5"); show("speed",want,"paused at",play_to(t,want)); r.shot("b-x%g"%want); bends("x%g"%want,TB)
g.run("set %s._clock.SpeedIndex %d"%(RC,i0)); x.leave(r); g.run("wait 1"); bends("1 s after ESC",TB); g.run("wait 6"); bends("7 s after ESC",TB); show("here",x.here(r),errs(mk)[:3]); pic("b-esc")
