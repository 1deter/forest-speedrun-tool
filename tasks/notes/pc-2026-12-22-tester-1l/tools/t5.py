from h import *
import subprocess
t0=time.time(); ns=[]
for i in range(7):
    n="t5%d"%i; S(n,w=960,wait=.05); ns.append(n); print(round(time.time()-t0,1)); time.sleep(1.6)
subprocess.run([sys.executable,"sh.py","t5_all","3","560"]+ns); print("\n".join(log(0,"otice|NEW LOOK|xception|Fresh")[:12]))
