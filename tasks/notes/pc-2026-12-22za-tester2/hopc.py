"""hopc.py <tag>: hop.py's hops sorted by what the live game did: slow frame (> 15 ms, length) within 0.12 s before it, else the live speed 0.1 s before and after"""
import sys,io,contextlib,bisect,math,collections
tag=sys.argv[1]; sys.argv=["hop.py","../out/%s_live.txt"%tag,"../out/%s_copy0.txt"%tag]
src=open("hop.py").read().replace("E.sort(); print(","ALL.append((v[0][1],r,H)); E.sort(); print("); ALL=[]
with contextlib.redirect_stdout(io.StringIO()): exec(src)
F=[(float(l.split()[1]),float(l.split()[2])*1000) for l in open(sys.argv[1]) if l[:2]=="#f"]
for kind,r,H in ALL:
    if not H: continue
    b=collections.defaultdict(list)
    for t,j,_,_ in H:
        ms=max([d for x,d in F if t-.12<x<=t+.01],default=0)
        def sp(s,e):
            p,q=at(r,s),at(r,e); return -1 if not p or not q else math.dist(p,q)/(e-s)
        k="frame over 100 ms" if ms>100 else "35-100 ms" if ms>35 else "15-35 ms" if ms>15 else "no slow frame"
        b[k].append("%.2fm@%.2f(%.0f>%.0f)"%(j,t,sp(t-.2,t-.1),sp(t-.03,t+.07)))
    for k,v in sorted(b.items()): print(tag,kind,r,k,len(v)," ".join(sorted(v,reverse=True)[:5]))
