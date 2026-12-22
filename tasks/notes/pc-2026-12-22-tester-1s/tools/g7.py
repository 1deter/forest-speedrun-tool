"""g7.py <pid> <n>: n timed runs, the game's own audio peak around checkpoint and finish"""
from g import *
import subprocess,numpy as np
PID=sys.argv[1]
for i in range(int(sys.argv[2])):
    p=os.path.getsize(q.LOG); key("13"); time.sleep(3.5); f=os.path.abspath("m%d.txt"%i)
    if os.path.exists(f): os.remove(f)
    m=subprocess.Popen(["powershell","-NoProfile","-ExecutionPolicy","Bypass","-File","meter.ps1",PID,"9000",f]); time.sleep(2.2)
    dn("11"); ev={}; t=time.time()
    while time.time()-t<4.5 and len(ev)<2:
        for k in ("checkpoint","finished in"):
            if k not in ev and log(p,k): ev[k]=time.time()
        time.sleep(.01)
    up("11"); m.wait(); x=open(f).read().split("\n")
    if "no session" in x[0]: print(x[0]); break
    a=np.array([[float(v) for v in l.split()] for l in x if l.strip()])
    w=lambda c,b,e: a[(a[:,0]>c+b)&(a[:,0]<c+e)][:,1].max(initial=0)
    print(i," ".join("%s: before %.3f, 0-0.6 s %.3f |"%(k,w(c,-.6,-.05),w(c,-.05,.6)) for k,c in ev.items()),flush=True)
