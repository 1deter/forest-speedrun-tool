# the same place, arrows still there, no run
g.run("tp %.2f %.2f %.2f 300"%(F.X+2,F.Y+0.2,F.Z-2),*S.tilt(20)); g.run("wait 1"); show("arrows",len(S.nearest(r,"arrowTrajectory",80))); mk=r.mark(); g.run("wait 62",timeout=90); show("no run",[l[22:900] for l in r.said(mk).splitlines() if "Perf (" in l]); show("errs",errs(mk))
