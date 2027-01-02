# where he is, which sharks there are, what the view shows
show(g.run("get player Transform.position","get player PlayerStats.Health","get static:Cheats GodMode","get static:Cheats NoEnemies",errors_ok=True)[0].lines); r.shot("p0"); show(r.folder/"p0.png")
for k in ("Fish","sharkAi","spawnFish","FishSpawner"): show(k,[(p[0],[round(c) for c in p[1]]) for p in S.nearest(r,k,200)][:6])
show(g.run("type Fish 300 max=12",errors_ok=True)[0].lines[:12]); i=Image.open(r.folder/"p0.png").convert("RGB"); i.resize((700,394)).save("C:/ForestCopies/s28-p0.jpg")
