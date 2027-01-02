mk=S.show(r,F1); b.same(r,O1,["floor","hole","wall","blue","sticks"],"hole, sticks",base=None)
ps=[]
for n in ("floor","hole","blue","sticks"): g.run(*S.stand(r,O1["at"][n]["t"])); r.shot("re-"+n); ps+=["run-"+n,"re-"+n]
x.leave(r); show(errs(mk)); sheet4("b1",ps)
