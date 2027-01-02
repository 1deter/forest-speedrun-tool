# its replay, watched from the surface
t00=time.time(); x.calm(r); g.run("wait 1"); w_=(me(),g.get(LP,"IsInCaves")); mk=S.show(r,SC); S.view(r,"FirstPerson"); CV=lambda: [S.value(z) for z in g.run("get %s IsInCaves"%LP,"get %s ActiveAreaInfo._currentCave"%LP,errors_ok=True)]
g.run(*S.stand(r,0.05)); S.faded(r); r.shot("re-start"); show("its first moment",CV())
for n in ("begins","woken","at-the-door","outside","surface"): g.run(*S.stand(r,OC["at"][n]["t"])); S.faded(r); r.shot("re-"+n); show(n,CV())
g.run(*S.stand(r,OC["at"]["begins"]["t"])); S.faded(r); r.shot("re-back"); show("back to begins",CV())
show([l[21:260] for l in r.said(mk).splitlines() if "Bridge" not in l and re.search(r"cave|captur|taken from",l,re.I)][:8]); x.leave(r); g.run("wait 1"); show("after ESC",w_,"->",(me(),g.get(LP,"IsInCaves")),errs(mk),"total",round(time.time()-t00,1))
crop([v for n in ("begins","woken","at-the-door","outside","surface") for v in ("run-"+n,"re-"+n)]+["re-start","re-back"],"k3",(0,0,1,1),480)
