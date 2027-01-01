g.run("release all","set static:Cheats NoEnemies false","tp 545 56 -13 270","wait 2","capture e2e-t2284-surf",errors_ok=True,timeout=100)
g.run("restore e2e-t2284-surf load","wait 3","tp -553 -2.6 844","wait 8",errors_ok=True,timeout=300); world("cave after a Full load of a surface state")
show([l.strip()[:110] for l in g.run("type spawnMutants 60 max=8")[0].lines])
