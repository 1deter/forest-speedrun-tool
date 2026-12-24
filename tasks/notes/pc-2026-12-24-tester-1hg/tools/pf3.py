"""pf3.py: as pf1, spot zz-g with a start state and the split cave-enter-cave02"""
from pf1 import *
import pf1
pf1.ID=p507.ID=ID="zz-g"
def mkspot():
    R(["set static:Cheats NoEnemies true","tab close"]); spot(ID,"checkpoint = event cave-enter-cave02\n"); R(["go "+ID,"wait 1"]); m=os.path.getsize(LG); print(R(["call %s.CaptureStartState %s._current"%(PR,PR)])[-200:]); t=time.time()
    while time.time()-t<30 and not lines(m,"tart state"): time.sleep(.5)
    print("\n".join(lines(m,"tart state|avestate")[:6]),G(PR+".CurrentHasStartState"),G("static:Cheats GodMode"))
def run():
    m=os.path.getsize(LG); R(["go "+ID,"wait 4"]); open("p507.mark","w").write(str(m)); R(["set static:Cheats NoEnemies true","tp 650 95.4 -686 0","wait .8"]); print("status",G(M+"._timer.Status"),P(),G("static:Cheats GodMode")); fall(); S("g_wake"); print("split",G(M+"._timer.Status"),"\n".join(lines(mk(),"Game event|split|captur|tart state|estor")))
if __name__=="__main__":
    for a in sys.argv[1:]: globals()[a]()
