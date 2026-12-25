"""zrun.py <tag> <start key> <seconds>: starts, waits for the clock, first input after n s, picture, log"""
from g2 import *
T,k,s=sys.argv[1],sys.argv[2],float(sys.argv[3]); p=os.path.getsize(q.LOG); key(k); t=time.time()
while time.time()-t<45 and not log(p,"clock started"): time.sleep(.02)
print("clock after %.1f"%(time.time()-t),log(p,"clock started")[:1])
if log(p,"clock started"): time.sleep(max(0,s-.25)); key("11"); time.sleep(1.5)
grab(T); print("\n".join(log(p,"Run |Runs |clock|xception|rror|inish|best")[-14:]))
