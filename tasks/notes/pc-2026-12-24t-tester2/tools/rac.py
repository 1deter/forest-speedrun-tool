"""flames run against replay: rac.py <run> <rep> <json>: sum of particles per creature window"""
import sys,json,re
def rd(f):
    o=[];t=None
    for l in open("C:/ForestCopies/t70/out/"+f):
        if l[0]=="@": t=float(l.split()[1]); o.append((t,[]))
        elif l.count("|")>5:
            a=l.split("|"); o[-1][1].append((a[0].split("(")[0],tuple(map(float,a[2][1:-1].split(","))),float(a[3][1:-1].split(",")[0]),int(a[5])))
    return o
a,b=rd(sys.argv[1]),rd(sys.argv[2]); ev=json.load(open("C:/ForestCopies/t70/out/"+sys.argv[3]))[1]; print(ev)
def at(o,t): 
    r=min(o,key=lambda x:abs(x[0]-t)); return r[1] if abs(r[0]-t)<.2 else None
f=lambda r:"-" if r is None else "%2d/%3d"%(sum(x[3]>0 for x in r),sum(x[3] for x in r))
T=0; e=max(x[0] for x in a)
while T<e: print("%5.1f run %7s rep %7s"%(T,f(at(a,T)),f(at(b,T))),end="  |" if int(T*2)%3 else "\n"); T+=.5
def spans(o):
    s=[];on=None
    for t,r in o:
        k=sum(x[3] for x in r)>0
        if k and on is None: on=t
        if not k and on is not None: s.append((on,t)); on=None
    if on: s.append((on,o[-1][0]))
    return s
print("\nlit spans run",spans(a),"\nlit spans rep",spans(b)); print("sizes",sorted({(x[0],round(x[2],2)) for _,r in a for x in r}),sorted({(x[0],round(x[2],2)) for _,r in b for x in r}))
