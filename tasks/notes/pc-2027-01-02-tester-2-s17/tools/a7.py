def fin2(r,out):
    g.run("tp %.2f %.2f %.2f 270"%(FERN[0]+8,FERN[1]+2,FERN[2]),"wait 1"); R30.into("fern","CutBush2","fern")(r,out); g.run(*S.tilt(58),"wait 0.8"); S.moment(r,out,"down"); g.run("axis Vertical 1 0.25","wait 1"); S.moment(r,out,"mid"); g.run("axis Vertical 1 1","wait 1.5"); S.moment(r,out,"past")
r.step="fd"
o=S.film(r,"tst-fern-down",[(1.5,fin2,None),(0,("wait 0.5",),"end")],state={"hands":True})
mk=S.show(r,"tst-fern-down"); S.view(r,"FirstPerson"); g.run(*S.stand(r,o["at"]["fern-in"]["t"]-4))
for n_ in ("down","mid","past"): S.played(r,o["at"][n_]["t"]); r.shot("pl-"+n_)
g.run(*S.stand(r,0.5)); S.played(r,o["at"]["mid"]["t"],0.8); r.shot("pl-again"); S.over(r,mk); show(errs(mk),o.get("off"))
