# T-2296 11: the fire in the replay from the free camera, at the run's two moments
t0=time.time(); o=S.known(r,R33.WATCHED); q=BB.of(r,"Fire2",*FA); at=q[0][1] if q else (FA[0],92.7,FA[1]); show(at); FC=RC+"._replayCam"; mk=S.show(r,R33.WATCHED); S.view(r,"Free")
for n in ("cooked","burnt","cooked"):
    g.run(*S.stand(r,o["at"][n]["t"]),"set %s._pos %.2f,%.2f,%.2f"%(FC,at[0]-1.6,at[1]+2.6,at[2]),"set %s._yaw 90"%FC,"set %s._pitch 58"%FC,"wait 1"); nm="w-"+n; r.shot(nm if not (r.folder/(nm+".png")).exists() else nm+"2")
x.leave(r); show(errs(mk)[:2],"s",round(time.time()-t0))
