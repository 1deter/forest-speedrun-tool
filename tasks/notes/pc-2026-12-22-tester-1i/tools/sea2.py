from z import *
import z; z.PRE="seb"
D="BepInEx_Manager OverlayPlugin._host._modules[deathtools]"; GM="static:Cheats GodMode"
p=os.path.getsize(q.LOG)
R(["set %s._godModeCfg.Value false"%D]); time.sleep(.6); print("own off in flight:",G(GM))
key(ESC); time.sleep(1); print("after ESC:",G(GM)); st("esc")
key("4A"); time.sleep(.6); print("noclip again:",G(GM)); flyto(1400,20,700,1.5)
print("\n".join(log(p,"god mode|oclip: o")))
t0=time.time()
H=["get %s Stats.%s"%(LP,k) for k in("Health","Energy","AirBreathing.CurrentLungAir")]
lo=999
while time.time()-t0<100:
    v=[float(x) for x in re.findall(r" = ([\d.]+)",R(H))]; lo=min(lo,v[0]); time.sleep(4)
print("last",v,"lowest health",lo,P()); st("after 100 s")
