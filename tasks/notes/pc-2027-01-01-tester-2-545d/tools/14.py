S_=r.shared("side_by_side"); have_=lambda: S_.many(r,57); show("sticks",have_()); k=r.mark()
for h,at in S_.nearest(r,"PickUp",120,"stick")[:4]:
    g.run("set player Transform.position %.2f,%.2f,%.2f"%(at[0],at[1]+1.6,at[2]-1.1),"wait 1"); r.shared("buildings"); r.real("move",0,0,40,0,0.01); g.run("wait 0.3"); b("player"); n0=have_(); K("12",0.8); pic("14-e"); show(h,at,n0,have_())
    if have_()!=n0: break
show([l.split("] ",1)[-1][:170] for l in r.said(k).splitlines() if "item" in l.lower() and "Bridge" not in l][:6],errs(k))
