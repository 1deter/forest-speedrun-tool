# 2b by hand: five stones dropped with the game's own Drop, one after the other from the hand
b.clean(r); g.run("tp %.2f %.2f %.2f 270"%(LAND[0],LAND[1]+.3,LAND[2]),"wait 1",S.add(53,5) if isinstance(S.add(53,5),str) else S.add(53,5)[0])
def stones(): return [(h,[round(v,1) for v in a],l_) for h,a in S.nearest(r,"PickUp",14) for l_ in [val(h,"PickUp._itemId")[:3]]]
was={q[0] for q in stones()}; show("near before",len(was)); g.run(CNT0:="call %s Inventory.AmountOf 53 false"%LP)
for i in range(5):
    g.run(*((S.equip(53),) if isinstance(S.equip(53),str) else S.equip(53)),"wait 0.9",errors_ok=True); q=g.run("press Drop 3","wait 0.7",CNT0,errors_ok=True); show(i,q[0].error or "pressed",q[-1].error or q[-1].lines[0][-12:])
ST=[q for q in stones() if q[0] not in was]; show("new near",len(ST),ST); show([l.strip()[:100] for l in g.run("find Rock",errors_ok=True)[0].lines if "#-" in l][:8]); r.shot("m4")
