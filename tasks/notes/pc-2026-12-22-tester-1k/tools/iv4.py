from z import *
import subprocess; ns=[]
for pre,k in(("inv","0F"),("book","21")):
    key(k); time.sleep(1.8); key(F2); time.sleep(.7); click(400*2,57*2); time.sleep(.6)
    n="u-%s0"%pre; S(n,w=960,wait=.05); ns.append(n); front(); I.point_at(700,700)
    for _ in range(5): I.mouse(0,0,-120,0x800); time.sleep(.05)
    time.sleep(.5); n="u-%s1"%pre; S(n,w=960,wait=.05); ns.append(n); print(pre,G("%s Inventory.CurrentView"%LP))
    key(ESC); time.sleep(.5); OPEN()=="True" and key(F2); time.sleep(.3); n="u-%s2"%pre; S(n,w=960,wait=.05); ns.append(n); key(k); time.sleep(1.4); print("end",G("%s Inventory.CurrentView"%LP))
subprocess.run([sys.executable,"sh.py","u_all","3","560"]+ns)
