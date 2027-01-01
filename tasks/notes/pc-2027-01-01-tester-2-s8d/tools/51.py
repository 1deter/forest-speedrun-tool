# the pot with water put on by C, then what stands there
g.run("set %s Inventory.RightHand.ActiveBonus CleanWater"%LP,errors_ok=True); b("get %s Inventory.RightHand.ActiveBonus"%LP)
g.run(*BB.look_at(*FA,back=3),*S.tilt(40),"wait 1"); mk=r.mark(); K("2e",1.5); show("bag",S.many(r,142)); h=BB.of(r,"CookStew",*FA); show(h[:3],BB.of(r,"Cook",*FA)[:3]); pic("pot-on"); show(errs(mk)[:3])
if h:
    h=h[0][0]; b("get %s GameObject"%h,"get %s CookStew._cookController"%h,"get %s CookStew._eatController"%h,"get %s CookStew._dryCooking"%h)
    show([S.value(v) for v in g.run(*["get %s CookStew._stewItems[%d]._itemId"%(h,i) for i in range(14)],errors_ok=True) if not v.error])
