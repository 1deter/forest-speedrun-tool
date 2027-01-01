es=enemies(150); g.run(*["call %s PlayMakerFSM[2].SendEvent toNoise"%e[0] for e in es],"wait 4",errors_ok=True); show("roused",[(a[0],a[1]) for a in quick(enemies(150))],hp())
h=thin(); mk=r.mark(); slay(h); g.run("wait 2.7"); show("3.5 s after the hit",hp()); load("M5",5); show("game's errors",gerr(mk))
g.run("wait 6"); world("11 s after"); show(hp())
g.run("tp -556.5 -3.8 848.5 155",*S.tilt(25),errors_ok=True); g.run("set %s %s.Fullbright true"%(e2e.PLUGIN,g.mod("views")),"wait 1",errors_ok=True); pic("M5-bright"); g.run("set %s %s.Fullbright false"%(e2e.PLUGIN,g.mod("views")),errors_ok=True)
