# T-2253 5: the lock's picture over the door's bar, the bag opened and shut
SID="e2e-6-lock2"; px,py,pz=631.14,95.59,-692.1
def door(r,out): g.run("tp %.2f %.2f %.2f 270"%(px+2,py+0.3,pz),*S.tilt(25),"wait 1.2")
out=S.film(r,SID,[(1.5,door,"lock"),(4,R28.bag_open,"in-bag"),(7.5,("call %s Inventory.ToggleInventory"%S.ME,),"at-once"),(9,None,"later")],state={"hands":True})
show({k:round(v["t"],2) for k,v in out["at"].items()}); mk=S.show(r,SID); S.beside(r,out,("lock","in-bag","at-once","later"),"the lock's picture, before the bag and right after it")
t=out["at"]["at-once"]["t"]
for i,d in enumerate((-0.4,-0.3,-0.2,-0.1)): g.run(*S.stand(r,t+d)); r.shot("lke%d"%i)
S.over(r,mk)
