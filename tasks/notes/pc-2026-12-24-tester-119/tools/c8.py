from door506 import *
import door506
R(["setting perf.gameloads off","set static:Cheats GodMode true","set static:Cheats NoEnemies true","tab close","tp %s %s %s 104"%(DX,DY,DZ),"wait 3","axis Vertical 1 2.5","wait 2.8"]); R(["press Take","wait 5"]); print(P(),caves())
print(R(["call static:TheForest.Utils.LocalPlayer Inventory.AddItem 80 1 true false null","call static:TheForest.Utils.LocalPlayer Inventory.Equip 80 false","wait 1.5"])[-300:]); S("c8",w=900)
t=R(["type PickUp 5000 all"]); L=[l for l in t.splitlines() if re.search("(?i)tape|cassette|camcorder",l)]; print(len(t.splitlines()),"\n".join(L[:12])); print("\n".join(t.splitlines()[1:4]))
