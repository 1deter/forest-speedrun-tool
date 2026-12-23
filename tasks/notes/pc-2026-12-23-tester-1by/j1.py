"""j1.py: a noose, a gate and a door in a wall built in a run; the same view before WATCH, before they were built, after ESC; the door locked after ESC"""
from i5 import *
r=Script("es",S)
r.do(*["tp 690 95.6 -690 0 10","wait .3","~Bu Make TrapRope","wait .8","~Bu Place","wait .5","~Bu Build"]); r.shot("noose",.5)
r.do(*gate(672,-697)); r.do("wait 1.5"); r.do(*wall(655,-688,-683)); r.shot("wall",1.0); r.go(end="tp 650 95.3 -664 0",w=120)
V1=["tp 690 95.6 -693 0 0","wait .8"]; V2=["tp 655 95.6 -690 270 0","wait .8"]
def pair(n): q(V1+["shot i4_noose_"+n,"wait .2"]+V2+["shot i4_wall_"+n,"wait .2"])
pair("before"); j=json.load(open("../out/es.json")); print(ask("~Rep Watch %s %s"%(j["f"].replace("\\","/"),S))[:40]); q(["wait 1","~Rep At 0.9 FirstPerson 1","wait .4","~Rep At 14 FirstPerson 1","wait .4"]); say(["~Rep Stop","wait 1"]); pair("after")
sheet4(["noose_before","noose_after","wall_before","wall_after"],"j1",w=400)
h=[h for h,p in doors() if p.startswith("646")]; print(doors())
if h: say(["tp 648 95.2 -686.7 270 0","wait .6","get %s WallDoor._target.localEulerAngles"%h[0],"press Take 2","wait 1","get %s WallDoor._target.localEulerAngles"%h[0]])
