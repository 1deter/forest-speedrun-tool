from z import *
import subprocess; ns=[]
RES(1024,768)
for pre,k in(("inv","0F"),("book","21")):
    key(k); time.sleep(1.8); key(F2); time.sleep(.7); R(["tab settings"]); time.sleep(.6)
    n="w-%s0"%pre; S(n,w=960,wait=.05); ns.append(n); front(); I.point_at(300,450)
    for _ in range(5): I.mouse(0,0,-120,0x800); time.sleep(.05)
    time.sleep(.5); n="w-%s1"%pre; S(n,w=960,wait=.05); ns.append(n); print(pre,G("%s Inventory.CurrentView"%LP))
    key(ESC); time.sleep(.5); OPEN()=="True" and key(F2); time.sleep(.3); n="w-%s2"%pre; S(n,w=960,wait=.05); ns.append(n); key(k); time.sleep(1.4); print("end",G("%s Inventory.CurrentView"%LP))
subprocess.run([sys.executable,"sh.py","w_all","3","560"]+ns)
