# the thrower with a rock put in it: Quick load at the seat, then the exit first and RESTART; the rock kept or not
HO=S.nearest(r,"MultiThrowerItemHolder",60)[0]; ho=HO[0]; tp=HO[1]; ROCK=53
def ld(t): show(t,"items",[S.value(a) for a in g.run(*["get %s MultiThrowerItemHolder._items[%d]"%(ho,i) for i in range(3)],errors_ok=True)],"basket",[S.value(a) if not a.error else a.error[:40] for a in g.run("get %s MultiThrowerItemHolder._anim.ammoCount"%ho,"get %s MultiThrowerItemHolder._nextItemIndex"%ho,errors_ok=True)])
g.run("tp %.2f %.2f %.2f 180"%(tp[0],LAND[1]+.3,tp[2]+1.2),"wait 0.6"); ld("empty")
g.run(S.add(ROCK,2),S.equip(ROCK),"wait 1.2","call %s MultiThrowerItemHolder.GrabEnter"%ho,"set %s MultiThrowerItemHolder._currentAddItem 32"%ho,"wait 0.2","press Craft","wait 0.5","call %s MultiThrowerItemHolder.GrabExit"%ho,errors_ok=True); ld("loaded"); g.run(*S.STASH); g.run("wait 0.6")
sit(); g.run("wait 2"); ts("seat, rock"); ld("  "); r.shot("h2"); small("h2")
g.run("restore e2e-s26-th","wait 1",timeout=240); ts("QUICK LOAD"); ld("  "); g.run("press Take","wait 1.2"); ts("Take")
g.run(S.add(ROCK,2),S.equip(ROCK),"wait 1.2","call %s MultiThrowerItemHolder.GrabEnter"%ho,"set %s MultiThrowerItemHolder._currentAddItem 32"%ho,"wait 0.2","press Craft","wait 0.5","call %s MultiThrowerItemHolder.GrabExit"%ho,*S.STASH,errors_ok=True); ld("loaded again")
sit(); g.run("wait 2"); ts("seat"); ld("  "); g.run(OUT,"restart e2e-s26-thr","wait 1.3",timeout=240,errors_ok=True); ts("exit, RESTART"); ld("  "); walk()
