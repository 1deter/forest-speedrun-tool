go(); rest("t546-a"); go(1); a=R("as captured")
m=r.mark(); q=g.run("capture t546-c","wait 0.2","capture t546-c","wait 5",timeout=120,errors_ok=True); show([c.error for c in q if c.error],cz(m),times(m),errs(m)); cmp(a,R("two captures at once"),"step 5, two captures")
m=r.mark(); q=g.run("restore t546-a","wait 0.3","capture t546-c","wait 5",timeout=120,errors_ok=True); show([c.error for c in q if c.error],cz(m),times(m),errs(m)); cmp(a,R("a capture right after a restore"),"step 5, restore then capture")
rest("t546-c"); cmp(a,R("that last file loaded"),"step 5, its file")
