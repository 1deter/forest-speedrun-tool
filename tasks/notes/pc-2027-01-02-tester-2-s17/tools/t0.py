from PIL import Image
SID="tst-mem"; PI="%s %s"%(e2e.PLUGIN,g.mod("debugview")); S.film(r,SID,[(0,("wait 0.5",),"end")])
r.shared("run_report").sending(r); r.set("upload","_perfOn.Value","true"); g.run("select "+SID,"restart "+SID,timeout=200); r.until("the wait",lambda:x.first(r).holding(g),60); g.run("wait 0.5","axis Vertical 1 0.3","wait 3")
show([(q.error or " ".join(q.lines))[:200] for q in g.run("get %s _host.Perf.AnyActive"%e2e.PLUGIN,"get static:ForestOverlay.Game.AllocationTracker Counting","get static:ForestOverlay.Game.AllocationTracker Status",S.elapsed(r),errors_ok=True)])
