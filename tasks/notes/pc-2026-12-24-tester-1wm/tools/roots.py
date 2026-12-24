import sys; A_=sys.argv[1:]; sys.argv=["x","C:/","0,0,0"]
import ins,collections
from pathlib import Path
f=Path(ins.R+"/tests/e2e/reports/t2/"+A_[0])
for d in A_[1:]:
    L={}
    for w in ("run","rep"):
        l=ins.ab.things((f/("%s.%s.txt"%(d,w))).read_text(encoding="utf-8")); L[w]=l; print(d,w,collections.Counter(t.root[:44] for t in l).most_common(8))
    for r in sorted({t.root for t in L["run"]}): 
        a=collections.Counter((t.mesh,)+tuple(round(v) for v in t.p) for t in L["run"] if t.root==r); b=collections.Counter((t.mesh,)+tuple(round(v) for v in t.p) for t in L["rep"]); m=a-b
        if m: print("  gone of",r[:40],sum(m.values()),"y",sorted({k[2] for k in m}),list(m)[:3])
