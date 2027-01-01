# T-2296 8: a start state with a pot of one thing; RESTART; RESTART after a second thing went in
t0=time.time(); SP="e2e-r33-food-pot2"
def ready(r):
    BB.must(r,"Fire",*FA); BB.light(r,*FA); show("pots",put_pot()); ingredient(); show("at the capture",potinfo()); g.run("press Use 1",R33.home(r),"wait 0.5",errors_ok=True); return []
R33.food_state(r,SP,ready); mk=r.mark(); show("after the capture",potinfo())
for i in range(2):
    R33.again(r,SP); show("RESTART",i,potinfo(),"lit",BB.lit(r,*FA)); view_(); pic("pot-re%d"%i)
    if i==0: show("bag",[S.many(r,q) for q in (76,35,123)]); ingredient(True); show("one more in",potinfo()); pic("pot-more")
show([l[-170:] for l in r.said(mk).splitlines() if "FoodKeeper" in l],errs(mk)[:3],"s",round(time.time()-t0))
