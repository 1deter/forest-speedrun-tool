"""Quick load during the replay while the runner stands in the bush, twice: savestate taken at 640,-660"""
import sys; sys.argv=["x"]
from fw import *
from three import rows
from v1h import br,cnt
ID="e2e-bush3"; L=Tail(); S="661.3 95.1 -691.5 90"; NM="e2e-t62-ql"
R_("tab close","select "+ID,"restart "+ID,"wait 1","call %s %s._timer.SelectComparison Best"%(P,M),"set static:TheForest.Utils.Scene Atmosphere.TimeOfDay 20","tp 640 95.1 -660 0","wait 1","capture "+NM,"waitidle 30","wait 1",timeout=90); c0=cnt()
watch(); R_(*to(18,"false"),"wait 1.2"); print("in it",br("q1"),"replay",on_())
R_("restore "+NM,"waitidle 40",timeout=80); time.sleep(1); print("after quick load, replay",on_(),br("q2"),"at",G.pos()); R_("tp "+S,"wait 5","shot v2_ql"); print("close",br("q3"),"bushes",c0,cnt()); shots(OUT,["v2_ql"])
for l in L():
    l=l.split("]",1)[-1].strip()
    if "Bridge #" not in l and re.search("xception|avestate|bush|Replay",l): print("  LOG",l[:200])
