"""hop.py <live> <copy>: steps of each copy against its live one at the same run times. hop = the copy's place error changes by > 20 cm in one frame, or the copy steps back while the live one goes on"""
import sys,bisect,math,collections
def rd(f):
    d=collections.defaultdict(list)
    for l in open(f):
        if l[0]=="#": continue
        w=l.split(); d[w[1]].append((float(w[0]),w[2],[float(x) for x in w[3:6]]))
    return d
R,P=rd(sys.argv[1]),rd(sys.argv[2])
TT={k:[x[0] for x in v] for k,v in R.items()}
def at(k,t):
    v,T=R[k],TT[k]; i=bisect.bisect(T,t)
    if i==0 or i==len(v): return None
    a,b=v[i-1],v[i]
    if b[0]-a[0]>0.4: return None
    f=(t-a[0])/((b[0]-a[0]) or 1); return [x+(y-x)*f for x,y in zip(a[2],b[2])]
for k,v in sorted(P.items()):
    c=collections.Counter()
    for s in v[::20]:
        z=min(((math.dist(q,s[2]),r) for r in R if R[r][0][1]==s[1] for q in [at(r,s[0])] if q),default=None)
        if z: c[z[1]]+=1
    if not c: print(k,v[0][1],"no live match"); continue
    r=c.most_common(1)[0][0]; H=[];back=0;fast=0;mx=0;prev=None;E=[]
    for s in v:
        q=at(r,s[0])
        if not q: prev=None; continue
        e=[a-b for a,b in zip(s[2],q)]; E.append(math.hypot(*e))
        if prev and 0<s[0]-prev[0]<0.15:
            dt=s[0]-prev[0]; dl=[a-b for a,b in zip(q,prev[2])]; dc=[a-b for a,b in zip(s[2],prev[1])]; L=math.hypot(*dl); sp=L/dt
            if sp>2: fast+=1
            j=math.dist(e,prev[3]); mx=max(mx,j)
            if j>0.2: H.append((s[0],j,sp,dt))
            if sp>2 and sum(a*b for a,b in zip(dl,dc))<0 and math.hypot(*dc)>0.05: back+=1
        prev=(s[0],s[2],q,e)
    E.sort(); print(k,v[0][1],"live",r,"n",len(E),"at a run",fast,"| error m p99 %.2f max %.2f"%(E[int(len(E)*.99)],E[-1]),"| hops",len(H),"max %.2f m"%mx,"| steps back",back,"|"," ".join("%.2fs:%.2fm(%.0fm/s,%dms)"%(a,b_,c_,1000*d) for a,b_,c_,d in sorted(H,key=lambda h:-h[1])[:6]))
