mk=r.mark(); g.run("call static:TheForest.Utils.LocalPlayer Stats.JustSave","wait 8",errors_ok=True,timeout=60); show("save, switch off:",[l.split("] ",1)[-1][:150] for l in r.said(mk).splitlines()][:12])
show(g.run("call %s _self.ApplyCaveSweep"%SW)[0].lines)
