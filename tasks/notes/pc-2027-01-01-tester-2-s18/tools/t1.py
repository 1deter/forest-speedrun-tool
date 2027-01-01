mk=r.mark(); six.make(r); x.calm(r); PR=e2e.PLUGIN+" "+g.mod("practicerun")+"."; RT=e2e.PLUGIN+" "+g.mod("runtimer")+"."
b("call %sSetMarkMode Labels"%PR,"get %sMarkSettings.Mode"%PR,"set %s_extraCfg.Value pb,last"%PR,"get %s_showLines"%PR,"set %s_replayMarkersCfg.Value true"%PR,"get static:ForestOverlay.Data.MarkSpec Default")
six.ride(r,six.LIVE); w.dismiss(r) if hasattr(w,"dismiss") else g.run("press Esc","wait 0.5",errors_ok=True)
six.place(r,six.LIVE); g.run("axis Vertical 1 0.8","wait 0.9")
show("built",up("TrapSpikedWall",637,-697)); g.run("tp 644 95.2 -693 270","wait 0.5"); six.finish(r,six.LIVE); pic("t1-end")
show("runs",len(x.files(r).runs(six.LIVE)),errs(mk))
