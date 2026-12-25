from lab import *
C='call %s '%ME
go_flat(); logs(0)
run(C+'Inventory.UnequipItemAtSlot 4 false true false','wait 1',C+'Stats.AddArmorVisible Bone',C+'Stats.AddArmorVisible Bone',C+'Stats.AddArmorVisible Bone',C+'Stats.AddArmorVisible Bone',C+'Clothing.SetWornOutfit 0',C+'Clothing.RefreshVisibleClothing')
print(eq(80))
s=snap(); sh(s); shot('arm0')
mkspot('e2e-g-arm',start='event first-input')
finish_run('e2e-g-arm')
