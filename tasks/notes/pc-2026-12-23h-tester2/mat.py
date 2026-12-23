"""turned / size differences whose real 3x3 (turn x size) is the same are no differences"""
import importlib.util as u,sys,collections
from pathlib import Path
R=Path(sys.argv[1]); sys.path.insert(0,str(R/"scripts"))
s=u.spec_from_file_location("ab",str(R/"scripts/all-blueprints.py")); ab=u.module_from_spec(s); s.loader.exec_module(ab)
def m(t):
    x,y,z,w=t.q; r=[[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]]
    return [[r[i][j]*t.s[j] for j in range(3)] for i in range(3)]
same=other=0; bad=collections.Counter()
for F in map(Path,sys.argv[2:]):
  for p in sorted(F.glob("*.fresh.*.txt")):
    n,_,st,_=p.name.rsplit(".",3); run=ab.things((F/f"{n}.run.{st}.txt").read_text(encoding="utf-8")); rep=ab.things(p.read_text(encoding="utf-8"))
    for w,t,d in ab.differences(run,rep):
        if w not in("turned","size") or t.sort!="mesh" : continue
        c=[o for o in rep if o.mesh==t.mesh and e(o,t)<.06] if 0 else [o for o in rep if o.mesh==t.mesh and ab.e2e.dist(o.p,t.p)<.06]
        A=m(t); big=max(abs(v) for r in A for v in r) or 1
        if any(max(abs(a-b) for ra,rb in zip(A,m(o)) for a,b in zip(ra,rb))<.05*big for o in c): same+=1
        else: other+=1; bad[(n,st,w,t.mesh[:25],t.root[:25],d)]+=1
print("really the same:",same,"really other:",other); [print(v,k) for k,v in bad.most_common(60)]
