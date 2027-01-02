show("on:",[q.lines[-1:] or q.error for q in g.run("call %s _self.ApplyCaveSweep"%SW,errors_ok=True)]); r.undo("call %s _self.RemoveCaveSweep"%SW); [trip("on %d"%i) for i in (1,2,3)]
