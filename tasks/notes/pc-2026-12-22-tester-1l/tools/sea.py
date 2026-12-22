from z import *
import z; z.PRE="sea"
D="BepInEx_Manager OverlayPlugin._host._modules[death]"
print(R(["set %s._godModeCfg.Value false"%D])[:200]); time.sleep(.5)
GM="static:Cheats GodMode"
print("own god mode off:",G(GM))
p=os.path.getsize(q.LOG)
key("4A"); time.sleep(.5); print("noclip:",G(GM))
flyto(1400,20,700,1.5); st("in the sea",w=640)
print("\n".join(log(p,"god mode|oclip")))
json=None
open("sea.t","w").write(str(time.time())+" "+str(p))
