"""T-2311 step 5: paused jumps into the flames of e2e-burnF, counts against playing"""
import sys; sys.path.insert(0,"C:/ForestCopies/t70/tools"); sys.argv=["fa","x"]
from fa import *; import z as Z
OU="C:/ForestCopies/t70/out/"; Q=[]
def rd(f):
    o=[]
    for l in open(OU+f):
        if l[0]=="@": o.append((float(l.split()[1]),{})); continue
        a=l.strip().split("|")
        if len(a)>6: o[-1][1][a[0]]=int(a[5])
    return [(t_,sorted((v for v in d.values() if v>0),reverse=True)) for t_,d in o]
ref=rd("ff_rep2.txt"); near_=lambda o,T:min(o,key=lambda x:abs(x[0]-T))
if not Z.on(): R_("select e2e-burnF","restart e2e-burnF","waitidle 30",timeout=60); Z.cmpbest(); Z.watch()
R_("set %s %s._camView FirstPerson"%(P,M)); L=Tail()
for n,T,far in (("alive",13.0,2),("alive-1s",18.7,2),("alive-.5s",19.2,18),("body",25.0,3),("body-1s",26.7,3),("body-1s-near",26.7,26.2),("creepy-1s",57.4,30)):
    Z.seek(far); Z.play(True); time.sleep(.5); Z.seek(T); time.sleep(.5); R_(F+"Rec %sj5_%s.txt 0.1"%(OU,n),"wait .4","shot j5_"+n,"set %s %s.Paused false"%(P,C),"wait 2.6",F+"Stop"); o=rd("j5_%s.txt"%n); Q.append("j5_"+n)
    print("%-13s T %.2f from %s | paused %s | playing run-through there %s"%(n,o[0][0],far,o[2][1],near_(ref,T)[1])); print("     on:"," ".join("%.1f:%s/%s"%(t_,sum(v),sum(near_(ref,t_)[1])) for t_,v in o[4::3]),flush=True)
shots(OUT,Q); from three import rows; rows("j5.jpg",[Q[:4],Q[4:]])
Z.esc("wait 1"); print("after ESC, flames lit:",[l[:80] for l in q("Flames").splitlines() if l.count("|")>5 and int(l.split("|")[5])>0]); logs2(L)
