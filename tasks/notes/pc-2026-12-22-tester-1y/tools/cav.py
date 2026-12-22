"""cav.py <tag> [spot]: from the surface, WATCH a cave spot's run by clicks; shots 1, 4, 8 s after"""
from wt import *
import subprocess
tag=sys.argv[1]; sp=sys.argv[2] if len(sys.argv)>2 else "zzcx"; PR="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"
if G(PR+"._camOn")=="True": key(ESC); time.sleep(1)
if OPEN()=="True": key(ESC); time.sleep(.5)
R(["tp 428 79 -4","wait 3"]); print("cave",G("%s IsInCaves"%LP),P()); N=[]
def s(n): S(tag+n,w=640,wait=.05); N.append(tag+n)
s("0"); key(F2); time.sleep(.5); R(["select "+sp,"tab practice","wait .5"]); s("1menu")
for row in (0,207,227,247,267):
    if row: ck(700,row); time.sleep(.3)
    if has_watch(): break
s("2row"); p=pos(); ck(800,510); t0=time.time()
while not log(p,"Replay camera: on") and time.time()-t0<25: time.sleep(.05)
t1=time.time(); print("on after %.1f s"%(t1-t0))
for d in (1,4,8): time.sleep(max(0,t1+d-time.time())); s("w%d"%d); print(d,"cave",G("%s IsInCaves"%LP),"cam",G("camera Transform.position"))
key(ESC); time.sleep(1.5); s("esc"); print("\n".join(x[:220] for x in log(p,"Replay|cave|xception|rror")))
subprocess.run([sys.executable,"sh.py",tag+"_all","4","480"]+N)
