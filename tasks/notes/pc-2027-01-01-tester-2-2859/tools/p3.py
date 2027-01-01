BB.clean(r); R30=r.shared("30_plants_trees"); x=r.shared("replays"); SIDB="e2e-2859-bush"
def later(r,o): g.run("wait 2.5"); S.moment(r,o,"bush-later"); o["bush"]=[a for h,a in S.nearest(r,"BushDamage",6)][:1]; o["fps"]=fps()
out=S.film(r,SIDB,[(1.5,R30.into("bush","BushDamage",""),None),(0,later,None)],state={"hands":True})
show(out["bush"],out.get("off"),{k:round(v["t"],2) for k,v in out["at"].items()},"fps in the run",out["fps"])
