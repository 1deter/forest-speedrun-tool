"""k2.py <id> <s>: stands s seconds where the run started, birds written live every .2 s"""
import sys; KID,SEC=sys.argv[1],float(sys.argv[2]); sys.argv=["x"]
from k1 import *
import fa
dll8(); R_("set static:Cheats NoEnemies true","set static:Cheats GodMode true"); fa.PX,fa.PY,fa.PZ=650,95.1,-693; Q("Rec %s/%s.txt 0.2"%(BD,KID)); L=Tail()
m=fa.begin(KID,0); time.sleep(4); R_("shot k_"+KID); time.sleep(SEC-4); fa.finish(m); Q("Stop"); shots(Path("C:/ForestCopies/t64/b"),["k_"+KID]); logs_(L)
