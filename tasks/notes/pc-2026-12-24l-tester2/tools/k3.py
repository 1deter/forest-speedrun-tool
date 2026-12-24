"""k3.py <id> <T> <tag> <copy>: WATCH, paused at T, copies and live birds near"""
import sys; AV_=sys.argv[:]; sys.argv=["x"]
from k1 import *
WID,WT,TAG,CN=AV_[1],float(AV_[2]),AV_[3],AV_[4]
dll8(); L=Tail()
if not on_():
    R_("tab close","select "+WID,"restart "+WID,"wait 1","call %s %s._timer.SelectComparison Best"%(P,M),"set static:Cheats GodMode true","tp 640 95.1 -660 0","wait .8",timeout=60); watch()
R_(*to(WT,"true"),"wait .8","shot w_"+TAG); print(QT("cp_"+TAG,"Copies",CN)[:2600]); a=QT("lv_"+TAG,"Birds","all"); print(Q("Clock"))
for z in a.split("\n"):
    m=re.match(r"\d+ (\w+)\(Clone\)#\S+ on True at (\S+)",z)
    if m: print("live",m[1],m[2])
shots(Path("C:/ForestCopies/t64/b"),["w_"+TAG]); logs_(L)
