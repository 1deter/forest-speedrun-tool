def slow(word,at0,hit="CutBush2.Hit 8"):
    def act(r,out):
        g.run("tp %.2f %.2f %.2f 270"%(at0[0]+5,at0[1]+2,at0[2]),"wait 3"); f=S.nearest(r,"CutBush2",14,word)
        if not f: show("none of",word); return
        at=f[0][1]; g.run(*S.before_it(at,4,10),"wait 1.5"); f=S.nearest(r,"CutBush2",14,word)
        g.run("call %s %s"%(f[0][0],hit),"wait 0.12","set %s timeScale 0.05"%TM,errors_ok=True)
        for k in range(3): S.moment(r,out,"%s-s%d"%(word,k)); g.run("wait %s"%(0.08,0.15,0)[k])
        g.run("set %s timeScale 1"%TM)
    return act
r.step="sl"; r.undo("set %s timeScale 1"%TM)
o=S.film(r,"tst-slow",[(1.5,slow("sapling",R30.SAPLING),None),(0,slow("fern",FERN),None),(0,("wait 0.5",),"end")],state={"hands":True})
show({k:round(v["t"],2) for k,v in o["at"].items()}); mk=S.show(r,"tst-slow"); S.view(r,"FirstPerson")
for n_ in sorted(o["at"],key=lambda q:o["at"][q]["t"]):
    if n_!="end":
        if n_.endswith("s0"): g.run(*S.stand(r,o["at"][n_]["t"]-1),"wait 2")
        g.run(*S.stand(r,o["at"][n_]["t"])); r.shot("sl-"+n_)
S.over(r,mk); show(errs(mk))
