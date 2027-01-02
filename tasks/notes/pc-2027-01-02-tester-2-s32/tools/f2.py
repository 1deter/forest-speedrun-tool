for on in ("false","true"):
    r.set("practicerun","_replayBuildingsCfg.Value",on); g.run("wait 1",S.SPIKES); x.watch(r,F7); g.run("wait 2.5"); show("buildings",on,"longest ms",S.longest(r)); x.leave(r); g.run("wait 1.5")
mk=S.show(r,F7); b.same(r,O7,["base"],"the base with the Church"); g.run(*S.stand(r,O7["at"]["base"]["t"])); r.shot("re-base"); x.leave(r); show(errs(mk)); sheet4("f2",["run-base","re-base"])
