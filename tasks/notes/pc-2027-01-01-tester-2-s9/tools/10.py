t0=time.time(); sid="e2e-s9-guns"; y=x.calm(r)
for q in S.nearest(r,"MultiThrowerProjectile",200): g.run("destroy "+q[0],errors_ok=True)
if thrower()[2]: g.run("destroy MultiThrowerBuilt(Clone)","wait 1",errors_ok=True)
S.named(r,S.MEAT)
def back(*more): g.run("tp %.2f %.2f %.2f 300"%(F.X+2,y+0.2,F.Z),*more)
def gun(item,ammo,*fire):
    def go(r,out):
        g.run(*S.STASH); back(*S.tilt(-35)); g.run(S.add(item),S.add(ammo,5),S.equip(item),"wait 2.5"); had=S.many(r,ammo)
        g.run(*fire); out.setdefault("shots",[]).append((item,S.value(g.run("get static:TheForest.Utils.LocalPlayer Inventory.RightHand._itemId")[0]),had))
    return go
def count(ammo): return lambda r,out: out["shots"].append((ammo,"left",S.many(r,ammo)))
def eat(r,out):
    g.run(S.add(S.MEAT,1),"call static:TheForest.Utils.LocalPlayer Inventory.ToggleInventory","wait 1.2"); q=g.run("type InventoryItemView 9000 max=400")[0].lines; o=[]
    for w_ in ("Soda_Inv","GenericMeat_inv1","chocolateBar","BlueBerries_Inv"):
        h=next((re.match(r"\s*(#-?\d+)",l).group(1) for l in q if w_ in l and "SmallG" not in l),None)
        if h: a=g.run("call %s InventoryItemView.UseEdible"%h,"wait 0.5",errors_ok=True)[0]; o.append((w_,a.error or a.lines))
    g.run("call static:TheForest.Utils.LocalPlayer Inventory.ToggleInventory","wait 0.8"); out["ate"]=o
def house(r,out): out["built"]=up("LeafShelter",F.X+6,F.Z+14)
def bomb(r,out): w1=r.load("x") if False else None
mk=r.mark()
out=S.film(r,sid,[(1.2,gun(281,82,"hold Fire1 1.5","wait 1.65"),"stone-flies"),(0,count(82),None),(0,("wait 1.2",),None),(0,gun(44,107,"press Fire1","wait 0.9"),"flare-flies"),(0,("wait 2.5",),"flare-later"),(0,count(107),None),(0,eat,None),(0,house,"house"),(0,lambda r,o:(K("01",3.0),K("01",1.0)),"unpaused")],state={"hands":True})
show({k:round(v["t"],2) for k,v in out["at"].items()},out.get("shots"),out.get("ate"),out.get("built")); show([l[22:200] for l in out["said"] if "props" in l or "keys" in l or "Warning" in l]); show("errs",errs(mk)[:5]); show("s",round(time.time()-t0))
