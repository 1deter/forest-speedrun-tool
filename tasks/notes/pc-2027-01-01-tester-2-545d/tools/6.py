B=r.shared("buildings"); g.run(B.probe("Stand",636,-714,0),"wait 2"); show([B.said(a)[-100:] for a in g.run(B.probe("Build",636.5,-705.3,4),"wait 2.5",errors_ok=True)][:1]); pic("6-leaf")
g.run(B.probe("Stand",636,-690,0),"wait 2"); show([B.said(a)[-100:] for a in g.run(B.probe("Build",636,-670,25),"wait 2.5",errors_ok=True)][:1]); pic("6-floor")
show([l.split("] ",1)[-1][:190] for l in r.log.since(0).splitlines() if "Replay: " in l and ("Floor" in l or "Leaf" in l or "Dock" in l)]); show(errs(r.mark()))
