from f5 import *
U="call %s Inventory.UnequipItemAtSlot Chest false true false"%LP
R([U,"tp 1500 25 650","wait 2"]); st("A in the sea, no noclip"); S("sea",w=700)
R(["tp 428 78.48 -4","wait 2"]); st("A back on land"); R(["wait 2"]); st("A +2 s")
R([U,"tp 1500 60 650"]); nc(); flyto(1500,20,650); R(["wait 1"]); st("B noclip in the sea"); S("sea-nc",w=700)
flyto(1500,70,650); R(["wait 1"]); st("B noclip above the sea")
flyto(1283.92,60,612.88);R(["wait .3"]); st("C over the cave"); R(["set %s._freeCam.Speed 60"%M,"set %s._noclip._pitch 89"%M]); dn("11"); time.sleep(2.1); up("11"); R(["wait .5"]); st("C through the floor"); flyto(1283.92,-69,612.88); key(ESC); R(["wait 1"]); st("C landed in the cave")
