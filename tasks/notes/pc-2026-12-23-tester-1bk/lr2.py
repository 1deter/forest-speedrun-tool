from lib import *
from lr1k import ks,cams
hut=[o for o in objs("BuildingHealth",80) if "Leaf" in o[1] and float(o[2])<630][0]
X("X Near a 8 %s/near_s1.txt"%O)
R(["set %s BuildingHealth.Hp 25"%hut[0],"call %s BuildingHealth.SpawnRepairTrigger"%hut[0],"tp 620.9 95.3 -707.6 0","wait 1.2"]); move(8,0,30); dump("r0"); ks("nohammer")
print(R(["call %s Inventory.Equip 257 false"%LP,"wait 1.8"])[-120:]); dump("r1"); ks("hammer"); cams("r1")
fire(); time.sleep(.25); dump("r2"); time.sleep(.6); ks("swing"); X("X Near a 4 %s/near_r1.txt"%O)
R(["tp 620.9 95.3 -713 0","wait 1"]); dump("r3"); ks("after")
