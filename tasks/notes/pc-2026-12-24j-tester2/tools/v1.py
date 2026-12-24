import sys; sys.argv=["x"]
from fw import *
from three import rows
K="667.7,-691.5"; K1="658.1,-697.7"; ID="e2e-bush3"; L=Tail(); S="661.3 95.1 -691.5 90"
def br(n):
    R_(F+"BRec %s/%s.txt 9"%(OUT.as_posix(),n),"wait .1",F+"Stop"); o=[]
    for l in open(OUT/(n+".txt")):
        p=l.strip().split("|")
        if l[0]=="@": o.append(l.split(" ",2)[2].strip()[:70])
        elif p[0] in(K,K1): o.append("%s in %s bend %.2f"%(p[0],p[1][0]+p[2][0],float(p[3])*float(p[4])))
    return o
def cnt(): return len([1 for l in R_("type BushDamage 200")[0].lines if "#" in l])
R_("set static:Cheats NoEnemies true","set static:Cheats GodMode true","set static:TheForest.Utils.Scene Atmosphere.TimeOfDay 20","tab close","select "+ID,"tp "+S,"wait 1.5","shot v1_before"); print("before",br("v1b"),"bushes",cnt())
R_("restart "+ID,"wait 1","call %s %s._timer.SelectComparison Best"%(P,M),"tp 640 95.1 -660 0","wait 1",timeout=60); watch()
if not on_(): sys.exit("no replay")
R_(*to(18,"false"),"wait 1.2","shot v1_in"); print("in it",br("v1i"),"replay",on_())
how=os.environ.get("HOW","toggle")
if how=="toggle": R_("call %s %s.ToggleReplayCamera"%(P,M))
else: R_("restart "+ID,timeout=60)
time.sleep(1); print("after",how,"replay",on_(),br("v1a")); R_("tp "+S,"wait 1","shot v1_a1","wait 5","shot v1_a6"); print("close",br("v1c"),"bushes",cnt(),G.pos()); n=["v1_before","v1_in","v1_a1","v1_a6"]; shots(OUT,n); rows("v1.jpg",[n[:2],n[2:]],960); logs_(L)
