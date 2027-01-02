# the same once more: he gets off the oar first by the key, rows by the held real E, and the load is the spot's own RESTART
show("stuck now",me(),ride()); g.run("press Take 3","wait 1.5"); show("Take 3",me(),ride())
g.run("tp %.1f %.1f %.1f 0"%(SP_[0],F.Y+1,SP_[1]-8),"wait 1"); show("tp off",me(),ride())
quick("plain"); h=seat(); g.run("wait 0.5"); r.real("key",0,0x12,1.2); g.run("wait 1.2"); show("real E held",ride())
if ride()[0]!="True": g.run("hold Take 1.5","wait 2.5"); show("hold Take",ride())
g.run("axis Horizontal 1 1.2","hold Fire1 3","wait 4"); show("rowed, oar still held",rafts()[0],ride(),me()); mk=r.mark()
g.run("restart e2e-clean","wait 4",timeout=240); show("RESTART of a spot with a state",me(),ride(),rafts()); r.shot("ql-restart")
