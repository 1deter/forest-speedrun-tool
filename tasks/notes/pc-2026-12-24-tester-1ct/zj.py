"""zj.py: ESC 0.3 / 0.6 / 0.9 s after a jump of 600 m while zones fill; plants left standing there, seen by a camera of my own"""
import sys; sys.argv=["z5","x"]
from z5 import *
z("call static:System.Reflection.Assembly LoadFrom "+O+"/../mp/zr/out/Zr1.dll","set %s._probe._allTypes null"%BR,"call %s._probe._typeCache.Clear"%BR,show=False)
L=lambda: re.search(r'returned "(.*)"',z("call static:Zr1 Left 50 -693 90",show=False)).group(1)[:170]
E=lambda n: z("call static:Zr1 Eye %s/../t/shots/%s.png 60 %s -693 12 270"%(O,n,Y),show=False)
Y=float(re.search(r"returned (-?[\d.]+)",R(["call static:Zr1 Gy 60 -693"])).group(1))+4
R(["select zz7","go zz7","wait 4"]); snap("j_0"); print(L()); E("j_0"); m=mark()
for k,w in enumerate((.3,.6,.9)):
    watch(); play(); R(["set %s._camSnap true"%M,"set %s._clock.T 21.5"%M,"wait %s"%w,"get camera Transform.position","call %s.ToggleReplayCamera"%M]); time.sleep(1); snap("j_%d"%(k+1)); diff("j_0","j_%d"%(k+1)); print(k,L())
time.sleep(3); print(L()); E("j_1"); since(m,"far views|xception|not all|not put back|rror")
