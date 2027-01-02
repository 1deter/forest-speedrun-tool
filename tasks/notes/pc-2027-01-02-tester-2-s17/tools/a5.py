R30=r.shared("30_plants_trees"); FERN=(436.77,72.6,90.1)
def fin(r,out):
    """he walks into the fern from 6 m off and stands in it; its bend read, a picture there"""
    g.run("tp %.2f %.2f %.2f 270"%(FERN[0]+8,FERN[1]+2,FERN[2]),"wait 1"); R30.into("fern","CutBush2","fern")(r,out); S.moment(r,out,"fern-in2"); show("off",out["off"])
    f=S.nearest(r,"touchBendingCollisionGS",12,"fern"); show("bend, run",[l[-70:] for q in g.run(*["get %s touchBendingCollisionGS.%s"%(f[0][0],k) for k in ("touched","doubletouched","touchBending","targetTouchBending","left","timer")],errors_ok=True) for l in (q.lines or [q.error])] if f else None)
r.step="fb"
o=S.film(r,"tst-fern-in",[(1.5,fin,None),(0,("wait 0.5",),"end")],state={"hands":True}); show({k:round(v["t"],2) for k,v in o["at"].items()})
mk=S.show(r,"tst-fern-in"); S.view(r,"FirstPerson"); t=o["at"]["fern-in"]["t"]
g.run(*S.stand(r,t-4)); S.played(r,t); r.shot("fern-played"); f=S.nearest(r,"touchBendingCollisionGS",900,"fern"); show("replay ferns",f[:2])
S.beside(r,o,["fern-in","fern-in2"],"in the fern"); S.played(r,o["at"]["fern-in2"]["t"],0.8); r.shot("fern-back")
S.over(r,mk); show(errs(mk),len(re.findall(r"bushes stay upright|a bush jumped back",r.said(mk)))); show("fields",[l[:600] for l in g.run("fields %s"%S.nearest(r,"touchBendingCollisionGS",900)[0][0],errors_ok=True)[0].lines][:40])
