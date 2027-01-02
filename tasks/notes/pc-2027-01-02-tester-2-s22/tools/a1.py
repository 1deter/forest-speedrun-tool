r.cheats(GodMode=True,NoEnemies=True); g.run("tab close","wait 0.3")
show("on:",g.run("call %s _self.ApplyCaveSweep"%SW)[0].lines); r.undo("call %s _self.RemoveCaveSweep"%SW); show("off flag",[q.error or q.lines for q in g.run("get %s _caveSweepOff"%SW,errors_ok=True)])
g.run("call static:TheForest.Utils.LocalPlayer Stats.JustSave","wait 4",errors_ok=True,timeout=60); pic("a1-slots")
