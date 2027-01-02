g.run("restart "+SD,"wait 2","axis Vertical 1 0.2","wait 12",timeout=200); b3=R31.settled(r,45)
show("after RESTART: taken one",R31.back(key,b3),"missing of the first list",R31.gone(b0,b3),"sticks",len(ST(b0)),len(ST(b3)))
for k_ in ("LOD_Rocks","LOD_Cliffs","LOD_Cliff","LOD_Rock"): show(k_,S.nearest(r,k_,120)[:6])
