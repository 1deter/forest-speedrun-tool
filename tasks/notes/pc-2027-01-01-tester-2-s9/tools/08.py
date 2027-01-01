t0=time.time(); sid="e2e-s9-throw4"; out=S.known(r,sid); mk=S.show(r,sid); S.view(r,"FirstPerson")
for n in ("bomb-flies","bomb-down","bomb-after","rock-flies","fire-flies","fire-burns"):
    g.run(*S.stand(r,out["at"][n]["t"])); r.shot("rep-"+n); show(n,[l.strip()[:120] for l in g.run("find ForestOverlay_Prop")[0].lines][:4])
show([l[:260] for l in r.said(mk).splitlines() if "Replay" in l and ("props" in l or "hing" in l or "Warning" in l)])
x.leave(r); b("find ForestOverlay_Prop"); show("errs",errs(mk)); show("s",round(time.time()-t0))
