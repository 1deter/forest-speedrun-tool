from bb0 import *
t=R(["members trapTrigger"]); print([x.strip() for x in t.splitlines() if re.search("rigger|eset|prung",x) and "method" in x][:14])
R(["call %s Inventory.RemoveItem 78 2 true true"%LP,"wait .5","tp 620.9 95.3 -707.6 0","wait .5"]); print(R(["call %s Inventory.Equip 257 false"%LP,"wait 1.8"])[-150:]); S("f0",w=900)
move(8,0,30); time.sleep(.5); S("f1",w=900); fire(); time.sleep(.5); S("f2",w=900); time.sleep(1); fire(); time.sleep(1.2); S("f3",w=900)
hut={o[1]:o[0] for o in objs("BuildingHealth",80)}["LeafHutBuilt(Clone)"]; print(R(["get %s BuildingHealth._hp"%hut,"get %s BuildingHealth._repairMaterial"%hut])[:300])
