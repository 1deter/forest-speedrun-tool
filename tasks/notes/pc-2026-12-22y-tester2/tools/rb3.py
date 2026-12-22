"""rb3.py 1|3 <tag>: T-1081 steps with a fresh capture name each time, capture replies shown"""
import sys,b
tag=sys.argv[2]; k=sys.argv[1]; sys.argv=["rb2.py","none"]
K=k; exec(open("rb2.py").read()); k=K
OFF="call %sUnequipItemAtSlot Chest false true false"%I
if k=="1":
    N="rl"+tag
    go([OUT]+LAND+[OFF,"call %sEquip 80 false"%I,"wait 2","call %sEquip 48 false"%I,"wait 3","shot r0"]+st("land, at the capture")+["capture "+N,"waitidle 30","wait 1"]+SEA+[INC,"wait 2"]+st("sea, before the quick load")+["restore "+N,"waitidle 30","wait 0.5"]+st("0.5 s after")+["shot r1","wait 2.3"]+st("3 s after")+["shot r2"])
if k=="3":
    N="rs"+tag
    go(SEA+[OFF,"wait 0.5",INC,"wait 2"]+st("water, worn, at the capture")+["capture "+N,"waitidle 30","wait 0.5"]+LAND+[OUT,OFF,"wait 1"]+st("on land, taken off")+["shot r3","restore "+N,"waitidle 30","wait 0.5"]+st("quick load, 0.5 s")+["wait 2.5"]+st("3 s")+["shot r4","restore "+N,"waitidle 30","wait 0.5"]+st("again with it on, 0.5 s")+["wait 2.5"]+st("3 s"))
b.show(b.run("savestates",20))
