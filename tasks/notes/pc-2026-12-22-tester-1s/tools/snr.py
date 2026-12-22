"""snr.py: about 45 s run on zzbm with every kind of sound, real keys and mouse"""
from z import *
from gm import god
god(True); SP="static:ForestOverlay.Game.SoundProbe"; p=os.path.getsize(q.LOG)
R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","call %s Inventory.AddItem 29 5 true false null"%LP,"select zzbm","restart zzbm","wait 2","call %s Inventory.Equip 80 false"%LP,"wait 1.5","call %s Begin"%SP])
EL="BepInEx_Manager OverlayPlugin._host._modules[runtimer].Run.Recorder.Elapsed"; t0=[0]
key("11",.1); t0=time.time()
def mk(n): print("%5.1f %s"%(time.time()-t0,n),flush=True)
mk("walk"); key("11",5); mk("run"); dn("2A"); key("11",4); up("2A"); mk("jump"); key("39"); time.sleep(1); key("39"); time.sleep(1)
mk("swing")
for _ in range(4): fire(); time.sleep(1.1)
S("n0",w=640,wait=.05); mk("bag"); key("17"); time.sleep(1.5); S("n1",w=640,wait=.05); key("17"); time.sleep(1.5)
mk("book"); key("30"); time.sleep(2); S("n2",w=640,wait=.05); key("30"); time.sleep(1.5)
mk("bomb"); R(["call %s Inventory.Equip 29 false"%LP,"wait 1.8"]); fire(); time.sleep(5); S("n3",w=640,wait=.05); mk("end")
open("rep.txt","w",encoding="utf-8").write(R(["call %s Report"%SP,"call %s End"%SP])); R(["tp 900 90 900","wait 1.5"]); print("\n".join(x[:260] for x in log(p,"Replay (props|sounds)|finished|xception|rror")))
