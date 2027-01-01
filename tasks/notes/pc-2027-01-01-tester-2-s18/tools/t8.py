mk=r.mark(); TG="call static:TheForest.Utils.LocalPlayer Inventory.TogglePauseMenu"; PR=e2e.PLUGIN+" "+g.mod("practicerun")+"."
six.place(r,six.FIVE); g.run("axis Vertical 1 0.3","wait 0.4"); show(up("TrapSpikedWall",640,-700)); g.run("tp 648.5 95.2 -693 245","wait 1.5"); t_=S.number(g.run(S.elapsed(r))[0]); show("clock",t_); g.run("tp 648.5 95.2 -693 270"); pic("t8-run")
six.finish(r,six.FIVE)
x.watch(r,six.FIVE); g.run("wait 1.5"); S.hold(r); g.run(*S.stand(r,t_-0.5)); g.run("wait 1"); b("get %s_labelCount"%PR,"get %s_labelText[0].text"%PR); pic("t6-rep"); g.run(TG,"wait 1"); pic("t6-menu"); g.run(TG,"wait 0.3"); pic("t6-back"); x.leave(r); show(errs(mk))
