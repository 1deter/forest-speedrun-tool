D=lambda:[v[-45:] for v in alldrops().values()]
for i,seq in enumerate(((tb,tt,tb),(tt,))):
    s.show(r,S4); s.view(r,"FirstPerson"); g.run(*s.stand(r,tb)); g.run(*s.stand(r,tt)); s.view(r,"Free")
    for t in seq: g.run(*s.stand(r,t)); over_(CL,1.8,1.8,45); show("T",t,D())
    m=r.mark(); x.leave(r); show("left",D(),"holding",f0.holding(g),have(96)); g.run("wait 1"); show("1 s on",D()); near_(CL); show("near it",D(),"holding",f0.holding(g),have(96)); pic("n11-%d"%i); g.run("wait 1"); show("then",D()); show(*["\n  "+l.split("] ",1)[-1][:150] for l in r.said(m).splitlines() if "Bridge" not in l and not "Replay" in l][:12])
