q=S.known(r,"e2e-2859-bush")["bush"][0]; TB=(q[0],q[2]); BB.clean(r); R30=r.shared("30_plants_trees"); SIDB="e2e-2859-bush2"
def later(r,o): g.run("wait 1.5"); bends("run, in the bush",TB); S.moment(r,o,"bush-later"); g.run("wait 0.5")
out=S.film(r,SIDB,[(1.5,R30.into("bush","BushDamage",""),None),(0,later,None)],state={"hands":True})
