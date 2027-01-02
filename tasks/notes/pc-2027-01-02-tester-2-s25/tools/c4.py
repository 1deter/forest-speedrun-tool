# T-2889 4: Go to a spot without a start state, from the chair and from the oar
e2e.segments(r.context(),F.spot("e2e-s25-go",660.0,LAND[1]+.1,-690.0)); g.run("wait 0.5")
if not S.nearest(r,"activateBench",80): g.run("restart e2e-s25-chair","wait 1",timeout=300)
chair(); fr_("sits"); mk=r.mark(); q=g.run("go e2e-s25-go","wait 0.3",errors_ok=True); show([v.error for v in q if v.error]); fr_("Go from the chair"); walk(); g.run("wait 1"); fr_("2 s on"); show(says(mk),errs(mk)[:3])
raft(); h=seat(); row(h,4); fr_("rowing"); mk=r.mark(); g.run("go e2e-s25-go","wait 0.1",errors_ok=True); fr_("Go from the oar"); g.run("wait 0.7"); fr_("0.9 s on"); walk(); r.shot("o4"); small("o4"); show(says(mk),errs(mk)[:3],"raft",rafts()[0][1])
