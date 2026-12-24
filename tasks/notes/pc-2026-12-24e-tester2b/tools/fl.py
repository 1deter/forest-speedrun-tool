import sys; sys.argv=["x","none","spot"] if len(sys.argv)>1 else ["x","none"]
from hold import *
def ps(tag):
    print("  %-10s T %s"%(tag,(G.get(P,C+".T") or "-")[:6]))
    for k in("x","y","own"):
        R_(Z+"Flames %s/fl.txt %.1f %.1f 4"%(f.as_posix(),pl[k][0],pl[k][1])); print("     ",k,"; ".join((f/"fl.txt").read_text().split("\n"))[:230])
dll()
R_("set static:Cheats NoEnemies true"); ps("no replay"); watch(); R_(*to(2)); R_("wait 3"); ps("x lit"); R_(*to(12)); R_("wait 2"); ps("x broken"); R_(*to(19)); R_("wait 5"); ps("y lit"); R_(*to(60)); R_("wait 5"); ps("y late"); R_("shot fl_a")
esc(); time.sleep(1); ps("after"); shots(f,["fl_a"])
