"""n1.py: one run with a gate, spike trap, deadfall, noose and a door in a wall, all built in it; old door made first"""
from ra import *
tag="n1"
def tp(x,k): return ["tp %s 95.6 -690 0 10"%x,"wait .3","~Bu Make "+k,"wait .7","~Bu Place","wait .5","~Bu Build"]
q(["set static:Cheats GodMode true","set static:Cheats NoEnemies true","call %sStashLeftHand"%LP,"call %sStashEquipedWeapon false"%LP,"tab close","restart "+S,"waitidle 20"])
if not doors(): say(wall(640,-693,-688)+["wait 1"])
print("old",doors())
r=Script(tag,S)
r.do("tp 633.2 95.2 -690.6 270 5","wait .5"); r.shot("old door shut",.1); r.do("axis Vertical 1 .7","wait .5"); r.shot("old door pushed",0); r.do("wait .6","tp 636 95.3 -688 250 5","wait .4"); r.shot("old door hangs",.3)
r.do(*gate(672,-697)); r.shot("gate just built",0); r.do("wait 1.2",GA); r.shot("gate opened itself",0)
r.do(*tp(656,"TrapSpikedWall")); r.shot("spike set",1.0)
r.do(*tp(668,"TrapDeadfall")); r.shot("deadfall",.4)
r.do(*tp(676,"TrapRope")); r.shot("noose",.5)
r.do("tp 656 95.3 -687.5 0 5","wait .4"); r.shot("spike before",.1); r.do("axis Vertical 1 1.0","wait .8","tp 656 95.3 -690 0 5"); r.shot("spike sprung",.8)
r.do("tp 668 95.6 -690 0 5","wait .4"); r.shot("deadfall before",0); r.do("call Trap_DeadfallBuilt(Clone)/trigger trapTrigger.SprungTrap","wait .5"); r.shot("deadfall down",1.2)
r.do(*wall(655,-688,-683)); r.shot("new door built",0); r.do("wait 1.5"); r.shot("new door later",0)
r.go(end="wait .1",w=170); print("all",doors())
