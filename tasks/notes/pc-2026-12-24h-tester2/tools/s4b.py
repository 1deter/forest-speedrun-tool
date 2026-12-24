import sys; MO=sys.argv[1]; sys.argv[1]="none"
from hold import *
SPN="#2027814"
def sp():
    q=[(b.lines or [b.error])[0].split("=",1)[-1].strip() for b in R_("get static:UnityEngine.Time time","get %s animalController.setSpawnDelay"%TS,"get %s animalController.addSpawnDelay"%TS,"get static:TheForest.Utils.Scene Clock.ElapsedGameTime","get %s animalController.FishSpawnBackCounter._array[0]"%SPN,"get %s animalController.FishSpawnBackCounter.Count"%SPN,"get %s animalController.totalFish"%SPN)]
    n=[float(re.findall(r"-?\d+\.?\d*(?:E-?\d+)?",x)[0]) if re.findall(r"-?\d+\.?\d*(?:E-?\d+)?",x) else -1 for x in q]; return "t %.2f turtle left %.2f add %.0f | clock %.5f fish back at %.5f left %.5f queue %.0f fish %.0f"%(n[0],n[1]-n[0],n[2],n[3],n[4],n[4]-n[3],n[5],n[6])
TS=[q for q in R_("find urtleSpawn max=5")[0].lines if "#" in q]; print(TS[:2]); TS=re.search(r"#-?\d+",TS[0]).group(0)
if G.get(P,M+"._timer.ReferenceAttempt") in (None,"null"): R_("tab close","select "+ID,"restart "+ID,"wait 1.5",timeout=60)
R_(*CH,"tab close","select "+ID,"call %s %s._timer.SelectComparison Best"%(P,M))
def w(secs):
    L=Tail(); print("before",sp()); watch(); assert on_(); R_(*to(5)); print("in it ",sp()); time.sleep(secs); print("in it ",sp()); esc(); time.sleep(1); print("after ",sp(),"on",on_()); logs_(L)
if MO=="hit":
    R_("tp 827.7 44 -370.8 0","wait 3"); print(sp()); l=[q for q in R_("find ish_ max=12")[0].lines if "ish_" in q]; print(l[:2]); h=re.search(r"#-?\d+",l[0]).group(0)
    R_("call %s Fish.Die"%h,"call %s animalController.addToSpawnDelay 120"%TS,"wait 1"); print("hit",sp()); R_("wait 2"); print(sp())
    R_("capture e2e-pond60","waitidle 30",timeout=40); w(int(sys.argv[2]))
if MO=="ql":
    R_("restore e2e-pond60","waitidle 40","wait .3",timeout=60); w(int(sys.argv[2]))
