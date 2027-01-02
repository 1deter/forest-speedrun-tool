# the base with the Church really up (finished where its trigger lies), the fire lit; WATCH's longest frame, buildings off and on
b.clean(r); PL=dict(LeafShelter=(636.0,-712.0),Tower=(660.0,-712.0),Church=(612.0,-712.0))
def base_(r_,o):
    o["up"]={k:up(k,*at,back=10) for k,at in PL.items()}; o["fire"]=b.put(r,"Fire",636.0,-735.0,back=10,reach=10); q=b.of(r,"Fire2",636.0,-735.0,within=10); o["lit"]=b.light(r,q[0][1][0],q[0][1][2]) if q else None; g.run(P_("Stand",630,-745,0),"wait 2")
F7="e2e-s32-church%s"%time.strftime("%M%S")
O7=S.film(r,F7,[(1.2,base_,None),(0,SN("base",625,-712,26),None),(0,("wait 0.3",),"end")],state={"hands":True}); show(O7.get("up"),O7.get("fire"),O7.get("lit"),[l[21:160] for l in O7["said"] if "buildings: the run" in l])
