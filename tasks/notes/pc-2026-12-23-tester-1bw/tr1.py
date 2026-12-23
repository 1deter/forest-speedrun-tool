from ra import *
q(["tab close","restart "+S,"waitidle 20"]); r=Script("tr",S)
def tp(x,k): return ["tp %s 95.6 -690 0 10"%x,"wait .3","~Bu Make "+k,"wait .7","~Bu Place","wait .5","~Bu Build"]
r.do(*tp(656,"TrapSpikedWall")); r.shot("spike built",0); r.shot("spike set",1.2)
r.do(*tp(668,"TrapDeadfall")); r.shot("deadfall",.4)
r.do(*tp(676,"TrapRope")); r.shot("noose",.5)
r.do(*tp(650,"RabbitTrap")); r.shot("rabbit",.5)
r.do("tp 656 95.3 -687.5 0 5","wait .4"); r.shot("spike before",.1); r.do("axis Vertical 1 1.0","wait .8"); r.shot("spike walked in",0); r.do("tp 656 95.3 -690 0 5"); r.shot("spike sprung",1.0)
r.do("tp 668 95.6 -690 0 5","wait .4"); r.shot("deadfall before",0); r.do("call Trap_DeadfallBuilt(Clone)/trigger trapTrigger.SprungTrap","wait .5"); r.shot("deadfall falls",0); r.shot("deadfall down",1.2)
r.go(w=140)
