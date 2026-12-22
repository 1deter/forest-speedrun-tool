from pan1 import *
from bw import PR,CK,won,clk
import asspot,shutil
D=os.path.dirname(q.DIR); asspot.asspot("zzpnw",r"..\runs\pannw.run","zz-pan.txt","zzpan"); shutil.copy(D+r"\savestates\segments\zzpan.fosave",D+r"\savestates\segments\zzpnw.fosave")
def left(): return sorted(re.findall(r"  (ForestOverlay_\S+)",R(["roots ForestOverlay"])))
print("before",left())
for sp in("zzpnw","zzpan"):
    R(["select "+sp,"restart "+sp,"wait 2.2"]); a=(panels()[0],P()); p=won(sp); assert log(p,"on - '%s'"%sp); o=[]
    if sp=="zzpnw": print(R(["fields "+CK])[:900])
    while float(clk()[0])<6.2: o.append("%.1f:%d"%(clk()[0],panels()[0])); (3.9<clk()[0]<4.4) and S("pw-"+sp,w=640,wait=0); time.sleep(.25)
    print(sp,"before",a,"during",o,P()); key(ESC); time.sleep(1.5); print("after ESC",panels()[0],P(),left()); S("pe-"+sp,w=640,wait=.05); print("\n".join(x[:230] for x in log(p,"Replay (props|actors): \d|panel breaks|xception|rror")))
