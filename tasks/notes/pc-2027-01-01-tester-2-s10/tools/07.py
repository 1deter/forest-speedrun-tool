t0=time.time(); sid="e2e-s10-throw10b"; out=S.known(r,sid); mk=S.show(r,sid); S.view(r,"FirstPerson")
def fl(): return [l.strip()[:80] for l in g.run("find Fire(Clone)",errors_ok=True)[0].lines][:3]
for n in ("fire-flies","fire-lands","fire-burns","hand-lit","hand-flies","hand-burns"):
    g.run(*S.stand(r,out["at"][n]["t"])); r.shot("rep-"+n)
# step 4: when it burns, back and forth; recorded lit 14.269, gone 21.271
for t in (14.0,14.2,14.35,18,21.2,21.35,25,18,14.2,31,14.35,40,21.2): g.run(*S.stand(r,t)); show(t,fl())
show([l[22:200] for l in r.said(mk).splitlines() if "is not shown" in l or "[Warning" in l]); x.leave(r); b("find ForestOverlay_Prop","find Fire(Clone)"); show("errs",errs(mk),round(time.time()-t0))
