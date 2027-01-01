# T-2276: one run: walks, the book 3 s, a bomb beside him, the bag 4 s
SID="e2e-7-view"; BX,BZ=636.0,-705.0; L_=R28.LENS
def bomb(r,out):
    y=S.lib(r).here(r)[1]; g.run("tp %.1f %.2f %.1f 270"%(BX,y+0.3,BZ),*S.tilt(20),S.add(S.BOMB,1),S.equip(S.BOMB),"wait 2","press Fire1 6","wait 7")
out=S.film(r,SID,[(1.5,None,"walks"),(3,("call %s Create.OpenBook"%S.ME,"wait 1.5"),"book"),(7,("call %s Create.CloseTheBook false"%S.ME,"wait 1.5"),"shut"),
  (10,bomb,"blast"),(21,R28.bag_open,"bag"),(25,R28.bag_shut,"out")],state={"hands":True},more=(L_,))
show({k:{q:(round(v,2) if isinstance(v,float) else v) for q,v in d.items() if q in("t",)} for k,d in out["at"].items()})
show("own",g.get(*L_.split(" ")),[l[-150:] for l in out["said"]][:6])
