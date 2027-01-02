# T-1255's picture small; T-1258: where the geese are, from the shore
def small(n,out=None,box=None,w=800):
    i=Image.open(r.folder/(n+".png")).convert("RGB"); i=i.crop(box) if box else i; i=i.resize((w,int(i.height*w/i.width)),Image.LANCZOS); i.save("C:/ForestCopies/s22-%s.jpg"%(out or n),quality=85)
small("in-shark"); x.leave(r); g.run("set static:Cheats GodMode true","set static:Cheats NoEnemies true","set player PlayerStats.Health 100",errors_ok=True)
g.run("tp 642 66 402.7 90","wait 4"); show("me",g.run("get player transform.position")[0].lines); q=S.nearest(r,"gooseController",5000); show("flocks",q)
gs=[l[:110] for l in g.run("find gooseGo 5000",errors_ok=True)[0].lines]; show(gs[:10]); r.shot("lake"); small("lake")
for h_,a_ in q: show([l[:120] for l in g.run("fields %s gooseController"%h_,errors_ok=True)[0].lines][:30])
