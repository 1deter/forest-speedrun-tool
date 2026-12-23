from bb0 import *
rid=re.search(r"= (\d+)",R(["get #-28404 InventoryItemView._itemId"])).group(1); print("repair tool id",rid)
bh={o[1]:o[0] for o in objs("BuildingHealth",80)}; hut=bh["LeafHutBuilt(Clone)"]; hold=bh["LogHolderBuilt(Clone)"]; tr=objs("trapTrigger",60)[0][0]
R(["call %s Inventory.RemoveItem 78 2 true true"%LP,"set %s BuildingHealth.Hp 25"%hut]); print(R(["call %s BuildingHealth.SpawnRepairTrigger"%hut,"get %s BuildingHealth._repairTrigger"%hut])[-330:])
# holder
R(["tp 640 95.3 -708.4 0","wait .5"]); move(6,0,40); time.sleep(.5); S("e0",w=900)
R(["call %s Inventory.AddItem 78 2 true false null"%LP,"wait 1"]); S("e1",w=900); key(SC["e"]); time.sleep(.8); S("e2",w=900); key(SC["e"]); time.sleep(1); S("e3",w=900)
# repair, no hammer then hammer
R(["tp 620.9 95.3 -707.6 0","wait 1.2"]); S("e4",w=900); print(R(["call %s Inventory.AddItem %s 1 true false null"%(LP,rid),"call %s Inventory.Equip %s false"%(LP,rid),"wait 1.8"])[-300:]); S("e5",w=900)
print(R(["call %s trapTrigger.SprungTrap"%tr,"wait .3","get %s trapTrigger.sprung"%tr])[-200:])
R(["tp 630 95.3 -707.5 0","wait 2.5"]); S("e6",w=900); R(["call %s trapTrigger.enableTrapReset"%tr,"wait .8","find Reset 15 all"]); S("e7",w=900)
