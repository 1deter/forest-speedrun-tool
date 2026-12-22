from pan1 import *
from wt import watch,has_watch,ck
PR="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"
p=os.path.getsize(q.LOG)
R(["tp 428 79 -4","wait 2.5"]); print("after finish",P(),"panels",panels()[0]); 
R(["restart zzpan","wait 2.5"]); print("after the quick load",P(),"panels",panels()[0]); S("pan2a",w=800)
time.sleep(.5); lg(p); p=os.path.getsize(q.LOG)
R(["tab practice","wait .6"]); 
if not has_watch(): ck(630,206); time.sleep(.4)
S("pan2l",w=800); assert has_watch(); ck(800,510); t0=time.time()
while not log(p,"Replay camera: on") and time.time()-t0<20: time.sleep(.1)
key("39"); now=lambda: float(re.findall(r"[-\d.]+",G(PR+"._clock.T"))[0])
for t in (.2,.48,1.2,.2,1.5):
    R(["call %s._clock.Seek %.3f"%(PR,t-now()),"wait .5"]); print("clock %.2f"%now(),"panels",panels()[0]); S("pan2t%d"%int(t*100),w=800,wait=.05)
key(ESC); time.sleep(1.5); print("after the replay: panels",panels()[0]); R(["restart zzpan","wait 2.5"]); print("restart: panels",panels()[0]); lg(p)
