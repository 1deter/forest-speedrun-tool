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
