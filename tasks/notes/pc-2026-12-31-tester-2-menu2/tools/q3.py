t0=time.time()
r.window(1024,768); w.open_runs(r); w.page(r,"zz-alpha"); w.click(r,200,148+62+4*30+15)
import re
b_=r.g.run("call static:ForestOverlay.Data.RunsBoard MenuRows 440.5 30 22 false")[0]; vis=int(re.search(r"returned (\d+)","\n".join(b_.lines)).group(1))+1
wide=float(T("_pageW")); lw=round(wide*0.47) if wide<1100 else round((wide-40)/2)
w.click(r,lw+70,148+62+vis*30+26); r.shot("n-comparing"); show("raced",r.g.get(e2e.PLUGIN,r.g.mod("runtimer")+".BoardComparisonNow.AttemptId"))
w.page(r,"zz-any"); srcs=w.many(r,*["_mRun[%d].Src"%i for i in range(14)]); w.click_run(r,srcs.index("True")); r.shot("n-src")
for f in("_ddSpawn",):
    w.click(r,*w.middle(r,f+"._rowRect")); r.shot("n-spawn"); r.real("key",0.2,"01",0.06)
show("s",round(time.time()-t0))
