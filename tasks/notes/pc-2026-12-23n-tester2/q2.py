"""the run that breaks the loaded ones"""
from s18 import *
ab.SPOT=open("spot.txt").read().strip(); f=Path(open("lastq.txt").read()); pos,c,s0,e0=json.loads((f/"pos.json").read_text())
class S: pass
S.f=f; S.T=T=ab.Test(t,f,A); S.M=T.run_module; T.centre,T.start,T.end=map(tuple,(c,s0,e0))
G.run("call %s %s._timer.SelectComparison Best"%(P,S.M)); R=Rec(S,None); R.begin()
for a,(x,z,w) in pos.items():
    r=max(8,w/2+4); R.do(probe("Stand",x,z+w/2+3.5,180),"wait .8")
    fi=sorted(near("Fire2",x,z,w/2+2),key=lambda q:abs(q[1][0]-x)+abs(q[1][2]-z))
    if a in("fire","pit"): print(a,"lit after the load:",G.run("get %s Fire2.Lit"%fi[0][0],errors_ok=True)[0].lines); R.do("call %s Fire2.Action_LightFire"%fi[0][0],"wait 3")
    R.look(a+"_before",x,z,r); b=collapse(R,x,z,w/2+2); print(a,b); fast(R,a,x,z,r,b)
R.do("wait 3"); R.do("wait 1")
print("  recorder:",said(R.do(SPENT)[0])); m=t.log.mark(); R.do("tp %.2f %.2f %.2f 0"%T.end,"wait 0.5"); print("finished",t.log.wait(r"finished in (\S+)",m,20,"finish").group(1))
shots(f,["run_"+a[0] for a in R.at if a[5]]); (f/"at.json").write_text(json.dumps(R.at))
