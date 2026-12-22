"""st33.py: two start states at t16 surf: A = axe held, spear, rebreather, suit in the bag, nothing worn; B = the same, suit worn"""
import sys,b
sys.argv=["rb2.py","none"]; exec(open("rb2.py").read())
C="call %sUnequipItemAtSlot Chest false true false"%I; F="call %sUnequipItemAtSlot FullBody false true false"%I
def s2(t): return st(t)+["call %sAmountOf 299 false"%I,"call %sAmountOf 56 false"%I,"call %sAmountOf 80 false"%I,"get %sStats.ColdArmor"%LP]
go(["set static:Cheats GodMode true","restart s-16a000000001","waitidle 30","wait 1"]+["call %sAddItem %d 1 true false null"%(I,i) for i in (56,80,143,299)]+[C,F,"wait 0.5","call %sEquip 80 false"%I,"wait 2.5"]+s2("A at the capture")+["shot sA","capture t33a","waitidle 30","wait 0.5","call %sEquip 299 false"%I,"wait 2"]+s2("B at the capture")+["shot sB","capture t33b","waitidle 30","wait 0.5"])
