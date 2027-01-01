t0=time.time(); x=r.shared("replays"); sid="e2e-2875-feather"; out=S.known(r,sid); C="call %s "%LP
def cnt():
    b_=g.run("call %s Inventory.ItemsUpgradeCounters.get_Item 80"%LP,errors_ok=True)[0]; return "none" if b_.error else " ".join(b_.lines)[:160]
g.run("restart "+sid,timeout=200); g.run("axis Vertical 1 0.1","wait 0.5",S.equip(80),"wait 1.5"); show("own axe before WATCH",cnt()); pic("f2-own")
mk=S.show(r,sid); show("in replay, own",cnt())
c=out["crafted"]
for n,t in (("bare",out["at"]["bare"]["t"]),("before",c-9),("justbefore",c-5),("feather",out["at"]["feather"]["t"]),("later",out["at"]["later"]["t"])):
    g.run(*S.stand(r,t),timeout=60); g.run("wait 0.6"); pic("f2-"+n); show(n,round(t,2))
S.view(r,"Free"); g.run(*S.stand(r,out["at"]["later"]["t"])); g.run("wait 0.6"); pic("f2-free")
S.over(r,mk); show("after ESC, own",cnt(),errs(mk)[:3],round(time.time()-t0)); g.run("wait 0.8"); pic("f2-after")
