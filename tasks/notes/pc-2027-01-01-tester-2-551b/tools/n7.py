t0=time.time(); sid="e2e-t2285-bomb"; S.known(r,sid); mk=S.show(r,sid); view()
def J(tag,*ts):
    g.run(*S.stand(r,5.0))
    for t in ts: g.run(*S.stand(r,t)); show("  ",tag,t,allps()); pic("n7-%s-%g"%(tag,t)) if tag=="A" else None
J("each",7.5); J("each",7.92); J("each",8.5); J("each",9.5)
J("A",7.92,15.9,7.92); J("B",8.5,16.5,8.5,9.5,7.7)
show("errs",errs(mk)[:4],[l[22:260] for l in r.said(mk).splitlines() if "copy made" in l and "Bridge #" not in l][:5],round(time.time()-t0))
