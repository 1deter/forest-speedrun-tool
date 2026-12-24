"""pf1.py: run zz-f: first death by a fall with no enemy near, wake in Cave 2, WALK out, end on the surface"""
from p507 import *
import p507
p507.ID=ID="zz-f"
def fall():
    R(["set player PlayerStats.Health 30","tp 650 190 -686 0"]); t=time.time(); w=[0,0,0]
    while time.time()-t<30:
        time.sleep(.4); w=[float(v) for v in re.findall(r"-?\d+\.?\d*",P())]
        if w[0]<-100: break
    print("woke %.1f s"%(time.time()-t),P(),G("player PlayerStats.Health"))
def beg():
    spot(ID); R(["call %s._timer.Abort"%M,"wait .3","set static:Cheats NoEnemies true","tab close"]); start(); R(["set static:Cheats NoEnemies true"]); fall(); S("f_wake"); print(P(),"\n".join(lines(mk(),"Game event|captur|cave|Death")))
def out():
    R(["tp -186.83 53.45 1011.40 37.8","wait .7"]); S("f_door"); print(P()); R(["axis Vertical 1 3","wait .8","press Take","wait .8","press Take","wait .8","press Take","wait 7"]); S("f_out"); print(P(),"\n".join(lines(mk(),"Game event|cave|Cave")))
if __name__=="__main__":
    for a in sys.argv[1:]: globals()[a]()
