"""T-2295: another run under Compare to while standing in the bush; ESC then WATCH again within 5 s"""
import sys; sys.argv=["x"]
from fw import *
import z as Zz
K="667.7,-691.5"; L=Tail(); ID="e2e-bush3"
if on_(): Zz.esc("wait .5")
dll(); fdll(); R_("tab close","set static:Cheats GodMode true","set static:Cheats NoEnemies true","select "+ID,"restart "+ID,"waitidle 30","tp 640 95.1 -660 0","wait .5",Zz and "call %s %s._timer.SelectComparison Best"%(P,M)); watch()
CL="OverlayPlugin._host._modules[commandline]"; cmd=lambda s:'call %s %s.Execute "%s" true'%(P,CL,s)
def case(n,lines,secs=5.6):
    print(n,"dur",G.get(P,C+".Duration")); R_(F+"BRec %s/uk_%s.txt 0.05"%(OUT.as_posix(),n),*lines); time.sleep(secs); R_("shot uk_"+n,F+"Stop"); o=[]; i=-1; t_=0
    for l in open(OUT/("uk_%s.txt"%n)):
        p=l.strip().split("|")
        if l[0]=="@": i+=1; t_=float(l.split()[1])
        elif p[0]==K: o.append((i*.05,t_,p[1][0]+p[2][0],round(float(p[3])*float(p[4]),2)))
    pick=[o[0]]
    for q_ in o[1:]:
        if q_[0]-pick[-1][0]>.38 or q_[2]!=pick[-1][2]: pick.append(q_)
    print("  "," ".join("%.1f(T%.1f):%s:%s"%x for x in pick),"dur after",G.get(P,C+".Duration"),flush=True)
R_(*to(14.5,"false"),"wait 1.5"); case("cmp1",[cmd("compare last")]); print([b.lines for b in R_(cmd("compare best"),"wait .5")][:1])

shots(OUT,["uk_cmp1","uk_escw"]); Zz.esc("wait .5"); print("on",on_())
for l in L():
    if "Bridge #" not in l and re.search("xception|not as expected|upright",l): print("LOG",l[:200])
