"""T-2295: jumps within / out of and back into the bush, run e2e-bush3"""
import sys; sys.argv=["x"]
from fw import *
from three import rows
K="667.7,-691.5"; K1="658.1,-697.7"; L=Tail(); ID="e2e-bush3"; N=[]
import z as Zz
if on_(): Zz.esc("wait .5")
dll(); fdll(); R_("tab close","set static:Cheats GodMode true","set static:Cheats NoEnemies true","select "+ID,"restart "+ID,"waitidle 30","tp 640 95.1 -660 0","wait .5","call %s %s._timer.SelectComparison Best"%(P,M)); watch()
def rd(n):
    o=[]; t_=0; i=-1
    for l in open(OUT/("uk_%s.txt"%n)):
        p=l.strip().split("|")
        if l[0]=="@": t_=float(l.split()[1]); i+=1
        elif p[0]==K: o.append((i*.05,round(t_,2),p[1][0]+p[2][0],round(float(p[3])*float(p[4]),2),p[5]))
    return o
def case(n,pre,T,play="false",secs=5.6,post=()):
    R_(*pre); R_(F+"BRec %s/uk_%s.txt 0.05"%(OUT.as_posix(),n),*to(T,play),*post,"wait .6","shot uk_%s_a"%n); time.sleep(secs-.7); R_("shot uk_%s_b"%n,F+"Stop"); o=rd(n); N.extend(["uk_%s_a"%n,"uk_%s_b"%n])
    b=[x[3] for x in o]; j=max([abs(b[i+1]-b[i]) for i in range(len(b)-1) if o[i][0]>1.2] or [0])
    pick=[o[0]]
    for q_ in o[1:]:
        if q_[0]-pick[-1][0]>.38 or q_[2]!=pick[-1][2]: pick.append(q_)
    print("%-8s largest step after 1.2 s %.2f |"%(n,j)," ".join("%.1f:%s:%s"%(x[0],x[2],x[3]) for x in pick),flush=True)
play=lambda:["set %s %s.Paused false"%(P,C)]
case("far",to(3,"false")+["wait .5"],15.0)
case("same",["wait .1"],14.5)
case("outin",to(3,"false")+["wait 1.5"],14.5)
case("psame",to(14.5,"true")+["wait .5"],15.0,"true",5.6,["wait .5"]+play())
case("poutin",to(3,"true")+["wait 1"],14.5,"true",5.6,["wait .5"]+play())
drag=[x for i in range(24) for x in to(14.2+(i*7%24)*.18,"true")+["wait .06"]]
case("drag",drag,14.5)
print("done",on_()); shots(OUT,N); print([l for l in R_("spots bush3")[0].lines][:1]); rows("i8.jpg",[N[::2],N[1::2]],w=320)
for l in L():
    if "Bridge #" not in l and re.search("xception|not as expected|upright",l): print("LOG",l[:200])
