from rn1 import *
from lt import fin
p=os.path.getsize(q.LOG); T.clear(); t0=time.time()
R(["set static:Cheats GodMode true","set static:Cheats NoEnemies true","call %s Inventory.RemoveItem 78 2 true true"%LP]+["destroy "+x[0] for ty in ("BuildingHealth","Craft_Structure") for x in objs(ty,120)]+["set static:TheForestAtmosphere Instance.TimeOfDay 60","select zzb1","restart zzb1","wait 1.5","axis Vertical 1 0.2","wait .3"])
place("LeafShelter","620 95.3 -715 0",True); place("LogHolder","640 95.3 -715 0",True); place("TrapDeadfall","630 95.3 -715 0",True); tr=objs("trapTrigger",60)[0][0]
print(objs("BuildingHealth",80))
R(["tp 640 95.3 -708.4 0","wait .6"]); move(6,0,40); SS("h0")
R(["call %s Inventory.AddItem 78 1 true false null"%LP,"wait 1"]); SS("h1"); move(5,20,0); SS("h2",.1); move(5,-20,0); key("2F"); time.sleep(.9); SS("h3"); SS("h4",.5)
R(["tp 620.9 95.3 -707.6 0","wait 1"]); SS("s0"); move(5,25,0); SS("s1",.05); move(10,-25,0); SS("s2",.05); move(5,25,0)
R(["tp 630 95.3 -707.5 0","wait .8"]); move(4,20,0); SS("t0"); move(6,20,0); SS("t1",.05); move(10,-20,0)
R(["call %s trapTrigger.SprungTrap"%tr,"wait .8","call %s trapTrigger.enableTrapReset"%tr,"wait .3","tp 630 95.3 -707 0","wait .6"]); SS("t2")
hut=[o for o in objs("BuildingHealth",80) if "Leaf" in o[1]][0]
R(["call %s Inventory.RemoveItem 78 2 true true"%LP,"wait .6","set %s BuildingHealth.Hp 25"%hut[0],"call %s BuildingHealth.SpawnRepairTrigger"%hut[0],"tp 620.9 95.3 -707.6 0","wait 1"]); move(8,0,30); SS("r0")
R(["call %s Inventory.Equip 257 false"%LP,"wait 1.5"]); SS("r1"); fire(); time.sleep(.1); SS("r2",.05); time.sleep(.5); SS("r3",.1); fire(); SS("r4",.4)
json.dump(T,open("na.json","w")); fin("zzb1"); print(T,"took %.0f"%(time.time()-t0)); print("\n".join(l[:260] for l in log(p,"Replay|xception|finished|not found")))
subprocess=__import__("subprocess"); subprocess.run([sys.executable,"sh.py","na_all","4","470"]+list(T))
