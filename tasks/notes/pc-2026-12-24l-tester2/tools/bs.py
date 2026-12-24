import sys,re
"""summary per bird of a live file: first/last time, places when it stands, nearest"""
B={}; T=None
for z in open("../b/"+sys.argv[1]+".txt",encoding="utf-8"):
    if z[0]=="@": T=z.split()[1]; me=[float(v) for v in re.search(r"me (\S+)",z).group(1).split(",")]; continue
    m=re.match(r"  (\w+)\(Clone\)#(-?\d+) at (\S+) d (\S+) sc (\S+)(.*)",z)
    if m: B.setdefault(m[1]+m[2],[]).append((float(T),m[3],float(m[4]),m[5],m[6]))
C=(650,97,-693)
if "cam" in sys.argv:
    for k in B: B[k]=[(a,p,sum((float(q)-c)**2 for q,c in zip(p.split(","),C))**.5,s,r) for a,p,d,s,r in B[k]]
for k,v in B.items():
    n=min(v,key=lambda q:q[2]); print(k,len(v),"t %.1f-%.1f"%(v[0][0],v[-1][0]),"nearest %.1f m at t %.1f %s"%(n[2],n[0],n[1]),"places",len({q[1] for q in v})); 
    if n[2]<4: print("   ",n[4][:420])
