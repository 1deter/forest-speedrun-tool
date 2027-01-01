t0=time.time(); sid="e2e-s10-throw10"; out=S.known(r,sid); mk=S.show(r,sid); S.view(r,"FirstPerson")
for n in ("bomb-flies","rock-flies","rock-lies","fire-flies","fire-lands","fire-burns","hand-flies","hand-burns"):
    g.run(*S.stand(r,out["at"][n]["t"])); r.shot("rep-"+n); show(n,[l.strip()[:110] for l in g.run("find ForestOverlay_Prop")[0].lines][:5])
show([l[22:240] for l in r.said(mk).splitlines() if "is not shown" in l or "Replay props" in l or "Replay fires" in l or "[Warning" in l])
g.run(*S.stand(r,39.3)); b("find Fire","find Flame"); show("errs",errs(mk)); show("s",round(time.time()-t0))
