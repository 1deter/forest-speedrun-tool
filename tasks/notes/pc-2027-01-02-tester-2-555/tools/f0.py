g.run(R31.at(R31.PLAIN),"wait 14"); show("PickUps",S.nearest(r,"PickUp",40)[:12]); show("sticks",S.nearest(r,"PickUp",40,"Stick")[:6])
for k_ in ("LOD_Rocks","LOD_Cliffs"): show(k_,S.nearest(r,k_,90)[:5])
SD="t1226-stick"; oS=S.film(r,SD,[(2,(R31.at(R31.MEADOW),"wait 3"),"far"),(0,("wait 1",),"end")],state={"hands":True},at=R31.PLAIN); show({k:round(v["t"],1) for k,v in oS["at"].items()})
