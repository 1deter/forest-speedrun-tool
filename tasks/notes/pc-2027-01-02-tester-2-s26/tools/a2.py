# the chair after a Quick load while sitting: fields, icon, E; then the same with Sitting set to False after the load
g.run("tp 650 %.2f -700 270"%(LAND[1]+.2),"wait 1.2"); g.run("capture e2e-s26-chair",timeout=240); g.run("wait 1")
QL=lambda: g.run("restore e2e-s26-chair","wait 1",timeout=240)
come(); T_(); st_("seated"); QL(); st_("right after the Quick load"); show(me())
come(); st_("back at it"); r.shot("ic"); T_(); st_("E 1"); T_(); st_("E 2"); come(); T_(); st_("away, back, E")
QL(); st_("Quick load again"); g.run("set %s activateBench.Sitting false"%B_()[0],"wait 0.3"); st_("Sitting set False, far from it"); come(); st_("came"); T_(); st_("E 1"); T_(); st_("E 2: up")
i=Image.open(r.folder/"ic.png").convert("RGB"); i.resize((900,506)).save("C:/ForestCopies/s26-ic.jpg"); show([l[21:200] for l in r.said(r.mark()-0).splitlines()][:0] if 0 else "")
