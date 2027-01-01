BB.clean(r); R30=r.shared("30_plants_trees"); SIDB="e2e-2859-bush2"
def later(r,o):
    g.run("wait 1.5"); o["bush"]=[a for h,a in S.nearest(r,"BushDamage",6)][:1]; q=o["bush"][0]; bends("bush, run",(q[0],q[2])); S.moment(r,o,"bush-later"); g.run("wait 1")
out=S.film(r,SIDB,[(1.5,R30.into("bush","BushDamage",""),None),(0,later,None)],state={"hands":True}); show(out["bush"],{k:round(v["t"],2) for k,v in out["at"].items()})
