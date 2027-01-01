# the lock again: walked up to from the bar's side; what the door is made of; and the built fire looked down at
DX,DZ=636.0,-711.0; r.cheats(GodMode=True,NoEnemies=True)
g.run(*S.STASH,BB.probe("Stand",DX,DZ+4,180),"wait 1")
for i in range(5): g.run("axis Vertical 1 0.25","wait 0.6"); r.shot("wk%d"%i); show(i,[round(v,2) for v in S.lib(r).here(r)])
show([l[:150] for l in g.run("find WallDoorBuilt",errors_ok=True)[0].lines][:6])
h=[re.search(r"#-?\d+",l) for l in g.run("find WallDoorBuilt",errors_ok=True)[0].lines]; h=[q.group(0) for q in h if q]
if h: show([l[:140] for l in g.run("inspect %s"%h[0],errors_ok=True)[0].lines][:40])
g.run(BB.probe("Stand",654.0,-713.2,0),"wait 0.5",*S.tilt(45),"wait 1"); r.shot("firedown")
