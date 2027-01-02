# T-1551 6 and 9: a new run with the house low (where the replay bar is) and up left (where the HUD is), the WATCH with both on, then 1280x720
b.clean(r)
N="e2e-s33-icon%s"%time.strftime("%M%S")
def hut_(r_,o): o["hut"]=up("LeafShelter",636.0,-712.0)
def at_(yaw_,pit):
    return lambda r_,o: g.run(P_("Stand",636,-724,0),"wait 1.2","tp %.2f %.2f %.2f %.0f"%(*me(),yaw_),*S.tilt(pit),"wait 1.2")
O=S.film(r,N,[(1.5,hut_,None),(0,at_(0,0),"mid"),(0,at_(0,-38),"low"),(0,at_(0,-30),"low2"),(0,at_(38,22),"left"),(0,at_(44,26),"left2"),(0,("wait 0.5",),"end")],state={"hands":True})
show({k:v for k,v in O.items() if k not in("at","lists")}, list(O["at"]))
NM=("mid","low","low2","left","left2")
mk=S.show(r,N); show([l[:200] for l in r.said(mk).splitlines() if "Replay icons" in l])
for n in NM:
    g.run(*S.stand(r,O["at"][n]["t"])); g.run("call %s.TouchBar"%RC,"wait 0.3"); r.shot("bar-"+n); sm("bar-"+n,w=640)
