"""spd.py <spot> <from> : clock rate, sounds started and bomb copies at 0.1x and 2x, against the run's own lines"""
from snw import *
sp=sys.argv[1]; R(["select "+sp,"restart "+sp,"wait 1.5"]); p=won(sp); assert log(p,"on - '%s'"%sp)
t0=float(sys.argv[2])
R(["set %s.Paused true"%CK]); 
for i in range(8):
    R(["set %s.SpeedIndex %d"%(CK,i)]); v=G(CK+".Speed"); print(i,v,end="; ")
    if v=="0.1": lo=i
    if v=="2": hi=i
print(); 
for i,d in((lo,9),(hi,2.2),(3,3.6)):
    R(["set %s.Paused true"%CK,"set %s.SpeedIndex %d"%(CK,i)]); seek(t0); time.sleep(.3); a=st(); R(["set %s.Paused false"%CK]); v,t=clk(); time.sleep(d/2); S("sp%d"%i,w=640,wait=0); time.sleep(d/2); v2,t2=clk(); b=st(); print("index",i,"rate %.3f"%((v2-v)/(t2-t)),"T %.2f to %.2f"%(v,v2),"played",a["played"],"->",b["played"],"loops",b["loops"])
R(["set %s.SpeedIndex 3"%CK]); key(ESC); time.sleep(1); print("left",sorted(re.findall(r"  (ForestOverlay_\S+)",R(["roots ForestOverlay"]))),"\n".join(log(p,"could not|xception|rror")))
