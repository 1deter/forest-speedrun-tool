"""rb1.py: the cave walk replay with the watcher wearing the rebreather / not: brightness and lights near"""
from lt import *
import subprocess
def go(n,takeoff):
    if G(PR+"._camOn")=="True": key(ESC); time.sleep(1)
    R(["select zzcw","restart zzcw","wait 4"])
    if takeoff: R(["call %s Inventory.UnequipItemAtSlot Chest false true false"%LP,"wait 1.5"])
    print(n,"rebreather",G("%s Stats.RebreatherIsEquipped"%LP)); S(n+"own",w=480)
    R(["call %s.ToggleReplayCamera"%PR,"wait 1.2","set %s.Paused true"%CK]); o=[n+"own"]
    for t in (2,10):
        R(["call %s.Seek %.3f"%(CK,t-float(G(CK+".T"))),"wait .6"])
        for v in ("FirstPerson","ThirdPerson"): R(["call %s.SetView %s"%(PR,v),"wait .5"]); S("%s%d%s"%(n,t,v[0]),w=480,wait=.05); o.append("%s%d%s"%(n,t,v[0]))
    print("\n".join(l[:150] for l in R(["type Light 14"]).splitlines() if "ebreath" in l or "layer" in l)); key(ESC); time.sleep(1); return o
a=go("rbw",False); b=go("rbn",True); subprocess.run([sys.executable,"sh.py","rb_all","5","380"]+a+b)
