ld=lambda m_: [l.split("] ",1)[-1][:170] for l in r.said(m_).splitlines() if re.search(r"skipped a cave|Unload|asset clean-up|[Ss]av(e|ing)",l)]
mk=r.mark(); g.run("call static:TheForest.Utils.LocalPlayer Stats.JustSave","wait 8",errors_ok=True,timeout=60); show("cave?",w14.in_cave(r),ld(mk)[:12],errs(mk),priv()); pic("t6")
show([q.error or q.lines[-1:] for q in g.run("call %s _self.RemoveCaveSweep"%SW,"get %s _caveSweepOff"%SW,errors_ok=True)])
