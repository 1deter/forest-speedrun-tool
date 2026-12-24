import sys; sys.argv=["x"]
from fw import *
import z as Zz
CL="OverlayPlugin._host._modules[commandline]"; X=lambda s:'call %s %s.Execute "%s" true'%(P,CL,s); K="667.7,-691.5"
if not on_(): R_(X("do watch comparison run"),"wait 2")
for n,c in (("sw1","last"),("sw2","best")):
    R_(*to(14,"false"),"wait 1.2",F+"BRec %s/uk_%s.txt 0.05"%(OUT.as_posix(),n),"wait .3",X("compare "+c),"wait 5.5","shot uk_"+n,F+"Stop"); o=[]; i=-1; v=""
    for l in open(OUT/("uk_%s.txt"%n)):
        p=l.strip().split("|")
        if l[0]=="@": i+=1; v=l.split("EditorOnly")[-1].strip(); t_=float(l.split()[1])
        elif p[0]==K: o.append((i*.05,t_,p[1][0]+p[2][0],round(float(p[3])*float(p[4]),2),v))
    pick=[o[0]]
    for q_ in o[1:]:
        if q_[0]-pick[-1][0]>.38 or q_[2]!=pick[-1][2]: pick.append(q_)
    print(n,G.get(P,C+".Duration")," ".join("%.1f(T%.1f):%s:%s"%x[:4] for x in pick),pick[0][4],pick[-1][4])
shots(OUT,["uk_sw1","uk_sw2"]); Zz.esc("wait .5"); R_(X("compare best"))
