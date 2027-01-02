o=S.known(r,"tst-fern-cut"); show([l[-200:] for l in o["said"]][:8]); mk=S.show(r,"tst-fern-cut"); S.view(r,"FirstPerson"); RC=S.runner(r)
c=o["at"]["fern-c0"]["t"]
for k in range(8):
    t=c+(k-1)*0.2; g.run(*S.stand(r,t)); r.shot("fp%d"%k)
show("clock",c); S.over(r,mk)
