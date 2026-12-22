"""cmp.py <rec> <play>: each played copy against the nearest live track of its kind at the same run time"""
import sys,collections,bisect,math
def rd(f):
    d=collections.defaultdict(list); notes=[]
    for l in open(f):
        if l[0]=="#": notes.append(l.strip()); continue
        w=l.split(); d[w[1]].append((float(w[0]),w[2],[float(x) for x in w[3:10]],int(w[10])))
    return d,notes
R,_=rd(sys.argv[1]); P,n=rd(sys.argv[2]); print(n[:5])
for k,v in R.items(): print("live",k,v[0][1],"%.1f-%.1f s"%(v[0][0],v[-1][0]),"moved %.0f m"%sum(math.dist(a[2][:3],b[2][:3]) for a,b in zip(v,v[1:])))
def at(v,t):
    T=[x[0] for x in v]; i=bisect.bisect(T,t)
    if i==0 or i==len(v): return None
    a,b=v[i-1],v[i]; 
    if b[0]-a[0]>0.4: return None
    f=(t-a[0])/((b[0]-a[0]) or 1); dy=(b[2][3]-a[2][3]+180)%360-180
    return [x+(y-x)*f for x,y in zip(a[2],b[2])][:3]+[a[2][3]+dy*f]+[x+(y-x)*f for x,y in zip(a[2][4:],b[2][4:])],a[3],b[3]
for k,v in sorted(P.items()):
    c=collections.Counter()
    for s in v[::20]:
        best=min(((math.dist(q[0][:3],s[2][:3]),r) for r,rv in R.items() if rv[0][1]==s[1] for q in [at(rv,s[0])] if q),default=None)
        if best: c[best[1]]+=1
    if not c: print(k,v[0][1],"NO live match",v[0][0],v[-1][0]); continue
    r=c.most_common(1)[0][0]; E=[];H=[];Y=[];st=0;m=0
    for s in v:
        q=at(R[r],s[0])
        if not q: continue
        m+=1; E.append(math.dist(q[0][:3],s[2][:3])); H.append(math.dist(q[0][4:],s[2][4:])); Y.append(abs((q[0][3]-s[2][3]+180)%360-180)); st+=s[3] in q[1:]
    E.sort();H.sort();Y.sort(); p=lambda L,f:L[min(int(len(L)*f),len(L)-1)]
    print(k,v[0][1],"= live",r,"%.1f-%.1f s n %d"%(v[0][0],v[-1][0],m),"pos cm med %.1f p99 %.1f max %.1f"%(100*p(E,.5),100*p(E,.99),100*E[-1]),"| hand cm med %.1f p95 %.1f max %.1f"%(100*p(H,.5),100*p(H,.95),100*H[-1]),"| yaw med %.1f p99 %.1f"%(p(Y,.5),p(Y,.99)),"| same state %d%%"%(100*st/m))
