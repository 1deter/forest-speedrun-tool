o=S.known(r,"e2e-r30-cut"); show(sorted((round(v["t"],2),k) for k,v in o["at"].items())); mk=S.show(r,"e2e-r30-cut"); S.view(r,"FirstPerson")
for w_,lead in (("sapling-stands",0),("bush-stands",0)):
    a,b_=o["at"][w_]["t"],o["at"][w_.replace("stands","cut")]["t"]; g.run(*S.stand(r,a),"wait 2")
    for k in range(8): g.run(*S.stand(r,a+(b_-a)*k/7.0+0.02)); r.shot("%s%d"%(w_[:3],k))
S.over(r,mk)
