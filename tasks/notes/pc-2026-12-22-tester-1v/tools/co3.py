"""co3.py: own ms of the recording calls (profiler on overlay::Read / StartPrefix) in a fight run of 25 s with bombs"""
from pt import *
RT="BepInEx_Manager OverlayPlugin._host._modules[runtimer]"
R(["set %s._recordActors.Value true"%RT,"set %s._profilerExtraCfg.Value overlay::Read,overlay::StartPrefix"%M,"set static:Cheats GodMode true","select zzt119w","restart zzt119w","wait 2"])
if G(M+"._profiler.Active")!="True": R(["call %s.ToggleProfiler"%M]); time.sleep(12)
n=int(re.search(r"= (\d+)",R(["get %s._count"%T_])).group(1)); print("hooked",n)
R(["call %s Inventory.Equip 80 false"%LP]); key("11",.1); P_=Prof(["PropWatch","SoundWatch","BodyWatch","ActorReader","ActorWatch","HeldFx"]); print([x for _,x in P_.sl]); P_.read(); p=os.path.getsize(q.LOG)
f0=[float(x) for x in re.findall(r" = ([\d.]+)",R(["get static:UnityEngine.Time frameCount"]))][0]
for k in range(8):
    c=re.findall(r"^#\S+  .*?  \(([^)]*)\)  ([\d.]+) m",R(["type mutantTypeSetup 120"]),re.M)
    if c: x,y,z=[float(v) for v in c[0][0].split(",")]; R(["tp %.2f %.2f %.2f 0"%(x,y+.6,z-1.6)])
    fire(); time.sleep(2.2); P_.read()
f1=[float(x) for x in re.findall(r" = ([\d.]+)",R(["get static:UnityEngine.Time frameCount"]))][0]; print("frames",f1-f0); P_.end(); R(["call %s.ToggleProfiler"%M]); print("\n".join(x[:300] for x in log(p,"xception|Perf")))
