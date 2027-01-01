show([q.error or q.lines[-1:] for q in g.run("call %s _self.RemoveCaveSweep"%SW,"get %s _caveSweepOff"%SW,errors_ok=True)]); show(errs(0) if 0 else "")
