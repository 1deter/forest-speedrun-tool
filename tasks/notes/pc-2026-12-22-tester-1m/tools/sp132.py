from h import *
import shutil
D=os.path.dirname(q.DIR); RES(1920,1080)
print(R(["tab close","tp 808.55 85.41 621.46 90","wait 1.5","call %s Inventory.StashEquipedWeapon false"%LP,"call %s Inventory.Equip 48 false"%LP,"wait 2",q.HELD,"capture zz-l","wait 1","call %s Inventory.AmountOf 56 true"%LP])[-900:])
shutil.copy(D+r"\savestates\zz-l.fosave",D+r"\savestates\segments\zzt73.fosave")
print(R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","spots","call %s Inventory.StashLeftHand"%LP,"call %s Inventory.Equip 56 false"%LP,"wait 2",q.HELD])[-900:])
