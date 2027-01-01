t0=time.time(); g.run("release all","tab close")
y=x.calm(r); ix={}
for i,b_ in enumerate(g.run(*["get static:TheForest.Items.ItemDatabase Items[%d]._id"%i for i in range(200)],errors_ok=True)):
    v=S.value(b_) if not b_.error else None
    if v in ("29","53","71"): ix[int(v)]=i
show("index",ix); show("thrower",thrower())
if not thrower()[2]: S.raised(r,"RockThrower",(F.X-9,y,F.Z-9))
h,an,ho=thrower(); tp=S.nearest(r,"MultiThrowerItemHolder",80)[0][1]; show(tp)
g.run("tp %.2f %.2f %.2f 180"%(tp[0],y+0.3,tp[2]+1.2),"wait 1")
for it in (29,53,71):
    g.run(S.add(it,2),S.equip(it),"wait 2",errors_ok=True); g.run("call %s MultiThrowerItemHolder.GrabEnter"%ho,"set %s MultiThrowerItemHolder._currentAddItem %d"%(ho,ix[it]),"wait 0.3",errors_ok=True)
    had=S.many(r,it); g.run("press Craft","wait 0.6")
    show(it,had,S.many(r,it),[S.value(a) for a in g.run("get %s MultiThrowerItemHolder._nextItemIndex"%ho,"get %s MultiThrowerItemHolder._items[0]"%ho,"get %s MultiThrowerItemHolder._items[1]"%ho,"get %s MultiThrowerItemHolder._items[2]"%ho,"get %s enabled"%ho,errors_ok=True)])
r.shot("loaded"); show(round(time.time()-t0))
