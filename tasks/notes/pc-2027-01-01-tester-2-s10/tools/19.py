# the run with 21 arrows on the ground begins: shoots and leaves the run on, standing there
t0=time.time(); sid="e2e-s10-arrows"; y=x.calm(r); r.set("mainwindow","Host.MeasureModules","true")
x.clock(r).make_state(r,sid,(F.X,y,F.Z),narrow=True,hands=True) if not x.files(r).in_list(r,sid) else None
BOW=79; g.run("release all","tab close","select "+sid,"restart "+sid,timeout=100); r.until("first move",lambda: x.first(r).holding(g),60)
g.run("wait 0.5","axis Vertical 1 0.3","wait 0.5"); g.run("tp %.2f %.2f %.2f 300"%(F.X+2,y+0.2,F.Z-2),*S.tilt(20)); g.run(S.add(BOW),S.add(83,30),S.equip(BOW),"wait 2.5"); had=S.many(r,83)
for k in range(21): 
    if k%7==0: g.run(S.add(83,30))
    g.run("hold Fire1 1.1","wait 1.35")
show("arrows",had,S.many(r,83),len(S.nearest(r,"arrowTrajectory",60)),"clock",S.value(g.run(S.elapsed(r))[0]),round(time.time()-t0))
