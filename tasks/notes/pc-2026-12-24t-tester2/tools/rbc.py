"""compare recorder files: per plant dark(t), per flame first/last and particles"""
import re,sys
def rd(f):
    D={};F={};T=[]
    for l in open("C:/ForestCopies/t70/out/"+f):
        a=l.split(); t=float(a[1]); T.append(t)
        for w in a[2:]:
            if w[0]=="D": k,v=w[1:].split("="); D.setdefault(k,[]).append((t,float(v)))
            elif w[0]=="F" and ("ire" in w or "moke" in w or "Overlay" in w):
                n,p,c=w[1:].split("|"); q=tuple(round(float(x)*2)/2 for x in p.split(",")); F.setdefault((("S" if "moke" in n else "F"),p),[]).append((t,int(c),n))
    return D,F,T
def near(d,k): 
    a=[float(x) for x in k.split(",")]
    return [q for q in d if max(abs(float(x)-y) for x,y in zip(q.split(","),a))<.45]
def iv(v,t):
    b=min(v,key=lambda q:abs(q[0]-t)); return b[1] if abs(b[0]-t)<.25 else None
for i in sys.argv[1:]:
    a,b=rd("rb_run%s.txt"%i),rd("rb_rep%s.txt"%i); print("== part",i,"samples",len(a[2]),len(b[2]))
    for k,v in a[0].items():
        n=near(b[0],k); w=b[0][n[0]] if n else []
        print(" dark",k,"run %.1f-%.1f max %.2f"%(v[0][0],v[-1][0],max(x[1] for x in v)),"| rep","%.1f-%.1f max %.2f worst off %.2f"%(w[0][0],w[-1][0],max(x[1] for x in w),max([abs(iv(w,t)-c) for t,c in v if iv(w,t) is not None] or [9])) if w else "NONE")
    for (y,k),v in sorted(a[1].items(),key=lambda q:q[1][0][0]):
        n=[q for q in near([x[1] for x in b[1] if x[0]==y],k)]; w=sorted(sum([b[1][(y,q)] for q in n],[]))
        print(" ",y,k,"run %.1f-%.1f peak %d"%(v[0][0],v[-1][0],max(x[1] for x in v)),"| rep","%.1f-%.1f peak %d %s"%(w[0][0],w[-1][0],max(x[1] for x in w),w[0][2]) if w else "NONE")
    for (y,k),w in b[1].items():
        if not near([x[1] for x in a[1] if x[0]==y],k): print("  ONLY REP",y,k,"%.1f-%.1f peak %d %s"%(w[0][0],w[-1][0],max(x[1] for x in w),w[0][2]))
