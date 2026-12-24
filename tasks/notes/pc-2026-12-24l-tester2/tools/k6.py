from k4 import *
dll9(); L=Tail(); BC="static:TheForest.Utils.Scene SceneTracker.birdController"
def w(i):
    R_("tab close","select "+i,"restart "+i,"wait 1","call %s %s._timer.SelectComparison Best"%(P,M),"set static:Cheats GodMode true","tp 640 95.1 -660 0","wait .8",timeout=60); watch()
w("e2e-crow1"); n=[]
for k,T in enumerate((3,11,19)): R_(*to(T,"true"),"wait .5","shot jB_%d"%k); n.append("jB_%d"%k); print(T,near9("jB_%d"%k,5,"lb_")[:300])
R_("call %s %s.ToggleReplayCamera"%(P,M),"wait .8"); w("e2e-hitC3"); R_(*to(5.26,"true"),"wait .5","shot jB_3"); n.append("jB_3")
v=QT("lv","Birds","all"); c=[(m[1],m[2]) for m in re.finditer(r"\d+ lb_crow\(Clone\)(#-?\d+) on (\w+)",v)]; print(c); on=[a for a,b in c if b=="True"]
if on:
    for k,(x,y,z) in enumerate(((650.2,95.2,-691.6),(650.4,95.6,-691.4))): R_("set %s Transform.position %s,%s,%s"%(on[0],x,y,z),"wait .4","shot jB_%d"%(4+k)); n.append("jB_%d"%(4+k)); print(near9("jB_%d"%(4+k),5,"crow")[:900])
crops(n,"jB.jpg",3); logs_(L)
