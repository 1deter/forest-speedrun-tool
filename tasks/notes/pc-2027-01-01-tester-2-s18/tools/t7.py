mk=r.mark(); TG="call static:TheForest.Utils.LocalPlayer Inventory.TogglePauseMenu"; PR=e2e.PLUGIN+" "+g.mod("practicerun")+"."
g.run("tp 633.6 95.3 -699 270","wait 0.3"); six.finish(r,six.AGAIN)
x.watch(r,six.AGAIN); g.run("wait 1.5"); S.hold(r); g.run(*S.stand(r,7.8)); g.run("wait 1"); b("get %s_labelCount"%PR,"get %s_labelText[0].text"%PR); pic("t6-rep"); g.run(TG,"wait 1"); pic("t6-menu"); g.run(TG,"wait 0.3"); pic("t6-back"); x.leave(r); show(errs(mk))
