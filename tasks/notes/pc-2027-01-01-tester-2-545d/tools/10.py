inn=lambda: g.get(LP,"IsInCaves"); k=r.mark(); r.real("key",0,"1f",1.5); g.run("wait 0.4"); pic("10-back"); K("12",0.8)
try: r.until("out of the cave",lambda: inn()=="False",12)
except Exception as e: show(str(e)[:200])
g.run("wait 2.5"); b("player"); pic("10-out"); show(errs(k))
n=None
for mod in ("side_by_side","replays","30_plants_trees"):
    f=getattr(r.shared(mod),"nearest",None)
    if f: n=f(r,"PickUp",60,"Stick")[:4]; show(mod,n); break
