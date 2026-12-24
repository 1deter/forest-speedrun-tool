"""ez.py <zze|zzz>: restart key, stand, start the clock by its event / by leaving, finish, auto-restart, stand, again. Per-frame samples."""
from ar4 import *
import threading
sp=sys.argv[1]; EL="get %s._timer.Run.Elapsed"%T; PO="get player Transform.position"; n=[]
R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","set static:Cheats GodMode true","select "+sp])
p=os.path.getsize(q.LOG)
def samp(sec):
    t=R(["wait .3"]+[EL,PO]*int(sec*45)); v=re.findall(r" = (.*?)  \(",t); return [(float(v[i]),float(v[i+1].strip("()").split(",")[2])) for i in range(0,len(v)-1,2)]
def rnd(l):
    time.sleep(.8); a=st(); time.sleep(.3); b=st(); S("%s%s0"%(sp,l),w=640,wait=.02); n.append("%s%s0"%(sp,l)); print(l,"standing",a,b,flush=True)
    o=[]; th=threading.Thread(target=lambda:o.append(samp(2.6))); th.start(); time.sleep(.5)
    if sp=="zze": key("12",.7); 
    dn("11"); t=time.time()
    while time.time()-t<2.2 and len(log(p,"finished in"))<int(l): time.sleep(.02)
    up("11"); th.join(); s=o[0]; k=next((i for i,x in enumerate(s) if x[0]>0),None)
    print(l,"start around",s[max(0,k-2):k+3] if k is not None else s[-3:],"clock back to 0 / restarts:",sum(1 for x,y in zip(s,s[1:]) if y[0]<x[0]))
key("13"); rnd("1"); time.sleep(1.2); rnd("2"); time.sleep(1.5)
print("\n".join(x[:170] for x in log(p,"Run '|xception|\\[Error")))
