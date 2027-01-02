mk=r.mark(); r.real("click",0.1,1560,672); g.run("wait 1.2"); pic("a2-clicked"); g.run("wait 6"); pic("a2-after")
show("LOG","\n".join([l[:220] for l in r.said(mk).splitlines() if l.strip()][:30])); show(errs(mk))
