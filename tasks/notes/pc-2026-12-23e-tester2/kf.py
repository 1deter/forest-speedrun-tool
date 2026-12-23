"""kf.py: food on (2) and off (1), old gate used, one stick into the old blueprint"""
from setg2 import *
o=val(q(["tab close","restart "+S,"waitidle 20","type MultiItemRack 90"])); F=re.search(r"(#-?\d+)\s+FoodH",o)[1]
q(["call %sAddItem %d 3 true false null"%(LP,i) for i in (49,114,123)]+["wait .5"])
r=Script("kf",S); st="get %s MultiItemRack._storedItemIds"%F; front=["tp 630.2 96 -717 0 0","wait .5"]
r.do("tp 672 95.3 -699 25 0","wait .6"); r.shot("gate start",.1)
r.do(*front); r.shot("food start",.1)
r.do("tp 630.9 95.6 -711 180 0","wait .5","press Craft","wait .5",st,*front); r.shot("food 1",.1)
r.do("tp 629.6 95.6 -711 180 0","wait .5","press Rotate","wait .2","press Craft","wait .5",st,*front); r.shot("food 2",.1)
r.do("tp 629.6 95.6 -711 180 0","wait .5","press Take","wait .5",st,*front); r.shot("food 1 off",.1)
r.do("tp 675.9 95.3 -693.8 270 0","wait .6","press Take 4","wait 1","tp 672 95.3 -699 25 0","wait .6"); r.shot("gate used",.3)
r.do("tp 612 95.3 -693.5 0 0","wait .4","call %sAddItem 57 6 true false null"%LP,"wait .4",*dn(.1)); r.shot("blueprint before",.1)
r.do("press Build 4","wait .6","get Ghost_LogHolder(Clone)/Trigger Craft_Structure._presentIngredients[0]._amount"); r.shot("stick in",.5)
r.go(end="tp 650 95.3 -664 0",w=170)
