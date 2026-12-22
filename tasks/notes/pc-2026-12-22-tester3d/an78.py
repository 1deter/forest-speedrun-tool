"""an78.py <live> <copy new> [copy old]: at each recorded freeze: biggest one-frame step (m, and m/s) and biggest distance from the live one, new and old"""
import sys,math,io,contextlib,bisect
def rd(f): return [(float(w[0]),tuple(map(float,w[3:6]))) for w in (l.split() for l in open(f) if l[0]!="#") if w[2]=="boss"]
fr=[(float(w[1]),float(w[2])) for w in (l.split() for l in open(sys.argv[1]) if l[:2]=="#f") if float(w[2])>.1]
K=[]
for l in open("../runs/boss.run",encoding="utf-8-sig"):
    p=l.split("|")
    if p[0]=="xp" and p[1]=="0": K.append((float(p[2]),math.hypot(*map(float,p[6:9]))))
V=rd(sys.argv[1]); C=[rd(f) for f in sys.argv[2:]]; TV=[v[0] for v in V]
def live(t):
    i=bisect.bisect(TV,t)
    if i in(0,len(V)): return None
    a,b=V[i-1],V[i]; f=(t-a[0])/((b[0]-a[0]) or 1); return tuple(x+(y-x)*f for x,y in zip(a[1],b[1]))
def win(c,a,z):
    s=[(math.dist(p[1],q[1]),(math.dist(p[1],q[1])/max(q[0]-p[0],.001)),q[0]) for p,q in zip(c,c[1:]) if a<=q[0]<=z]
    e=[(math.dist(live(q[0]),q[1]),q[0]) for q in c if a<=q[0]<=z and live(q[0])]
    m=max(s); x=max(e); return "step %.2f m at %.2f (%.0f m/s), off %.2f m at %.2f"%(m[0],m[2],m[1],x[0],x[1])
for t,d in fr:
    k=[a for a in K if a[0]<t-.001][-1]; print("freeze %.2f-%.2f key age %.2f s, %.1f m/s |"%(t-d,t,t-k[0],k[1])," | OLD ".join(win(c,t-d-.05,t+.12) for c in C))
for n,c in zip(("new","old"),C):
    s=sorted(((math.dist(p[1],q[1]),q[0],q[0]-p[0]) for p,q in zip(c,c[1:])),reverse=True); print(n,"biggest steps",[(round(a,2),round(b,2),round(g,3)) for a,b,g in s[:12]])
s=sorted(((math.dist(p[1],q[1])/(q[0]-p[0]),q[0]) for p,q in zip(V,V[1:]) if .005<q[0]-p[0]<.03),reverse=True); print("live fastest m/s",[(round(a),round(b,2)) for a,b in s[:8]])
