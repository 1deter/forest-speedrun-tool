mk=r.mark(); TG="call static:TheForest.Utils.LocalPlayer Inventory.TogglePauseMenu"; PR=e2e.PLUGIN+" "+g.mod("practicerun")+"."
g.run("release all","tab close"); p.show(r,six.LIVE); clk("t9-row","0:09.005"); show([q for q in texts("t9x") if "WATCH" in q.upper()]); clk("t9-w","WATCH",last=True)
r.until("replay",lambda: x.on(r),30); g.run("wait 1.5"); S.hold(r)
for t_ in (7.0,): g.run(*S.stand(r,t_)); g.run("wait 1"); b("get %s_labelCount"%PR,"get %s_labelText[0].text"%PR,"get %s_markCount"%PR); pic("t6-rep")
g.run(TG,"wait 1"); pic("t6-menu"); g.run(TG,"wait 0.3"); pic("t6-back"); x.leave(r); show(errs(mk))
