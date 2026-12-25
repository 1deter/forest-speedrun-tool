from lab import *
go_flat(); logs(0); print(eq(299),eq(80)); logs(2)
s=snap(); sh({k:s[k] for k in('Inventory._quickSelectItemIds','Inventory.Logs._logs','up80','worn','items','Stats.CurrentArmorTypes','Clothing._wornClothingItems','Stats.BatteryCharge')})
json.dump(s,open('start.json','w'))
mkspot('e2e-g-suit',start='event first-input')
finish_run('e2e-g-suit'); shot('afterrun2')
