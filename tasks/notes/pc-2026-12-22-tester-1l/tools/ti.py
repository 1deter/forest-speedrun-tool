from h import *
t0=time.time(); names=[]
for i in range(int(sys.argv[1])):
    n="ti%d"%i; S(n,w=640,wait=.05); names.append(n); print("%.1f"%(time.time()-t0)); time.sleep(max(0,2.2*(i+1)-(time.time()-t0)))
import subprocess; subprocess.run([sys.executable,"sh.py","ti_all","4","480"]+names); print("\n".join(log(0,"resh slate|NEW LOOK|xception")))
