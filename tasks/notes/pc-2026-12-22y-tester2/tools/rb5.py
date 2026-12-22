"""rb5.py: T-1081 step 5 (warm suit 299 worn at the capture stays, not worn comes off) and the air after a second quick load in the water"""
import sys,b
sys.argv=["rb2.py","none"]; exec(open("rb2.py").read())
A="get %sStats.AirBreathing.CurrentLungAir"%LP; W="call %sAmountOf 299 false"%I
def s2(t): return st(t)+[W,A]
go([OUT]+LAND+["call %sAddItem 299 1 true false null"%I,"wait 0.5","call %sEquip 299 false"%I,"wait 2","shot w0"]+s2("suit on, at the capture")+["capture ws1","waitidle 30","wait 0.5","restore ws1","waitidle 30","wait 1"]+s2("quick load with it on")+["shot w1","call %sUnequipItemAtSlot FullBody false true false"%I,"wait 1"]+s2("taken off")+["restore ws1","waitidle 30","wait 1"]+s2("quick load, was off")+["restore rla","waitidle 30","wait 1"]+s2("quick load to a spot without the suit")+["shot w2"]+["restore rsa","waitidle 30","wait 1"]+s2("water, first")+["restore rsa","waitidle 30","wait 0.5"]+s2("water, again, 0.5 s")+["wait 8"]+s2("8 s later")+["shot w3"],110)
