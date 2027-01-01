x.leave(r); b("find ForestOverlay_Prop"); t0=time.time(); sid="e2e-s10-sling"; out=S.known(r,sid); mk=S.show(r,sid); S.view(r,"FirstPerson")
for n in ("far-flies","far-lies","near-flies","near-lies"):
    g.run(*S.stand(r,out["at"][n]["t"])); r.shot("rep-"+n); show(n,[l.strip()[:120] for l in g.run("find ForestOverlay_Prop")[0].lines][:3])
show([l[22:240] for l in r.said(mk).splitlines() if "is not shown" in l or "Replay props" in l or "[Warning" in l]); x.leave(r); b("find ForestOverlay_Prop"); show("errs",errs(mk),round(time.time()-t0))
