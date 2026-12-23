"""ro.py <spot> <stand seconds> <tag>: RESTART (R), tap W, stand, walk to the end; shot of the finish"""
from bw import *
sp,w,tag=sys.argv[1],float(sys.argv[2]),sys.argv[3]; p=os.path.getsize(q.LOG)
R(["set static:Cheats GodMode true","select "+sp,"restart "+sp,"wait 1.2"]); S(tag+"a",w=640)
key("11",.1); time.sleep(w); dn("11"); t=time.time()
while time.time()-t<6 and not log(p,"finished in"): time.sleep(.05)
up("11"); time.sleep(1.2); S(tag+"b",w=640); print(P())
S(tag+"c",crop=(1320,150,1580,380),w=780); time.sleep(3); print("\n".join(x[:330] for x in log(p,"finished in|Results panel|pload|ebsite|Site board|xception|online|Online")))
