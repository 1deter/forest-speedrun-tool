from PIL import Image
SID="tst-mem"; PI="%s %s"%(e2e.PLUGIN,g.mod("debugview")); S.film(r,SID,[(0,("wait 0.5",),"end")])
def tick(on):
    z=time.time(); g.run("release all","tab close","call %s %s.CloseResults"%(e2e.PLUGIN,g.mod("runresults")),errors_ok=True); r.set("upload","_perfOn.Value",on)
    g.run("select "+SID,"restart "+SID,timeout=200); r.until("the wait",lambda:x.first(r).holding(g),60); g.run("wait 0.5","axis Vertical 1 0.3","wait 3")
    AT="static:ForestOverlay.Game.AllocationTracker"; c=S.value(g.run("get %s Counting"%AT)[0]); act=g.run("get %s %s._perfSampler.Active"%(e2e.PLUGIN,g.mod("runtimer")),errors_ok=True)[0]
    if c=="True": g.run("call %s.ToggleAllocations"%PI)
    k=r.mark(); g.run("call %s.ToggleAllocations"%PI,"wait 62","call %s.ToggleAllocations"%PI,timeout=100); o=r.said(k)
    show("== SendPerformance",on,"sampling",act.lines or act.error,"clock",S.number(g.run(S.elapsed(r))[0]),"s",round(time.time()-z))
    for l in o.splitlines():
        if "Perf (" in l or "llocation" in l or "by type" in l or "overlay " in l.split("] ",1)[-1][:12]: show(l.split("] ",1)[-1][:1500])
r.shared("run_report").sending(r); tick("false")
