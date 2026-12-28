exec(open("C:/ForestCopies/t96/rr.py").read())
N=sys.argv[1]; kinds=["armsy","male","male"]; speeds={}
def who(r):
    out=[]
    for l in run("type Animator 45 max=600")[0].lines:
        m=re.match(r"\s*(#-?\d+)\s+(\S+)",l)
        if m and "[inactive]" not in l and re.search(r"mutant|creep",l,re.I) and "ForestOverlay_Actor" not in l: out.append((m[1],l.strip()[:110]))
    return out
def called(r,out):
    F35.awake(r); run("set static:Cheats NoEnemies false","wait 1.5")
    for i,k in enumerate(kinds): F35.call(r,k,4+i); run("wait 1")
    F35.angry(r); print("near",who(r))
def beat(r,out):
    F35.angry(r); w=who(r)
    q=["get %s Animator.speed"%h for h,_ in w]
    if not q: return
    b=run(*(q*4))
    for i,x in enumerate(b):
        h,l=w[i%len(w)]; v=S.number(x)
        if v is not None: speeds.setdefault((h,l.split("/")[-1][:60]),[]).append((S.number(run(S.elapsed(r))[0]) if i==0 else None,round(v,3)))
acts=[(1.0,called,None)]+[(t,beat,None) for t in range(7,28,2)]+[(28,F35.followed("f1"),None),(31,F35.followed("f2"),None),(34,F35.followed("f3"),None),(37,("wait 0.5",),"end")]
m0=mark(); out=S.film(r,N,acts,state={"hands":True}); r.cheats(NoEnemies=True)
for k,v in speeds.items(): print(k,"speeds",sorted({a[1] for a in v}),"n",len(v))
print("recorded",S.recorded(out,"actors")); print("said",out["said"][:6]); json.dump(out,open("C:/ForestCopies/t96/r/%s-out.json"%N,"w"))
fs=sorted((RUNS/N).rglob("*")) if (RUNS/N).exists() else []; print([(p.name,p.stat().st_size) for p in fs])
for l in said(m0,"xception","[Error","[Warning"): print("LOG",l[:200])
