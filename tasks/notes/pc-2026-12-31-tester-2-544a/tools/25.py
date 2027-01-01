show(*[l.strip()[:150]+"\n" for l in g.run("members BurnableCloth",errors_ok=True)[0].lines if "(" in l][:40])
show(*[l.strip()[:150]+"\n" for l in g.run("members BurnableItem",errors_ok=True)[0].lines if "(" in l or "fuel" in l.lower() or "State" in l][:40])
show(g.run("type BurnableCloth 5 all max=20",errors_ok=True)[0].lines[:12])
g.run(*s.STASH); g.run(s.add(75),s.equip(75),"wait 2"); r.shot("25-firestick"); show(vals("get %s Inventory.RightHand._itemId"%ME,"get %s Inventory.LeftHand._itemId"%ME)); q=g.run("type BurnableItem 5 all max=10",errors_ok=True)[0]; show(q.error,q.lines[:8])
