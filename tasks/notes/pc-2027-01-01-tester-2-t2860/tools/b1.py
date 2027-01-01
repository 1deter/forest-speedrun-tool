# the bush run, made anew: into it, 5 s in it, out again backwards, 7 s more
BB.clean(r); R30=r.shared("30_plants_trees"); SIDB="e2e-2860-bush"
def later(r,o):
    g.run("wait 1.5"); o["bush"]=[a for h,a in S.nearest(r,"BushDamage",6)][:1]; q=o["bush"][0]; bends("bush, run",(q[0],q[2])); S.moment(r,o,"bush-later"); g.run("wait 1")
def out_(r,o): g.run("axis Vertical -1 1.2","wait 1.3","release all"); q=o["bush"][0]; S.moment(r,o,"bush-out"); g.run("wait 7"); bends("bush, run, left 7 s ago",(q[0],q[2])); S.moment(r,o,"bush-left")
o=S.film(r,SIDB,[(1.5,R30.into("bush","BushDamage",""),None),(0,later,None),(0,out_,None)],state={"hands":True}); show(o["bush"],{k:round(v["t"],2) for k,v in o["at"].items()})
