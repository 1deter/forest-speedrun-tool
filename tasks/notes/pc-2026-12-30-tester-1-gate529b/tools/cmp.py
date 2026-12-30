import sys,glob,collections
R=sys.argv[1]
def load(n):
    d=collections.defaultdict(collections.Counter)
    for l in open(R+"/"+n+".txt",encoding="utf-8"):
        f=l.rstrip("\n").split("|")
        if len(f)<17 or "Built" not in f[-1] and "built" not in f[-1]: continue
        n_=[float(x) for x in f[4:14]]; q=n_[3:7]
        s=1 if next((x for x in q if abs(x)>.01),1)>0 else -1
        d[f[-1]][tuple(round(x,1) for x in n_[:3])+tuple(round(x*s,1) for x in q)+tuple(round(x,1) for x in n_[7:])]+=1
    return d
for k in "Floor Roof Foundation Stairs Dock WallEx RaftEx Coaster".split():
    a=load("k0-"+k); print("==",k,{r:sum(c.values()) for r,c in a.items()})
    for t in ("restart3","watch2","full","slot"):
        b=load(t+"-"+k); o={}
        for r in set(a)|set(b):
            x=a[r]-b[r]; y=b[r]-a[r]
            if x or y: o[r]=(sum(x.values()),sum(y.values()))
        print("  ",t,o or "same")
