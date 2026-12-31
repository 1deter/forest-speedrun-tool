def mk3(r,o):
    [male(n) for n in (9,7)]; o["h"]=[e[0] for e in enemies() if e2e.dist(e[1],x.here(r))<45]; show("lit",len(o["h"]))
    face(o["h"][-1]); [fa(h) for h in o["h"]]; g.run("wait 0.7"); face(o["h"][0]); s.moment(r,o,"h1")
r.cheats(NoEnemies=False)
o6=s.film(r,"e2e-fireH",[(1.5,mk3,None)]+[a for i in (2,3) for a in ((0,("wait 0.3",),None),(0,nx("h%d"%i),None))]+[(0,("wait 2",),None)],state={"hands":True})
r.cheats(NoEnemies=True); show({k:v["t"] for k,v in o6["at"].items()})
