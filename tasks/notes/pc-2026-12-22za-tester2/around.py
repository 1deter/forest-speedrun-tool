"""around.py <live> <copy> <Tn> <liveid> <t> [w]: both horizontal speeds and places along the live heading, every ~30 ms round t"""
import sys,math,bisect
l,c,T,I,t=sys.argv[1:6]; t=float(t); w=float(sys.argv[6]) if len(sys.argv)>6 else .16
def rd(f,k): return [(float(x[0]),*map(float,x[3:6])) for x in (q.split() for q in open(f) if q[0]!="#") if x[1]==k and abs(float(x[0])-t)<w+.1]
L,C=rd(l,I),rd(c,T)
def at(v,s):
    i=bisect.bisect([x[0] for x in v],s)
    if not 0<i<len(v): return None
    a,b=v[i-1],v[i]; f=(s-a[0])/((b[0]-a[0]) or 1); return [p+(q-p)*f for p,q in zip(a[1:],b[1:])]
print("t   live-step cm | copy-step cm | apart cm   (30 ms steps)")
s=t-w; p=q=None; o=[]
while s<=t+w:
    a,b=at(L,s),at(C,s)
    if a and b: o.append("%.2f:%s|%s|%.0f"%(s,"-" if not p else "%.0f"%(100*math.dist(a,p)),"-" if not q else "%.0f"%(100*math.dist(b,q)),100*math.dist(a,b)))
    p,q=a,b; s+=.03
print("  ".join(o))
