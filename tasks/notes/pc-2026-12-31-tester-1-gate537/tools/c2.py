r.cheats(NoEnemies=False)
def mk(n,k):
    def beg(r,o):
        o["h"]=[male(9)[0] for _ in range(k)]
        me=x.here(r); g.run(*["set %s Transform.position %.2f,%.2f,%.2f"%(h,me[0]-7,me[1]-1,me[2]+2*i) for i,h in enumerate(o["h"])])
        face(o["h"][0]); [fa(h) for h in o["h"]]; g.run("wait 0.7"); face(o["h"][0]); s.moment(r,o,n+"1")
    return beg
def nx(n):
    def go(r,o): face(o["h"][0]); s.moment(r,o,n)
    return go
def filmed(sid,n,k): return s.film(r,sid,[(1.5,mk(n,k),None)]+[a for i in (2,3,4) for a in ((0,("wait 0.3",),None),(0,nx(n+str(i)),None))]+[(0,("wait 2",),None)],state={"hands":True})
o4=filmed("e2e-fireF","c",1); r.cheats(NoEnemies=True); show({k:v["t"] for k,v in o4["at"].items()},[l for l in o4["said"] if "actors" in l])
