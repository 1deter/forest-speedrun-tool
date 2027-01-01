# a pot of water on a lit fire by the C key, then what it is made of
t0=time.time(); R33=r.shared("33_fires_food"); FA=R33.A; BB.clean(r); g.run("set static:Cheats NoEnemies true",errors_ok=True)
BB.must(r,"Fire",*FA); show("lit",BB.light(r,*FA)); fh=BB.of(r,"Fire2",*FA)[0][0]
b("get %s Fire2.waterCleaningItem._itemId"%fh,"get %s Fire2.waterCleaningItem._cookPrefab"%fh)
equip=r.shared("side_by_side").equip; add=r.shared("side_by_side").add
g.run(add(142,1),equip(142),"wait 2",errors_ok=True); b("get %s Inventory.RightHand._itemId"%LP,"get %s Inventory.RightHand.ActiveBonus"%LP)
g.run(*BB.look_at(*FA,back=2.2),*S.tilt(35),"wait 0.5"); pic("pot-held"); show(round(time.time()-t0))
