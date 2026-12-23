import importlib.util as u,sys,collections
from pathlib import Path
R=Path(sys.argv[1]); sys.path.insert(0,str(R/"scripts"))
s=u.spec_from_file_location("ab",str(R/"scripts/all-blueprints.py")); ab=u.module_from_spec(s); s.loader.exec_module(ab)
F=Path(sys.argv[2]); a,sa,b,sb=sys.argv[3:7]; kinds=sys.argv[7:]
rd=lambda n,w,st: ab.things((F/("%s.%s.%s.txt"%(n,w,st))).read_text(encoding="utf-8"))
for n in kinds:
    A,B=rd(n,a,sa),rd(n,b,sb)
    known=ab.differences(rd(n,a,"before"),rd(n,b,"before")) if a!=b else []
    print("==",n,a,sa,len(A),b,sb,len(B))
    c=collections.OrderedDict()
    for w,t,d in ab.news(known,ab.differences(A,B)):
        if w in("layer","shadow"): continue
        c.setdefault((w,t.sort,t.mesh[:40],t.root[:45],d[:60] if w!="moved" else "",str([round(x,2) for x in t.s])),[]).append((d,[round(x,1) for x in t.p]))
    for k,v in list(c.items())[:14]: print("  ",len(v),k,v[0])
