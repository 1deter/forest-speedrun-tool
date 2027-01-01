# 62 s standing with the run on, then it ends; PERF lines
import re as _r
mk=r.mark(); g.run("wait 62",timeout=90); show("in the run",[l[22:900] for l in r.said(mk).splitlines() if "Perf (" in l])
show("arrows",len(S.nearest(r,"arrowTrajectory",80)),"clock",S.value(g.run(S.elapsed(r))[0]))
mk=r.mark(); g.run("release all","tp %.2f %.2f %.2f 270"%(F.END,F.Y,F.Z),"wait 0.5"); r.until("finish",lambda: F.card(g),15); g.run("call %s %s.CloseResults"%(e2e.PLUGIN,g.mod("runresults")),"tab close","wait 1"); show([l[22:230] for l in r.said(mk).splitlines() if "Replay props" in l])
