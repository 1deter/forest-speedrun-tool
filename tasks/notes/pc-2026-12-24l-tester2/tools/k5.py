"""k5.py <id> <s>: WATCH from 0.5 at 1x; live birds and copies every .2 s; then paused, live birds on or off?"""
import sys; AV_=sys.argv[:]; sys.argv=["x"]
from k4 import *
WID,SEC=AV_[1],float(AV_[2])
dll9(); L=Tail()
if not on_(): R_("select "+WID,"tp 640 95.1 -660 0","wait .5"); watch()
Q("Rec %s/rp_%s.txt 0.2"%(BD,WID)); R_(*to(.5,"false")); time.sleep(SEC); print(Q("Stop"),Q("Clock"))
r=[l for l in open(BD+"/rp_%s.txt"%WID)]; en=[l for l in r if l.startswith("  ")]; print("live lines",len(en),"renderer on",sum(" en vis" in l or " en unseen" in l for l in en),"off",sum(" OFF" in l for l in en),"seen",sum(" vis" in l for l in en)); print([l[:200] for l in en if " vis" in l][:2]); logs_(L)
