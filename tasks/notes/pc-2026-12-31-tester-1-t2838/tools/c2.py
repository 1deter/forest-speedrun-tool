r.cheats(NoEnemies=False)
def beg(r,o):
    h,at=male(9); o["h"]=h; face(h); fa(h); g.run("wait 0.7"); face(h); s.moment(r,o,"c1")
def quick(n):
    def go(r,o): face(o["h"]); s.moment(r,o,n)
    return go
o4=s.film(r,"e2e-fireF",[(1.5,beg,None),(0,("wait 0.3",),None),(0,quick("c2"),None),(0,("wait 0.3",),None),(0,quick("c3"),None),(0,("wait 0.3",),None),(0,quick("c4"),None),(0,("wait 3",),None)],state={"hands":True})
r.cheats(NoEnemies=True); show({k:v["t"] for k,v in o4["at"].items()})
