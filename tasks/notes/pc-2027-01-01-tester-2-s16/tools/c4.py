def stt(t): show("  ",t,"holding",f.holding(g),"scale",g.get("static:UnityEngine.Time","timeScale"),[(a[0][:4],a[1],k_) for a,k_ in zip(quick(enemies(150)),[S.value(g.run("get %s mutantAI.maleSkinny"%e[0],errors_ok=True)[0]) for e in enemies(150)])],[e[2] for e in enemies(150)])
es=enemies(150); show("fsm",[(h,fsm(h,"action_sleepingFSM")) for h,n,p in es]); h=thin(); b("call %s PlayMakerFSM[%s].SendEvent toNoise"%(h,fsm(h,"action_sleepingFSM"))); g.run("wait 3"); stt("lone one, a noise 3 s ago, in play"); pic("c4-lone")
# the same in a wait, all three
g.run("release all","restart "+SV,errors_ok=True,timeout=300); r.until("wait",lambda: f.holding(g),60); g.run("wait 1"); stt("wait")
g.run(*["call %s PlayMakerFSM[%s].SendEvent toNoise"%(h,fsm(h,"action_sleepingFSM")) for h,n,p in enemies(150)]); g.run("wait 2"); stt("noise to all in the wait"); g.run("axis Vertical -1 0.1","wait 3"); stt("3 s after the move")
