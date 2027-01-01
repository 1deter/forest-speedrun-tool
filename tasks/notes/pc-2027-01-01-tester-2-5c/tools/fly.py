# fly.py <folder> <name>: every mesh of run and replay lists of a break, by mesh name: counts and how far apart the nearest twins lie
import sys,re,math,glob,os
d,n=sys.argv[1:3]
def rd(p):
    o=[]
    for l in open(p,encoding="utf-8"):
        f=l.rstrip("\n").split("|")
        if f[0]=="mesh" and len(f)>8: o.append((f[1],int(f[2]),tuple(float(v) for v in f[4:7]),f[-1]))
    return o
first=set((m,v) for m,v,p,r in rd(f"{d}/run-{n}-000.txt") if "Raft" in r)
for i in range(0,32,3):
    a,b=[[x for x in rd(f"{d}/{k}-{n}-{i:03d}.txt") if (x[0],x[1]) in first] for k in ("run","replay")]
    far=[]; c=list(b)
    for m,v,p,_ in a:
        t=[x for x in c if x[:2]==(m,v)]
        if t: q=min(t,key=lambda x:math.dist(x[2],p)); far.append(math.dist(q[2],p)); c.remove(q)
    print(i,"run",len(a),"replay",len(b),"worst twin m",round(max(far),2) if far else None,"replay only",len(c),sorted({x[3][:30] for x in a})[:3],sorted({x[3][:30] for x in b})[:3])
