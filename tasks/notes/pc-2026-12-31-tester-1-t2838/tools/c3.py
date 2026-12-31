m4=s.show(r,"e2e-fireF"); s.view(r,"FirstPerson")
for i,n in enumerate(("c1","c2","c3","c4","c1")):
    g.run(*s.stand(r,o4["at"][n]["t"])); pic("f-jump%d-%s"%(i,n)); show(n,"T",x.get(r,"_clock.T"),*["\n   "+q for q in ps()])
for n in ("c2","c4"):
    s.played(r,o4["at"][n]["t"],2); pic("f-played-"+n)
x.leave(r); show("log",[l for l in r.said(m4).splitlines() if "Exception" in l or "[Error" in l or "[Warning" in l][-6:])
