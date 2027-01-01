# T-1344: the field of view: walking, the book, the bow drawn, the camcorder up, the bag
SID="e2e-6-view"; L_=R28.LENS
def bow(r,out):
    g.run(*S.STASH,S.add(U.BOW),S.add(S.ARROW,5),S.equip(U.BOW),"wait 2.5","hold Fire1 4","wait 1.5")
def cam(r,out):
    g.run(*S.STASH,S.add(267),"call %s Inventory.Equip 267 false"%S.ME,"wait 2"); show("hand",g.run("get %s Inventory.RightHand._itemId"%S.ME,"get %s Inventory.LeftHand._itemId"%S.ME,errors_ok=True)[0].lines)
def up_(r,out): g.run("hold AltFire 4","wait 1.5")
out=S.film(r,SID,[(1.5,None,"walks"),(3,("call %s Create.OpenBook"%S.ME,"wait 2"),"book"),(8,("call %s Create.CloseTheBook false"%S.ME,"wait 2"),"shut"),
  (11,bow,"bow"),(20,cam,"cam-held"),(25,up_,"cam-up"),(31,("release all","wait 0.5"),None),(32,R28.bag_open,"bag"),(35,R28.bag_shut,"end")],state={"hands":True},more=(L_,))
show({k:(round(v["t"],2),(v["more"][0] or "")[:8]) for k,v in out["at"].items()}); show(out["said"][:1])
