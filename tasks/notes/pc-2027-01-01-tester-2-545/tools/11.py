far(2); MH=[h for n,h,_ in camp("Meds|Coins")]
for i in range(8):
    g.run("wait 4"); z=[zmarks(h) for h in MH]
    if all("T" not in a["spawned"] for a in z) : break
show("zones put away after about",4*(i+1)+3,"s",d.here(r)); o=camps("far"); keep(z1={n:v[:4] for n,v in o.items()})
