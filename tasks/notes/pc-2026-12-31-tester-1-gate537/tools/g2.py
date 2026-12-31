def mk2(r,o):
    o["h"]=[male(n)[0] for n in (9,7)]
    face(o["h"][0]); [fa(h) for h in o["h"]]; g.run("wait 0.7"); face(o["h"][0]); s.moment(r,o,"g1")
r.cheats(NoEnemies=False)
o5=s.film(r,"e2e-fireG",[(1.5,mk2,None)]+[a for i in (2,3,4) for a in ((0,("wait 0.3",),None),(0,nx("g%d"%i),None))]+[(0,("wait 2",),None)],state={"hands":True})
r.cheats(NoEnemies=True); show({k:v["t"] for k,v in o5["at"].items()})
