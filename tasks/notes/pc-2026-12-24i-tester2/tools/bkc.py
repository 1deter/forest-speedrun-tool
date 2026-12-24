import sys; sys.argv=["x"]
from fw import *
from three import rows
K="667.7,-691.5"; L=Tail()
R_("tp 640 95.1 -660 0"); 
if not on_(): watch()
def case(n,pre,T,shot,secs=4.5):
    R_(*pre); R_(F+"BRec %s/uk_%s.txt 0.05"%(OUT.as_posix(),n),*to(T,"false"),"wait .6","shot uk_%s_a"%n); time.sleep(secs-.9); R_("shot uk_%s_b"%n,F+"Stop"); o=[]; T0=None
    t_=0
    for l in open(OUT/("uk_%s.txt"%n)):
        p=l.strip().split("|")
        if l[0]=="@": t_=float(l.split()[1]); v=l.split(" ",2)[2].split("EditorOnly")[-1].strip()
        elif p[0]==K: o.append((round(t_,2),p[1][0]+p[2][0],round(float(p[3])*float(p[4]),2),v[:9]))
    pick=[o[0]]
    for q_ in o[1:]:
        if q_[0]-pick[-1][0]>.35 or q_[1]!=pick[-1][1] or q_[0]<pick[-1][0]: pick.append(q_)
    print(n," ".join("%s:%s:%s"%x[:3] for x in pick)); shots(OUT,["uk_%s_a"%n,"uk_%s_b"%n])
