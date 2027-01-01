m=r.mark(); q=g.run("restore t545b-away","wait 3",timeout=120,errors_ok=True); show("Quick load",q[0].error,feet(),short(m),errs(m)); r.shot("14-quick")
m=r.mark(); q=g.run("restore t545b-away load","wait 4",timeout=200,errors_ok=True); show("Full load",q[0].error,feet(),[l.split("] ",1)[-1][:260] for l in r.said(m).splitlines() if "avestate restore" in l][-2:],errs(m)); r.shot("14-full")
