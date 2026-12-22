from z import *
import z; z.PRE="wh"
def ck(x,y): click(int(x*2560/960),int(y*2560/960))
W=lambda: ck(773,591)
def L(p): print("   "+"\n   ".join(x[:170] for x in log(p,"Replay camera: (off|put|on)|Noclip: o|armed|Restart|xception|Teleport|restoring the")))
pos=lambda: os.path.getsize(q.LOG)
if isOn(): key(ESC); time.sleep(.5)
key(F2); time.sleep(2); p=pos(); key(ENT); time.sleep(2.5); print("ENTER 2 s after F2, no click: open",OPEN()); L(p)
if OPEN()=="True": key(ESC); time.sleep(.6)
else: key(ESC); time.sleep(1.2)
key("4A"); time.sleep(.5); flyto(453.57,74.5,-9.71,.1); p=pos(); key(F2); time.sleep(.6); W(); time.sleep(4); st("rock replay"); key(ESC); time.sleep(1.5); st("rock end"); dn("11"); time.sleep(.5); up("11"); print("rock:",P(),"health",G("%s Stats.Health"%LP)); L(p)
p=pos(); key(F2); time.sleep(.6); W(); time.sleep(3); key(F2); time.sleep(.5); R(["tab views","wait .5"]); st("views in replay"); ck(300,224); typ("440 79 10"); key(ENT); time.sleep(2.5); st("typed go to"); print("go to:",P(),"open",OPEN()); L(p)
R(["tab practice","tab close","wait .5"]); p=pos(); key(F2); time.sleep(.6); W(); time.sleep(3.5); key("13"); time.sleep(4); st("after R"); print("R:",P()); L(p); sheet(3)
