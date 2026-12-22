"""an.py <run>: per 2 s: speed from the path, hSpeed/vSpeed/overallSpeed/Gravity/crouch at that time, base layer state, held"""
import sys,bisect
P=lambda l:l.rstrip("\n").split("|")
L=[P(l) for l in open(sys.argv[1],encoding="utf-8-sig")]
S=[(float(w[1]),*map(float,w[2:5])) for w in L if w[0]=="s"]
names=[w for w in L if w[0]=="anim"][0][2:]
F={};K={};Y=[]
for w in L:
    if w[0]=="af": F.setdefault(w[2],[]).append((float(w[1]),w[3:]))
    if w[0]=="ak": K.setdefault(w[2],[]).append((float(w[1]),w[3:]))
    if w[0]=="ay": Y.append((float(w[1]),w[2:]))
def at(l,t):
    i=bisect.bisect_right([x[0] for x in l],t)-1
    return l[max(i,0)]
print([w for w in L if w[0]=="af"][:3],[w for w in L if w[0]=="ay"][:2])
def fl(n,t):
    k=str(names.index(n))
    return at(F[k],t)[1][0] if k in F else "-"
end=S[-1][0]; t=0.5
while t<end:
    i=bisect.bisect([x[0] for x in S],t); a=S[max(i-8,0)]; b=S[min(i+8,len(S)-1)]; dt=b[0]-a[0] or 1
    v=((b[1]-a[1])**2+(b[3]-a[3])**2)**.5/dt; vy=(b[2]-a[2])/dt
    print("%5.1f v %5.1f vy %5.1f"%(t,v,vy),*[n+" "+str(fl(n,t)) for n in("hSpeed","vSpeed","overallSpeed","Gravity","crouch","inWaterBlend")],"L0",at(K["0"],t)[1][:4],"yaw",at(Y,t)[1])
    t+=3
print({k:len(v) for k,v in K.items()}); 
for k in sorted(K):
    d={}
    for t,s in K[k]: d[s[0]]=d.get(s[0],0)+1
    print(k,d)
