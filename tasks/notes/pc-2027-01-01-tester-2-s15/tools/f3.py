PR=lambda q: x.get(r,q)
if vg("_freeCamOn")=="True": K("37",0.5)
g.run("tp %.2f %.2f %.2f 270"%(F.X+7,95.1,F.Z+1),"wait 1")
for k,v_ in enumerate(("on","off","on")):
    r.option("features.Views",v_); g.run("wait 1"); show("Views",v_,"labels",PR("_labelCount")); pic("f3-v%d"%k)
g.run("call %s %s.AbortRun"%(e2e.PLUGIN,g.mod("runtimer")),"wait 0.5","tp %.2f %.2f %.2f 270"%(F.X+7,95.1,F.Z+1),"wait 1",errors_ok=True); show("stands",lp.here(r)); x.watch(r,"mi-marks3"); show("replay",x.on(r)); m.typed(r,"open practice"); g.run("wait 0.4"); clk("f3-pick","Test one"); mk_=r.mark(); clk("f3-go","RESTART"); g.run("wait 2.5")
show("replay",x.on(r),"at",lp.here(r),"heading",g.get("camera","Transform.eulerAngles"),[l[:150] for l in r.said(mk_).splitlines() if "amera" in l or "off -" in l][:4]); pic("f3-after")
b_=lp.here(r); g.run("axis Vertical 1 0.6","wait 0.8"); show("walks",round(e2e.dist(b_,lp.here(r)),2)); end()
