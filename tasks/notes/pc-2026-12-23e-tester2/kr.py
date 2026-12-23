"""kr.py: T-1210 steps 18+19: bow, flintlock, old gun off, armour, food on/off, drying rack, two seeds that grow"""
from setg2 import *
o=val(q(["set static:Cheats GodMode true","set static:Cheats NoEnemies true",OFF,"tab close","restart "+S,"waitidle 20","type WeaponRackSlot 90","type MultiItemRack 90","type Garden 90"]))
s={x[:6]:h for h,x in re.findall(r"(#-?\d+)\s+WeaponRack\S+/Slot\s+\(([\d.]+)",o)}; A=re.search(r"(#-?\d+)\s+ArmorM",o)[1]; F=re.search(r"(#-?\d+)\s+FoodH",o)[1]; G_=re.search(r"(#-?\d+)\s+GardenB",o)[1]; print(s,A,F,G_)
q(["call %sAddItem %d 3 true false null"%(LP,i) for i in (103,205,207,123,230,79,204,44,114)]+["wait 1"])
r=Script("kr",S); ids=lambda x,n:["get %s MultiItemRack._storedItemIds[%d]"%(x,i) for i in n]
front=["tp 640.4 95.6 -711 180 0","wait .4"]; back=["tp 641 95.8 -716.3 0 0","wait .4"]
r.do(*front); r.shot("rack start",.1)
h=s["641.35"]; r.do("tp 641.35 95.6 -711.8 180 0","wait .4","set %s WeaponRackSlot._currentAddItem 50"%h,"wait .15","press Craft","wait .7","get %s WeaponRackSlot._storedItemGO"%h); r.shot("bow hung",.1); r.do(*back); r.shot("bow, back",.1)
h=s["638.71"]; r.do("tp 638.71 95.6 -711.8 180 0","wait .4","set %s WeaponRackSlot._currentAddItem 14"%h,"wait .15","press Craft","wait .7","get %s WeaponRackSlot._storedItemGO"%h); r.shot("flintlock",.1)
h=s["639.55"]; r.do("tp 639.55 95.6 -711.8 180 0","wait .4","press Take","wait .6","get %s WeaponRackSlot._storedItemGO"%h,*front); r.shot("old gun off",.1)
r.do("tp 662.1 95.6 -711.2 180 0","wait .4"); r.shot("armour empty",.1)
for k in (4,2): r.do("set %s MultiItemRack.CurrentSlot %d"%(A,k),"wait .1","press Craft","wait .6")
r.do(*ids(A,(2,4))); r.shot("armour two",.1); r.do("tp 660 96 -716.5 30 0","wait .4"); r.shot("armour, back",.1)
f=["tp 630.2 96 -715.9 0 0","wait .5"]; r.do(*f); r.shot("food empty",.1)
r.do("set %s MultiItemRack.CurrentSlot 5"%F,"wait .1","press Craft","wait .5","set %s MultiItemRack.CurrentSlot 6"%F,"wait .1","press Rotate","wait .15","press Craft","wait .5",*ids(F,(5,6))); r.shot("food two",.1)
r.do("press Take","wait .5",*ids(F,(5,6))); r.shot("food one off",.1)
r.do("tp 622.8 96 -715 180 0","wait .5","press Craft","wait .7","type Cook 60"); r.shot("dry 1",.1); r.do("tp 621 96 -714 135 0","wait .5"); r.shot("dry side",.1)
r.do("tp 652.5 95.8 -717.4 180 0","wait .4",*dn(.08)); r.shot("garden start",.1)
r.do("press Craft","wait .6","press Rotate","wait .2","press Craft","wait .6","type GardenDirtPile 90"); r.shot("two seeds",0)
for p in ("2/DirtPile_aloe","3/DirtPile_coneflower","2/DirtPile_coneflower","3/DirtPile_aloe"): r.do("set GardenBuilt(Clone)/PlantPos%s(Clone)001 GardenDirtPile._growthDuration 0.0005"%p,"call GardenBuilt(Clone)/PlantPos%s(Clone)001 GardenDirtPile.Growth"%p)
r.do("wait 1.5"); r.shot("grown",.3)
r.go(end="tp 650 95.3 -664 0",w=260)
