"""wl.py: WATCH of the long fight run, seeks, shown copies and a shot at each"""
from wt import *
import subprocess
PR="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"; RES(1920,1080); p=pos()
R(["select zzt119","tab practice","wait .6"]); S("wl0",w=960)
if not has_watch(): ck(630,206); time.sleep(.4)
S("wl1",w=960); assert has_watch(); ck(800,510); t0=time.time()
while not log(p,"Replay camera: on") and time.time()-t0<30: time.sleep(.2)
time.sleep(1.5); ns=[]
print(R(["get %s._cast.Copies"%PR,"get %s._cast.Missing"%PR,"get %s._cast.BuildMs"%PR,"get %s._clock.Duration"%PR])[:900])
for t in (20,75,120,180,205,220):
    now=float(re.findall(r"[-\d.]+",G(PR+"._clock.T"))[0]); R(["call %s._clock.Seek %.1f"%(PR,t-now),"wait 1.2"]); 
    v=re.findall(r"= (True|False)",R(["get %s._cast._shown[%d]"%(PR,i) for i in range(40)])); n="wl%d"%t; S(n,w=960,wait=.05); ns.append(n); print(t,"clock",G(PR+"._clock.T"),"shown",v.count("True"),flush=True)
key(ESC); time.sleep(1.5); S("wle",w=960); ns.append("wle"); print("\n".join(x[:230] for x in log(p,"Replay (actor|break|cam)|xception|frozen")))
subprocess.run([sys.executable,"sh.py","wl_all","3","640"]+ns)
