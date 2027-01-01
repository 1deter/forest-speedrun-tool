PR=lambda q: x.get(r,q); show("knocked",[sb.value(b_) or b_.error for b_ in g.run("get %s AnimControl.knockedDown"%sb.ME,"get %s Stats.Dead"%sb.ME,"get %s AnimControl.onRope"%sb.ME,errors_ok=True)],lp.here(r))
g.run("release all","tab close","restart mi-marks3",timeout=200); g.run("wait 2"); show("holding",F.holding(g),lp.here(r)); g.run("axis Vertical 1 0.3","wait 1"); g.run("call player Transform.Rotate 0,0,0",errors_ok=True)
for k,v_ in enumerate(("on","off","on")):
    r.option("features.Views",v_); g.run("wait 1.3"); show("Views",v_,"labels",PR("_labelCount"),"source",PR("_replaySource")); pic("f2-v%d"%k)
# the lock: run mode begun by its own call (no official run starts beside the practice file), freecam's key, its row, then off
RM="%s %s.Ctx.Run"%(e2e.PLUGIN,g.mod("debugview")); mk_=r.mark(); q=g.run('call %s.Begin "test" "test" null'%RM,"wait 0.3",errors_ok=True); show("begun",[b_.error for b_ in q],g.get(e2e.PLUGIN,g.mod("debugview")+".Ctx.Run.Active"))
K("37",0.8); show("freecam",vg("_freeCamOn")); pic("f2-key"); show([l[:160] for l in r.said(mk_).splitlines() if "Run mode" in l]); g.run('call %s.End "the step ended"'%RM,"wait 0.3"); K("37",0.8); show("after the run, by its key",vg("_freeCamOn")); K("37",0.5); end()
