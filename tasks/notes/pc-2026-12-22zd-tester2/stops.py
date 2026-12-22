"""stops.py <out> <tag> [copy]: sudden stops of a live track (over 4 m/s in the 0.15 s before, under 1 m/s in the 0.15 s after): the copy's largest distance from the live one within 0.4 s after, and any step backwards"""
import sys,bisect,math,collections
D,tag=sys.argv[1:3]; ci=sys.argv[3] if len(sys.argv)>3 else "0"
def rd(f):
    d=collections.defaultdict(list)
    for l in open(f):
        if l[0]!="#": w=l.split(); d[w[1]].append((float(w[0]),w[2],[float(x) for x in w[3:6]]))
    return d
R,P=rd(D+"/%s_live.txt"%tag),rd(D+"/%s_copy%s.txt"%(tag,ci)); T={id(v):[x[0] for x in v] for d in (R,P) for v in d.values()}
def at(v,t):
    i=bisect.bisect(T[id(v)],t)
    if not 0<i<len(v) or v[i][0]-v[i-1][0]>.4: return None
    a,b=v[i-1],v[i]; f=(t-a[0])/((b[0]-a[0]) or 1); return [x+(y-x)*f for x,y in zip(a[2],b[2])]
for k,L in R.items():
    # the copy nearest over the whole track
    best=None
    for c,v in P.items():
        if v[0][1]!=L[0][1]: continue
        e=sorted(math.dist(q,s[2]) for s in L[::40] for q in [at(v,s[0])] if q)
        if len(e)>5 and (best is None or e[len(e)//2]<best[0]): best=(e[len(e)//2],c)
    if not best: continue
    v=P[best[1]]; out=[]; last=-1
    t=L[0][0]+.2
    while t<L[-1][0]-.5:
        a,b,c=at(L,t-.15),at(L,t),at(L,t+.15)
        if a and b and c and t-last>.5 and math.dist(a,b)/.15>4 and math.dist(b,c)/.15<1:
            es=[(math.dist(p,q),u) for u in [t+i*.01 for i in range(-5,41)] for p,q in [(at(v,u),at(L,u))] if p and q]
            if es: m=max(es); out.append("%.2fs %.1fm/s off %.2f"%(t,math.dist(a,b)/.15,m[0])); last=t
        t+=.01
    print(tag,best[1],L[0][1],"stops",len(out),"|"," ; ".join(out))
