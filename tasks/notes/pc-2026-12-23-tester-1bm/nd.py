from rn1 import *
from lt import fin
import subprocess
T.clear(); t0=time.time(); key(ESC); time.sleep(1)
R(["set static:Cheats GodMode true","set static:Cheats NoEnemies true","set static:TheForestAtmosphere Instance.TimeOfDay 60","select zzb1","restart zzb1","wait 1"]); R(["destroy "+x[0] for ty in ("BuildingHealth","Craft_Structure","trapTrigger") for x in objs(ty,120)]+["axis Vertical 1 0.2","wait .3"]); p=os.path.getsize(q.LOG)
place("LeafShelter","620 95.3 -715 0",True)
R(["tp 621 95.3 -707.6 0","wait .7"]); SS("s0"); R(["tp 621 95.3 -712 0","wait .7"]); SS("f0"); R(["tp 621 95.3 -718 0","wait .7"]); SS("f1")
pk=[o for o in objs("PickUp",45) if o[1].lower().find("trigger")>=0 or 1][:14]; print([(o[1][:40],o[2],o[3],o[4]) for o in pk])
