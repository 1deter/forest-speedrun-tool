"""wr1.py: item 1: WATCH r1 whole in first person with grabs; pause; 0.1x; jumps; play on; ESC"""
from snw import *
import asspot,shutil
D=os.path.dirname(q.DIR); shutil.copy(r"..\keep\zzt119w.fosave",D+r"\savestates\segments\zzr1.fosave"); asspot.asspot("zzr1",r"..\runs\r1.run","zz-t119w.txt","zzt119w")
PS=PR+"._props"; BS=PR+"._bodies"
def roots(): return sorted(re.findall(r"  (ForestOverlay_\S+)",R(["roots ForestOverlay"])))
R(["select zzr1","restart zzr1","wait 1.5"]); print("base",roots()); p=won("zzr1"); R(["call %s.SetView FirstPerson"%PR]); print(log(p,"on - |comparison run of"))
g=Grab(); time.sleep(.3); v,t=clk(); time.sleep(31.5-v); v2,t2=clk(); g.end("r1R",t-v); print("clock",v,v2,"rate %.3f"%((v2-v)/(t2-t)),st())
R(["set %s.Paused true"%CK]); seek(10.6); time.sleep(.4); a=st(); S("p1a",w=640,wait=.05); time.sleep(1.2); S("p1b",w=640,wait=.05); print("paused in the 2nd bomb's flight",a,"->",st())
for x in (3,14,26,8,11): seek(x); time.sleep(.15)
print("5 jumps, paused",st())
R(["set %s.SpeedIndex 0"%CK,"set %s.Paused false"%CK]); v,t=clk(); a=st(); time.sleep(4); v2,t2=clk(); print("slow",G(CK+".Speed"),"rate %.3f"%((v2-v)/(t2-t)),a,st()); S("p1c",w=640,wait=.05)
R(["set %s.SpeedIndex 3"%CK]); seek(12); a=st(); v,t=clk(); time.sleep(5); v2,t2=clk(); print("play on from 12 at",G(CK+".Speed"),"rate %.3f"%((v2-v)/(t2-t)),a,st()); print("roots in replay",len(roots()),sorted(set(re.sub(r"[-\d]+$","",x) for x in roots())))
key(ESC); time.sleep(1.2); print("after ESC on",G(PR+"._camOn"),"loops",G(SN+"._on.Count"),roots()); S("p1e",w=640); print("\n".join(x[:420] for x in log(p,"Replay (sounds|props|bodies|actors)|could not|xception|rror")))
