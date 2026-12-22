from z import *
import z; z.PRE="n"
ck=lambda x,y: click(int(x*2560/960),int(y*2560/960)); pos=lambda: os.path.getsize(q.LOG)
HB="BepInEx_Manager OverlayPlugin._host.Hotkeys._bindings"
def L(p): print("   "+"\n   ".join(x[:190] for x in log(p,"Replay camera: (off|put|on)|armed|Restart|xception|Teleport|restoring the")))
def watch():
    key(F2); time.sleep(.7); ck(371,171); ck(700,286); ck(773,591); time.sleep(3.2)
if OPEN()=="True": key(ESC); time.sleep(.6)
n=int(re.search(r"\d+",G(HB+".Count")).group()); t=R(["get %s[%d].Id"%(HB,i) for i in range(n)]); ids=re.findall(r'\.Id = "([^"]*)"',t); k=ids.index("practice.goToSpot"); print(n,k)
R(["set %s[%d].Entry.Value F7"%(HB,k)]); time.sleep(.3)
watch(); st("watch"); p=pos(); key("41"); time.sleep(4); st("F7 in replay"); print(P()); L(p)
dn("11"); time.sleep(.6); up("11"); time.sleep(.5); st("walked"); 
R(["tp 428 78.48 -4","wait 2"]); watch(); p=pos(); key(F2); time.sleep(.6); st("overlay in replay"); key("41"); time.sleep(4); st("F7 over the overlay"); print(P()); L(p)
if OPEN()=="True": key(ESC); time.sleep(.6)
R(["tp 428 78.48 -4","wait 2"]); watch(); p=pos(); R(["go s-3a58ac22f1ef","wait 2.5"]); st("bridge go"); print(P()); L(p); time.sleep(2); st("later"); L(p)
R(["set %s[%d].Entry.Value R"%(HB,k)]); sheet(3)
