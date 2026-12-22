from b1 import *
# sunset with it on: sample at fixed sun angles; and quick load + title-less Full restart level
R(["set %s._brightOn false"%M,"tp 428 78.48 -4 90","wait 2.5"]); ns=[]
R(["set %s._brightLevel 60"%M,"set %s._brightOn true"%M])
for a in (40,60,75,85,92,100,120):
    R(["set %s %s"%(TOD,a),"wait .4"]); n="bs%d"%a; S(n,w=640,wait=.05); ns.append(n); x=lev(n); time.sleep(3); S(n+"b",w=640,wait=.05); print("sun",a,x,"| 3 s later",lev(n+"b"))
R(["set %s 180"%TOD,"wait 1"]); print("G",G(TOD))
for k in range(5): n="bt%d"%k; S(n,w=640,wait=.05); print("night, on",k*4,"s",lev(n)); time.sleep(4)
subprocess.run([sys.executable,"sh.py","bs_all","4","420"]+ns)
