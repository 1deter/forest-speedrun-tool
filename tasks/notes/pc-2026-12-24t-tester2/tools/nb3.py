from bur import *
import math,collections
P_=[]
r=450
for ty in ("LOD_Trees","LOD_Bush","LOD_SmallBush","LOD_Sapling"):
    b=R("type %s %s all"%(ty,r))[0]; print(ty,len(b.lines),b.lines[1:2])
    for l in b.lines:
        m=re.search(r"\((-?[\d.]+), (-?[\d.]+), (-?[\d.]+)\)",l)
        if m and "#" in l: P_.append((ty,l.split("(")[0].strip()[-34:],float(m[1]),float(m[2]),float(m[3])))
def cnt(a,r):
    return [b for b in P_ if math.hypot(a[2]-b[2],a[4]-b[4])<r]

import itertools
T_=[b for b in P_ if b[0]=="LOD_Trees"]; S_=[b for b in P_ if b[0]=="LOD_Sapling"]; Bu=[b for b in P_ if b[0]=="LOD_Bush"]
d=lambda a,b: math.dist((a[2],a[4]),(b[2],b[4]))
for nm,X in (("tree",T_),("sapling",S_),("bush",Bu)):
    q=sorted((round(d(a,b),1),a[1][-18:],b[1][-18:],a[2],a[3],a[4]) for a in Bu for b in X if a is not b); print(nm,*q[:9],sep="\n  ")
