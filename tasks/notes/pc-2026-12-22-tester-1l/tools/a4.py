from wt import *
import subprocess
ck(630,206); time.sleep(.5); S("a4-row",w=960); assert has_watch()
p=pos(); t0=time.time(); ck(800,510); n=["a4-row"]; on=None
while time.time()-t0<45:
    if log(p,"Replay camera: on"): on=time.time(); break
    time.sleep(.3)
print("camera on after",on and round(on-t0,1)); 
for w in(.5,3,2.5,2.5,1.5):
    time.sleep(w); k="a4-%.1f"%(time.time()-(on or t0)); S(k,w=960,wait=.05); n.append(k)
key(ESC); time.sleep(1.5); S("a4-esc",w=960); n.append("a4-esc"); print(P(),OPEN()); print(R([q.HELD])[-130:])
a=P(); dn("11"); time.sleep(.6); S("a4-w",w=960,wait=.05); up("11"); n.append("a4-w"); print(a,"->",P())
subprocess.run([sys.executable,"sh.py","a4_all","3","760"]+n)
print("\n".join(x[:200] for x in log(p,"Replay|eplay|xception|Error|armed|building|Watch")))
