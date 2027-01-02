# Cave 2 on foot from outside, no death: where its door lets him in
t00=time.time(); r.cheats(GodMode=True,NoEnemies=True); b.clean(r); g.run("release all","tab close")
show("in cave, before",g.get(LP,"IsInCaves"))
for back in (7,10):
    ox,oz=-183.82+.613*back,1013.9+.79*back; g.run("tp %.2f 62 %.2f 217.8"%(ox,oz),"wait 4"); show("outside",back,me()); r.shot("k1-out%d"%back)
    g.run("axis Vertical 1 2.5","wait 2.7"); show("walked to",me()); r.shot("k1-door%d"%back); g.run("press Take","wait 0.6"); show("walking in",w14.walking(r))
    if w14.walking(r): w14.through(r); show("in",g.get(LP,"IsInCaves"),me()); r.shot("k1-in"); break
show("total",round(time.time()-t00,1)); ns=[n for n in("k1-out7","k1-door7","k1-out10","k1-door10","k1-in") if (r.folder/(n+".png")).exists()]; crop(ns,"k1",(0,0,1,1),480)
