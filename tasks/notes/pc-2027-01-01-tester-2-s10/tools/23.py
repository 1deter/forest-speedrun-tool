# the same run, same bow in hand, no arrow shot
sid="e2e-s10-arrows"; g.run("release all","tab close","select "+sid,"restart "+sid,timeout=100); r.until("first move",lambda: x.first(r).holding(g),60)
g.run("wait 0.5","axis Vertical 1 0.3","wait 0.5"); g.run("tp %.2f %.2f %.2f 300"%(F.X+2,F.Y+0.2,F.Z-2),*S.tilt(20)); g.run(S.equip(79),"wait 2.5"); show("arrows",len(S.nearest(r,"arrowTrajectory",80)))
mk=r.mark(); g.run("wait 62",timeout=90); show("run, no arrows",[l[22:900] for l in r.said(mk).splitlines() if "Perf (" in l])
g.run("release all","tp %.2f %.2f %.2f 270"%(F.END,F.Y,F.Z),"wait 0.5"); r.until("finish",lambda: F.card(g),15); g.run("call %s %s.CloseResults"%(e2e.PLUGIN,g.mod("runresults")),"tab close","wait 1"); show("errs",errs(mk))
