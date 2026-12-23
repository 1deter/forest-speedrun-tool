"""causes.py <report folder> [who]: the differences of scripts/all-blueprints.py grouped by cause (default: fresh)"""
import collections,importlib.util as u,sys
from pathlib import Path
R=Path(__file__).resolve().parents[3]; sys.path.insert(0,str(R/"scripts"))
s=u.spec_from_file_location("ab",str(R/"scripts/all-blueprints.py")); ab=u.module_from_spec(s); s.loader.exec_module(ab)
F=Path(sys.argv[1]); who=sys.argv[2] if len(sys.argv)>2 else "fresh"
def th(n,w,st):
    p=F/("%s.%s.%s.txt"%(n,w,st)); return ab.things(p.read_text(encoding="utf-8")) if p.exists() else None
OUT=collections.defaultdict(lambda: collections.defaultdict(collections.Counter))
near=lambda a,b,r=.06: sum((x-y)**2 for x,y in zip(a,b))<r*r
kinds=sorted({p.name.split(".")[0] for p in F.glob("*.%s.before.txt"%who)})
for n in kinds:
    base=th(n,"run","before"); known=ab.differences(base,th(n,who,"before")); had={t.root for t in base}
    for st in ab.STAGES[1:]:
        a,b=th(n,"run",st),th(n,who,st)
        if a is None or b is None: continue
        ds=ab.news(known,ab.differences(a,b)); g="blueprint" if st=="blueprint" else "built" if st=="built" else "used"
        lost=[d[1] for d in ds if d[0]=="missing"]; over=[d[1] for d in ds if d[0]=="too much"]
        for what,t,_d in ds:
            ours=t.root.startswith("ForestOverlay")
            if what in("layer","shadow"): c="z layer or shadow alone"
            elif t.sort in("particles","light"): c="particles and lights "+what
            elif not ours and (t.root in had or t.root=="Pooling" or "char" in t.mesh or "Bush" in t.mesh or not t.mesh): c="z world round it (rocks, bushes, animals)"
            elif t.root=="ForestOverlay_StandIn" and what=="too much" and len([o for o in over if o.root==t.root])>150: c="A a heap of another building's parts"
            elif what=="missing" and any(near(t.p,o.p) for o in over) or what=="too much" and any(near(t.p,o.p) for o in lost): c="B another mesh at the same place (log variant or detail level)"
            elif what=="too much" and "LOD" in t.mesh: c="C the coarse detail level drawn as well"
            elif what=="material": c="D material"
            else: c="E "+what
            OUT[c][g][n]=max(OUT[c][g][n],0)+1
        if st=="after": pass
for c in sorted(OUT):
    print("##",c)
    for g in("blueprint","built","used"):
        k=OUT[c][g]
        if k: print("  %s: %d kinds: %s"%(g,len(k),", ".join("%s %d"%x for x in k.most_common(9 if len(sys.argv)<4 else 200))))
