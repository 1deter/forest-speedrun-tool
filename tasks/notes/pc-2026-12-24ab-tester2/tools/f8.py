"""f8.py: one cannibal clean, then with the game's own skin damage (all four places), in a run"""
import sys; sys.argv[1:]=["b"]
from b27 import *
from b1 import H
import ob
F="call static:Fp4 "
def q(l): return said(G.run(F+l,errors_ok=True)[0])
with Session("f8",["Fire"]) as S:
    T=S.T; T.spread(); ob.dlls(); X,Z=650,-693; T.spot(); R=Rec(S,None)
    G.run("set %s TheForestAtmosphere.TimeOfDay 45"%H("TheForestAtmosphere"),"set static:Cheats NoEnemies false"); R.begin()
    R.do(probe("Stand",X,Z,0),"wait .4"); q("Enemy a amount_male=1 %d %d"%(X,Z+4))
    for _ in range(15):
        v=q("Hp a 100000")
        if "FAIL" not in v: break
        time.sleep(.2)
    P_=F+"Place a %d %s"%(X,Z+3)
    R.do("wait .8")
    for k in range(2): R.do(P_,"wait .06"); R.look("clean%d"%k,X,Z+2,6)
    h=[a for a,p in near("EnemyHealth",X,Z+3,6)][0]
    R.do(*["call %s EnemyHealth.setSkinDamage %d"%(h,i%4) for i in range(16)],"wait .3")
    for k in range(4): R.do(P_,"wait .06"); R.look("cut%d"%k,X,Z+2,6)
    R.finish(); open("last.txt","w").write(str(S.f)); G.run("set static:Cheats NoEnemies true"); print(S.f)
