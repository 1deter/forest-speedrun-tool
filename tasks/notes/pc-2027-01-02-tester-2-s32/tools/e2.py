mk=S.show(r,F6); b.same(r,O6,["lit","gone","back","gone90","back90","back90b"],"33, a fire back with the load"); b.never_missing(r,O6,"load6","33, through the load"); ps=[]
for n in ("gone","back","gone90","back90b"): g.run(*S.stand(r,O6["at"][n]["t"])); r.shot("re-"+n); ps+=["run-"+n,"re-"+n]
x.leave(r); show(errs(mk)); sheet4("e2",ps)
