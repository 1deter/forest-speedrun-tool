S_=r.shared("side_by_side"); have_=lambda: S_.many(r,57); k=r.mark()
g.run(r.shared("buildings").probe("Stand",560,-600,0),"wait 5"); L_=S_.nearest(r,"PickUp",60,"stick")[:3]; show(L_)
for h,at in L_:
    g.run("set player Transform.position %.2f,%.2f,%.2f"%(at[0],at[1]+1.6,at[2]-1.1),"wait 1"); r.real("move",0,20,0,45,0.01); g.run("wait 0.5"); pic("16-look"); b("player"); K("12",0.8); how="E"
    if not have_(): show(g.run("call %s PickUp.GrabEnter"%h,"wait 0.3",errors_ok=True)[0].error); K("12",0.8); how="GrabEnter, E"
    pic("16-e"); show(h,at,how,have_())
    if have_(): break
show([l.split("] ",1)[-1][:170] for l in r.said(k).splitlines() if "item" in l.lower() and "Bridge" not in l][:6],errs(k))
