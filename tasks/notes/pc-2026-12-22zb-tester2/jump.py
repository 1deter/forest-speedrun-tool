"""jump.py <out dir> <tag> [copy 0|1]: what an eye would see: over every 33 ms of a copy, its step against the live one's mean speed round that time (over 0.23 s). A jump = the step is off by over 0.2 m; near ones are one event. Also the error's change over 50 ms"""
import sys,bisect,math,collections
D,tag=sys.argv[1:3]; ci=sys.argv[3] if len(sys.argv)>3 else "0"
def rd(f):
    d=collections.defaultdict(list)
    for l in open(f):
        if l[0]!="#": w=l.split(); d[w[1]].append((float(w[0]),w[2],[float(x) for x in w[3:6]]))
    return d
R,P=rd(D+"/%s_live.txt"%tag),rd(D+"/%s_copy%s.txt"%(tag,ci)); fr=[(float(l.split()[1]),float(l.split()[2])*1000) for l in open(D+"/%s_live.txt"%tag) if l[:2]=="#f"]
T={id(v):[x[0] for x in v] for d in (R,P) for v in d.values()}
def at(v,t,gap=.4):
    i=bisect.bisect(T[id(v)],t)
    if not 0<i<len(v) or v[i][0]-v[i-1][0]>gap: return None
    a,b=v[i-1],v[i]; f=(t-a[0])/((b[0]-a[0]) or 1); return [x+(y-x)*f for x,y in zip(a[2],b[2])]
for k,v in sorted(P.items(),key=lambda x:int(x[0][1:])):
    c=collections.Counter()
    for s in v[::20]:
        z=min(((math.dist(q,s[2]),r) for r in R if R[r][0][1]==s[1] for q in [at(R[r],s[0])] if q),default=None)
        if z: c[z[1]]+=1
    if not c: continue
    L=R[c.most_common(1)[0][0]]; J=[];E=[];C=[];run=0
    for s in v:
        t=s[0]; p=at(v,t-.033); a,b=at(L,t-.133),at(L,t+.1); q,q0,p0=at(L,t),at(L,t-.05),at(v,t-.05)
        if not(p and a and b and q and q0 and p0): continue
        sp=math.dist(a,b)/.233; run+=sp>2; l0=at(L,t-.033); x=abs(math.dist(p,s[2])-sp*.033); lx=abs(math.dist(l0,q)-sp*.033) if l0 else 0; e=math.dist(q,s[2]); E.append(e)
        c5=math.dist([m-n for m,n in zip(s[2],q)],[m-n for m,n in zip(p0,q0)]); C.append(c5)
        if x>.2:
            fm=max([d for f,d in fr if t-.15<f<=t+.02],default=0)
            if J and t-J[-1][0]<.15: J[-1][0]=t; J[-1][1]=max(J[-1][1],x); J[-1][4]=max(J[-1][4],lx); J[-1][3]=max(J[-1][3],fm)
            else: J.append([t,x,sp,fm,lx])
    if not E: continue
    E.sort(); C.sort(); print(tag,k,v[0][1],"runs %d%%"%(100*run/len(E)),"| apart m median %.2f p99 %.2f max %.2f"%(E[len(E)//2],E[int(len(E)*.99)],E[-1]),"| error change in 50 ms p99 %.2f max %.2f"%(C[int(len(C)*.99)],C[-1]),"| jumps",len(J)," ".join("%.2fs:%.2fm(%.0fm/s,frame %.0fms,live itself %.2f)"%tuple(j) for j in sorted(J,key=lambda j:-j[1])[:int(sys.argv[4]) if len(sys.argv)>4 else 4]))
