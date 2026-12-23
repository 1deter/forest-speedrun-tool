from rn1 import *
from lt import fin
import subprocess
T.clear(); t0=time.time()
R(["set static:Cheats GodMode true","set static:Cheats NoEnemies true","set static:TheForestAtmosphere Instance.TimeOfDay 60","select zzb1","restart zzb1","wait 1"]); R(["destroy "+x[0] for ty in ("BuildingHealth","Craft_Structure") for x in objs(ty,120)]+["axis Vertical 1 0.2","wait .3"]); p=os.path.getsize(q.LOG)
place("LeafShelter","620 95.3 -715 0",True); place("TrapDeadfall","630 95.3 -715 0",True); tr=objs("trapTrigger",60)[0][0]; print([o[1:5] for o in objs("BuildingHealth",80)])
R(["tp 630 95.3 -707.5 0","wait .8"]); SS("t0"); move(4,20,0); SS("t1",.05); move(4,-20,0)
R(["tp 621 95.3 -712 0","wait .7"]); SS("f0"); R(["tp 621 95.3 -720 0","wait .7"]); SS("f1")
if len(sys.argv)>1: print(R(["call static:RD2X Near a 14 %s/near_f1.txt"%O])[-200:])
R(["call %s trapTrigger.SprungTrap"%tr,"wait .8","call %s trapTrigger.enableTrapReset"%tr,"wait .3","tp 630 95.3 -707 0","wait .7"]); SS("t2")
json.dump(T,open("nb.json","w")); fin("zzb1"); print(T,"took %.0f"%(time.time()-t0)); print("\n".join(l[:200] for l in log(p,"Replay prompts|xception|finished|not found"))); subprocess.run([sys.executable,"sh.py","nb_all","3","560"]+list(T))
