# T-2253 5: a wall with a door, its lock's picture in view, the bag opened and shut; beside it a fire built before the run, lit in it
SID="e2e-6-lock"; DX,DZ=636.0,-711.0; FX,FZ=654.0,-711.0
BB.clean(r); show("door",BB.must(r,"WallDoorway",DX,DZ,back=9)); show("fire",BB.must(r,"Fire",FX,FZ))
for d in (3,2.2,1.6): g.run(BB.probe("Stand",DX,DZ-d,0),"wait 1"); r.shot("lock-%s"%d)
def door(r,out): g.run(BB.probe("Stand",DX,DZ-2.2,0),"wait 1")
def dark(r,out): g.run(*BB.look_at(FX,FZ,back=3),"wait 1")
def lit(r,out): show("lit",BB.light(r,FX,FZ)); g.run("wait 2.5")
out=S.film(r,SID,[(1.5,door,"lock"),(4,R28.bag_open,"in-bag"),(7.5,("call %s Inventory.ToggleInventory"%S.ME,),"at-once"),(9,None,"later"),(11,dark,"dark"),(14,lit,"burns")],state={"hands":True})
show({k:round(v["t"],2) for k,v in out["at"].items()}); show("said",[l[-130:] for l in out["said"] if "icon" in l or "Warn" in l])
mk=S.show(r,SID); S.beside(r,out,("lock","at-once","later"),"the lock's picture, before the bag and right after it"); S.beside(r,out,("dark","burns"),"a built fire, out and lit")
t=out["at"]["at-once"]["t"]
for i,d in enumerate((-0.3,-0.15,0.15)): g.run(*S.stand(r,t+d)); r.shot("edge%d"%i)
S.over(r,mk)
