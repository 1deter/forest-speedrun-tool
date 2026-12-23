import sys,json; from pathlib import Path
A=list(sys.argv); import why; ab=why.ab; sys.argv=A
D=Path(sys.argv[1]); tag=sys.argv[2]
skip=("Pooling","char","tortoise","Nature","squirrel","rabbit","Terrain","bird")
at={a[0]:a for a in json.loads((D/"at.json").read_text())}
for n in at:
    if len(sys.argv)>3 and not any(n.startswith(p) for p in sys.argv[3:]): continue
    f=D/("%s.%s.txt"%(n,tag))
    if not f.exists(): continue
    a,b=[ab.things((D/("%s.%s.txt"%(n,w))).read_text(encoding="utf-8")) for w in("run",tag)]
    ds=[d for d in ab.differences(a,b) if not d[1].root.startswith(skip) and "RedBush" not in d[1].mesh]
    print(n,"t",at[n][4],"building parts differing:",len(ds))
    for what,t,d in ds[:7]: print("     ",what,t.sort,t.mesh[:36],t.mats[:30],"@",[round(v,2) for v in t.p],t.root[:44],str(d)[:90])
