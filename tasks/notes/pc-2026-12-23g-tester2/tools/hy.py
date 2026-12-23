"""hy.py: T-1210 step 23 by hand, the test tool's way of placing, real axe swings, and what is drawn round each building written down (BuildProbe.Drawn)"""
from setg2 import *
import subprocess
PR="call static:ForestOverlay.Game.BuildProbe "; D=os.path.abspath("../out/hy").replace("\\","/"); os.makedirs(D,exist_ok=True)
C={"Cross":(640,-673),"BonFire":(664,-673)}
q(["tab close","set static:Cheats GodMode true","set static:Cheats NoEnemies true",OFF,"call %sAddItem 80 1 true false null"%LP,"wait .5"])
r=Script("hy",S); K=[]
def look(k,who="run"): r.L.append(PR+"Drawn %s %s 9 %s/%s.%s.%d.txt"%(C[k]+(D,k,who,len(r.notes)-1))); K.append((len(r.notes)-1,k))
def one(k,d,extra=()):
    x,z=C[k]; v=["tp %s 95.6 %s 0 0"%(x,z-8),"wait .5"]; near=["tp %s 95.6 %s 0 0"%(x+(2.7 if k=="Cross" else 0),z-d),"wait .4"]
    r.do(PR+"Stand %s %s 0"%(x,z-4),PR+"Make "+k,"wait .5",PR+"Aim %s %s 4"%(x,z),"wait .2",PR+"Place",*v); r.shot(k+" blueprint",.4); look(k)
    r.do(PR+"Build %s %s 9"%(x,z),"wait .8",*extra); r.shot(k+" built",.2); look(k)
    r.do("call %sEquip 80 false"%LP,"wait 1.4")
    for n in (1,2):
        r.do(*near,"press Fire1 4","wait 1.5"); r.shot(k+" near, hit %d"%n,0); look(k); r.do(*v); r.shot(k+" hit %d"%n,.6); look(k)
    r.do(PR+"Away",OFF)
if __name__=="__main__":
    one("Cross",1.0); one("BonFire",3.2,(PR+"Use 664 -673 1.0 %s/use.txt"%D,) if 0 else ())
    r.shot("at rest",2.5); look("BonFire")
    json.dump(K,open("../out/hy_k.json","w")); r.go(w=200); sh(["hy_l%d"%i for i in range(len(r.notes))],"hy",5,384)
