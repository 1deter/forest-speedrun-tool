from gcur import *
from lh1h import spot
import mk
INV=LP+" Inventory."
for s in ("Chest","Feet","FullBody"): print(R(["call %sUnequipItemAtSlot %s false true false"%(INV,s)]).split("\n")[1][:120])
time.sleep(1.5); h=re.findall(r"\] (\d+)",R([q.HELD])); print("lighter+axe",h); S("s0",w=640); spot("zzfl",mk.mk("zzl2",["wait .2"],None))
"48" in h and key("10"); time.sleep(1.5); print("axe",re.findall(r"\] (\d+)",R([q.HELD]))); spot("zzfa",mk.mk("zzax2",["wait .2"],None))
R(["call %sStashEquipedWeapon false"%INV,"wait 1.2"]); print("empty",re.findall(r"\] (\d+)",R([q.HELD]))); spot("zzfe",mk.mk("zzem2",["wait .2"],None)); R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload"])
