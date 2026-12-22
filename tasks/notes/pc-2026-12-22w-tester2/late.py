"""late.py <run> <live log> <copy log> <actor id>=<live id>=<copy T#> ...: where the lateness sits. keys = xp keys against the live path; path = P+V*t of the keys against it; copy = the played copy"""
import sys,bisect,math,collections
run,rec,play=sys.argv[1:4]
X=collections.defaultdict(list); S=[]
for l in open(run,encoding="utf-8-sig",errors="replace"):
    w=l.rstrip("\n").split("|")
    if w[0]=="xp": X[w[1]].append((float(w[2]),[float(x) for x in w[3:6]],[float(x) for x in w[6:9]]))
    if w[0]=="s": S.append((float(w[1]),[float(x) for x in w[2:5]]))
def rd(f):
    d=collections.defaultdict(list); F=[]
    for l in open(f):
        w=l.split()
        if w[0]=="#f": F.append((float(w[1]),float(w[2]),[float(x) for x in w[3:6]]))
        elif l[0]!="#": d[w[1]].append((float(w[0]),[float(x) for x in w[3:6]]))
    return d,F
L,F=rd(rec); P,_=rd(play)
dt=sorted(f[1] for f in F); print("frame ms median %.1f p95 %.1f max %.1f"%tuple(1000*dt[int(len(dt)*q)] for q in(.5,.95,.9999)))
def at(v,t):
    i=bisect.bisect(v,(t,[9e9]*3))
    if i==0 or i==len(v): return None
    a,b=v[i-1],v[i]
    if b[0]-a[0]>.3: return None
    f=(t-a[0])/((b[0]-a[0]) or 1); return [x+(y-x)*f for x,y in zip(a[1],b[1])]
def best(pts,live,what):
    r=[]
    for ms in range(-80,81,2):
        E=[math.dist(q,p) for t,p in pts for q in [at(live,t+ms/1000)] if q]
        if E: E.sort(); r.append((sum(E)/len(E),ms,E[len(E)//2],E[int(len(E)*.95)]))
    z=[x for x in r if x[1]==0][0]; m=min(r); print("  %-5s n %d best shift %+d ms: mean %.1f med %.1f p95 %.1f cm | at 0 ms mean %.1f p95 %.1f"%(what,len(pts),m[1],100*m[0],100*m[2],100*m[3],100*z[0],100*z[3]))
def fast(live,lim):
    o=[]
    for t,_ in live[::3]:
        a,b=at(live,t-.05),at(live,t+.05)
        if a and b and math.dist(a,b)/.1>lim: o.append(t)
    return o
for a in sys.argv[4:]:
    i,l,c=a.split("="); K=X[i]; live=L[l]; T=fast(live,3); print(a,"moving faster than 3 m/s: %.1f s"%(len(T)*3*dt[len(dt)//2]))
    if len(T)<20: print("  too little"); continue
    isf=lambda t:min(abs(t-x) for x in (T[max(bisect.bisect(T,t)-1,0)],T[min(bisect.bisect(T,t),len(T)-1)]))<.03
    best([(t,p) for t,p,v in K if isf(t)],live,"keys")
    TK=[k[0] for k in K]
    def pr(t):
        j=bisect.bisect(TK,t)-1
        if j<0: return None
        k=K[j]; return [p+v*(t-k[0]) for p,v in zip(k[1],k[2])]
    best([(t,pr(t)) for t in T if pr(t)],live,"path"); best([(t,p) for t,p in P[c] if isf(t)][::2],live,"copy")
