# T-2276 5 again: the words in the runner's own sight before, in and after the bag
SID="e2e-7-words"; BX,BZ=636.0,-705.0
def bomb(r,out):
    y=S.lib(r).here(r)[1]; g.run("tp %.1f %.2f %.1f 270"%(BX,y+0.3,BZ),*S.tilt(20),S.add(S.BOMB,1),S.equip(S.BOMB),"wait 2","press Fire1 6","wait 7","tp %.1f %.2f %.1f 270"%(BX+7,y+0.5,BZ),*S.tilt(5),"wait 1")
def lift(r,out): g.run(*R28.bag_open) if not callable(R28.bag_open) else R28.bag_open(r,out)
out=S.film(r,SID,[(1.5,bomb,"blast"),(13,lift,"bag"),(17,R28.bag_shut,"out")],state={"hands":True})
mk=S.show(r,SID); t={k:v["t"] for k,v in out["at"].items()}; show(t)
S.view(r,"FirstPerson")
for n,q in (("before",t["bag"]-2.2),("bag",t["bag"]),("bag2",t["bag"]+1),("out",t["out"])): g.run(*S.stand(r,q)); S.faded(r); r.shot("x-"+n)
S.view(r,"Free"); g.run(*S.stand(r,t["bag"])); show("view",[l for l in g.run("get %s._view"%S.runner(r),errors_ok=True)[0].lines]); S.faded(r); r.shot("x-Free"); S.view(r,"FirstPerson"); S.over(r,mk)
