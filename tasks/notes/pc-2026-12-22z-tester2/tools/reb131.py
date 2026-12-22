"""reb131.py A|B|C|D : PR 131 (T-1081) at a47cee25; needs rb2.py's helpers"""
import sys,b,re
k=sys.argv[1]; sys.argv=["rb2.py","none"]; K=k; exec(open("rb2.py").read()); k=K
OFF="call %sUnequipItemAtSlot Chest false true false"%I
B2="get %sStats.AirBreathing."%LP
def s2(t): return st(t)+[B2+"RebreatherIsEquipped",B2+"CurrentLungAir"]
def ar(t): return ["echo == "+t,"get %s_equipmentSlots"%I,"call %sAmountOf 299 false"%I]+["get %sStats.%s"%(LP,x) for x in ("Armor","ArmorVis","ColdArmor","Warmsuit","ColdArmorVis","CurrentArmorTypes")]
INC="call player GameObject.SendMessage InACave"; OUT="call player GameObject.SendMessage NotInACave"
G=["set static:Cheats GodMode false" if k in "AB" else "set static:Cheats GodMode true"]
if k=="A":
    go(G+["call %sAddItem 143 1 true false null"%I]+SEA+[OFF,"wait 0.5",INC,"wait 2.5"]+s2("water, worn, at the capture")+["capture ra1","waitidle 30","wait 0.3"]+sum([["restore ra1","waitidle 30","wait 0.5"]+s2("%d, 0.5 s"%i)+["wait 2.5"]+s2("%d, 3 s"%i)+(["shot rA%d"%i] if i in(1,5) else []) for i in range(1,6)],[]))
if k=="B":
    go(G+["restore ra1","waitidle 30","wait 1"]+LAND+[OUT,OFF,"wait 1"]+s2("land, taken off")+["shot rB0","restore ra1","waitidle 30","wait 0.5"]+s2("0.5 s")+["wait 2.5"]+s2("3 s")+["shot rB1"])
if k=="C":
    go(G+[OUT]+LAND+[OFF]+ar("no suit")+["call %sAddItem 299 1 true false null"%I,"wait 0.5","call %sEquip 299 false"%I,"wait 2"]+ar("suit on, at the capture")+["capture rc1","waitidle 30","wait 0.5"]+sum([["restore rc1","waitidle 30","wait 1"]+ar("quick load %d"%i) for i in range(1,6)],[])+["shot rC"])
if k=="D":
    go(G+[OUT]+LAND+["call %sAddItem 80 1 true false null"%I,"call %sAddItem 48 1 true false null"%I,OFF,"wait 0.5","call %sEquip 48 false"%I,"wait 4","call %sSpecialItems.SendMessage LightLighter"%LP,"wait 1.5","shot rD0"]+s2("land, at the capture")+["capture rd1","waitidle 30","wait 0.5","call %sEquip 143 false"%I,"wait 1"]+s2("worn")+["restore rd1","waitidle 30","wait 0.5"]+s2("0.5 s")+["wait 2.5"]+s2("3 s")+["shot rD1"])
