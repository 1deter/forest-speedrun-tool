mk=S.show(r,F2); b.same(r,O2,["plats","bblue","bridge"],"bridge"); ps=[]
for n in ("bblue","bridge"): g.run(*S.stand(r,O2["at"][n]["t"])); r.shot("re-"+n); ps+=["run-"+n,"re-"+n]
x.leave(r); show(errs(mk)); sheet4("b3",ps)
