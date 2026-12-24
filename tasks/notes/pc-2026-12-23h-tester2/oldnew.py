"""oldnew.py <repo> <old folder>... -- <new folder>...: differences per kind, old against new, by group"""
import importlib.util as u,sys,collections
from pathlib import Path
R=Path(sys.argv[1]); sys.path.insert(0,str(R/"scripts"))
s=u.spec_from_file_location("ab",str(R/"scripts/all-blueprints.py")); ab=u.module_from_spec(s); s.loader.exec_module(ab)
i=sys.argv.index("--"); OLD=[Path(p) for p in sys.argv[2:i]]; NEW=[Path(p) for p in sys.argv[i+1:]]
NOISE=("girlMutant","mutant","SmirBroken","EnemyCreepy","lb_","tortoise","Bone_PickUp","Rock_Dynamic")
def m(t):
    x,y,z,w=t.q; r=[[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]]
    return [[r[i][j]*t.s[j] for j in range(3)] for i in range(3)]
def mirrored(d,rep):
    t=d[1]
    if d[0] not in("turned","size") or t.sort!="mesh": return False
    A=m(t); big=max(abs(v) for r in A for v in r) or 1
    return any(o.mesh==t.mesh and ab.e2e.dist(o.p,t.p)<.06 and max(abs(a-b) for ra,rb in zip(A,m(o)) for a,b in zip(ra,rb))<.05*big for o in rep)
def score(fs,n):
    for f in fs:
        L={}
        for p in f.glob(n+".*.*.txt"):
            _n,w,st,_=p.name.rsplit(".",3)
            if _n==n: L[w,st]=ab.things(p.read_text(encoding="utf-8"))
        if not all(("fresh",x) in L for x in ab.STAGES): continue
        out={}
        for w in("now","fresh"):
            if (w,"before") not in L: continue
            base=ab.differences(L["run","before"],L[w,"before"])
            early=ab.too_early(base,L["run","before"],[L["run",x] for x in ab.STAGES[1:]])
            known=[d for d in base if d not in early]; had={t.root for t in L["run","before"]}
            for st in ab.STAGES[1:]:
                c=collections.Counter()
                for d in ab.news(known,ab.differences(L["run",st],L[w,st])):
                    t=d[1]
                    if mirrored(d,L[w,st]): continue
                    if d[0] in("layer","shadow"): g="layer"
                    elif t.sort in("particles","light"): g="fx"
                    elif not t.root.startswith("ForestOverlay") and (t.root in had or t.root=="Pooling" or not t.mesh or t.root.startswith(NOISE) or "Bush" in t.mesh): g="world"
                    else: g=d[0]
                    c[g]+=1
                out[w,st]=c
        return out,f.name
    return None,None
names=sorted({p.name.split(".")[0] for f in NEW for p in f.glob("*.fresh.before.txt")})
vis=lambda c: sum(v for k,v in c.items() if k not in("layer","fx","world"))
worse=0; tot=[0,0]
for n in names:
    a,fa=score(OLD,n); b,fb=score(NEW,n)
    row=[]; w=False
    for k in b:
        y=vis(b[k]); x=vis(a[k]) if a and k in a else None
        if x is not None: tot[0]+=x; tot[1]+=y
        if x is None or y>x: w=True
        row.append("%s.%s %s>%d"%(k[0],k[1],x,y))
    worse+=w
    det={"%s.%s"%k:{q:v for q,v in b[k].items() if q not in("world",)} for k in b if vis(b[k])} if (w or "-v" in sys.argv) else ""
    print("WORSE" if w else "     ",n," ".join(row),det)
print("kinds",len(names),"worse",worse,"visible differences old/new",tot)
