"""z2c.py: zones never used: WATCH three times, slowly past x 130..93, ESC there (runner far), then ESC back at the start, then ESC 0.5 s after a 250 m jump"""
from zl import *
R(["select zz3","go zz3","wait 4"]); snap("c_0"); m=mark()
for k,(a,sp,w,b) in enumerate([(4.4,.3,6,None),(4.4,.3,5,.2),(1,1,1,10.5)]):
    watch(); R(["set %s._clock.Speed %s"%(M,sp)]); seek(a); play(); time.sleep(w)
    if b is not None: seek(b); time.sleep(.5 if k==2 else 2)
    print("T",G(M+"._clock.T")); snap("c_r%d"%k); esc(); time.sleep(1); snap("c_%da"%k); time.sleep(4); snap("c_%db"%k)
    fe("c_0","c_r%d"%k); diff("c_0","c_r%d"%k); diff("c_0","c_%da"%k); diff("c_0","c_%db"%k)
since(m,"far views|xception|not all|not put back"); print(P())
