from z import *
import z; z.PRE="g20"
GM="static:Cheats GodMode"
g=lambda l:print("%-26s god %s noclip %s pos %s"%(l,G(GM),isOn(),P()))
p=os.path.getsize(q.LOG)
g("in flight"); R(["restart s-3a58ac22f1ef","wait 3"]); g("after quick load"); st("ql")
key("4A"); time.sleep(.6); g("flight again"); R(["setting deaths.ondeath"])
key("4A"); time.sleep(.8); g("noclip key off")
D="BepInEx_Manager OverlayPlugin._host._modules[deathtools]"
R(["set %s._godModeCfg.Value true"%D]); time.sleep(.4); g("own on")
key("4A"); time.sleep(.6); g("own on, flight"); key(ESC); time.sleep(.8); g("own on, after ESC")
R(["set %s._godModeCfg.Value false"%D]); time.sleep(.4); g("own off")
print("\n".join(log(p,"god mode|Noclip: o|xception|legal|OK")))
