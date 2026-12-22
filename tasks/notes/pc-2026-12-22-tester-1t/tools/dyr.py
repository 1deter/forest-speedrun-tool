"""dyr.py: records the hand-lit dynamite at zzbm with live grabs"""
from z import *
from bw import Grab
EL="BepInEx_Manager OverlayPlugin._host._modules[runtimer].Run.Recorder.Elapsed"
R(["set static:Cheats GodMode true","select zzbm","restart zzbm","wait 1","call %s Inventory.Equip 175 false"%LP,"wait 1.6"]); p=os.path.getsize(q.LOG)
key("11",.1); g=Grab(); a=time.time(); v=float(G(EL)); off=(a+time.time())/2-v
dn("10"); time.sleep(2.2); up("10"); time.sleep(1.4); fire(); time.sleep(.4); n=len(re.findall(r"^#-",R(["type Bomb 90"]),re.M)); time.sleep(5); g.end("dyL",off)
print("bombs in the air",n); R(["tp 900 90 900","wait 1.2"]); print("\n".join(x[:260] for x in log(p,"Replay (props|sounds)|finished|xception|rror")))
