from wt import *
import subprocess; ns=[]
def s(n): S(n,w=960,wait=.05); ns.append(n)
if OPEN()!="True": key(F2); time.sleep(.6)
ck(75,195); time.sleep(1.2); s("t0"); ck(645,169); time.sleep(.8); s("t1"); key(F2); time.sleep(.6); p=pos(); key(F2); time.sleep(.8); s("t2"); key(ENT); time.sleep(3); s("t3"); print("open",OPEN())
print("\n".join(x[:180] for x in log(p,"Replay|Practice|xception|Watch")[-8:]))
subprocess.run([sys.executable,"sh.py","e_all","2","760"]+ns)
