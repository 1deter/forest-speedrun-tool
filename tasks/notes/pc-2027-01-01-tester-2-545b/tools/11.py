r.set("deaths","_choiceCfg.Value","ReloadSave"); r.set("deathtools","_inPlaceCfg.Value","true"); r.cheats(GodMode=False,NoEnemies=True)
for i in range(2):
    g.run("tp 1283.92 -70.59 612.88","wait 4"); h=feet(); m=r.mark(); g.run("call player PlayerStats.Hit 1000 true Physical","wait 5",timeout=90,errors_ok=True)
    r.until("in the game again",lambda: e2e.in_game(g),60); g.run("wait 2"); show("death",i+1,*h,"->",*feet()); show([l.split("] ",1)[-1][:520] for l in r.said(m).splitlines() if "eath" in l or "in place" in l or "fall ended" in l],errs(m)); r.shot("11-death-%d"%i)
r.cheats(GodMode=True,NoEnemies=True)
