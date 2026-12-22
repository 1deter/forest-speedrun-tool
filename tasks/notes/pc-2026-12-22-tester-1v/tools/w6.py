"""w6.py: an empty bag and an old run, each on a spot with no saved start"""
from snw import *
import asspot
if G(PR+"._camOn")=="True": key(ESC); time.sleep(1)
asspot.asspot("zzr1n",r"..\runs\r1.run","zz-t119w.txt","zzt119w"); D=os.path.dirname(q.DIR)
b=open(D+r"\segments\zz-zzr1n.txt").read(); open(D+r"\segments\zz-zzr1n.txt","w").write(b)
am=lambda: re.findall(r"returned (\d+)",R(["call %s Inventory.AmountOf %d false"%(LP,i) for i in (29,175,56,80)]))
R(["select zzr1n","restart zzr1n","wait 1.5"]); a=am(); R(["call %s Inventory.RemoveItem %d 1 false false"%(LP,i) for i,n in zip((29,175,56,80),a) for _ in range(int(n))]+["wait .5"]); print("bag before",a,"now",am())
for sp,ts in (("zzr1n",(4.5,5.5,23.5)),("s-82bcc808d1c3",(3,8))):
    p=os.path.getsize(q.LOG); R(["select "+sp,"restart "+sp,"wait 1"]); R(["call %s.ToggleReplayCamera"%PR]); t0=time.time()
    while not log(p,"Replay camera: on") and time.time()-t0<15: time.sleep(.1)
    print(sp,"on",G(PR+"._camOn"),am())
    for i,t in enumerate(ts):
        d=t-clk()[0]; time.sleep(max(0,d)); S("w6%s%d"%(sp,i),w=640,wait=0)
    print(st()); key(ESC); time.sleep(1); print("bag after",am(),"\n".join(x[:330] for x in log(p,"Replay|Held|could not|xception|rror")))
