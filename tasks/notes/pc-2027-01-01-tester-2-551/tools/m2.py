t0=time.time(); sid="e2e-t2285-a"; out=S.known(r,sid); mk=S.show(r,sid); S.view(r,"FirstPerson"); A=out["at"]
def see(tag,t):
    g.run(*S.stand(r,t)); show(tag,round(t,2),"big",[ps(h)[0] for h in fires()[:3]],"small",[(n[-25:-21],p,c) for n,p,c in small()]); r.shot("rep-"+tag)
g.run(*S.stand(r,A["m0a"]["t"]-1.6))
for n in ("m0a","m0b","m0c","m0d"): see(n,A[n]["t"])
see("m0a2",A["m0a"]["t"])
for n in ("m1a","m1b","m1c"): see(n,A[n]["t"])
show("errs",errs(mk)[:5]); show("log",[l[22:420] for l in r.said(mk).splitlines() if re.search(r"copy made|is not shown|part\(s\) in the run|speeds:",l) and "Bridge #" not in l][:20]); show(round(time.time()-t0))
