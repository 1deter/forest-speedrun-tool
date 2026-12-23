"""yb.py: the inventory in a run, live pictures and the recorded hover, then the same moments in the replay"""
from rel import *
from rel import grab
import subprocess
R(["select zzt153","restart zzt153","wait 3"]); p=os.path.getsize(q.LOG); N=[]
dn("11"); time.sleep(.5); up("11"); key("0F",.05); t0=time.time()
for i in range(6): N.append(grab("yl%d"%i)); time.sleep(.15)
print("live span %.1f"%(time.time()-t0)); key("0F"); time.sleep(1.2); dn("11"); time.sleep(4); up("11"); time.sleep(1)
key("43"); time.sleep(1.2)
for i in range(6): N.append(grab("yr%d"%i)); time.sleep(.1)
subprocess.run([sys.executable,"sh.py","yb_all","6","330"]+N); print("\n".join(log(p,"Run '|rror|xception")))
