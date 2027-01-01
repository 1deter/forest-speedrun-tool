# step 2, 6, and step 1's picture: WATCH a run without a pot, the own pot with two things on the fire; then RESTART
BB.clean(r); litfire(); put_pot(); ingredient(); g.run("wait 1"); ingredient(True); show("on",lying(),clock_()); g.run(R33.home(r),"wait 1")
o=S.known(r,SPOT); t0=time.time(); mk=S.show(r,SPOT); show("replay on",x.on(r),"%.1f s after WATCH was pressed"%(time.time()-t0),lying(),"own",len(pots()))
g.run("wait 1"); above("s2-in-2s"); tog(); g.run("wait 9"); show("+11",lying(),"clock",clock()); S.hold(r); pic("s2-in-10s")
x.leave(r); g.run("wait 2"); show("after ESC",lying(),clock_()); move_(); view_(); pic("s2-after"); show(said_(mk))
mk=again_(SPOT); g.run("wait 2"); show("RESTART +2",lying(),"own",len(pots())); move_(); view_(); pic("s1-after"); show(said_(mk),lying())
