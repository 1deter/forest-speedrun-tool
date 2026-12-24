from ob import *
"""y_wf.py x,z,r ... : four sides of a fall, on the ground"""
import math
dlls(); A=re.search(r"#-?\d+",R("type TheForestAtmosphere 9000 all")[0].lines[0]).group(0); n=[]
R("tab close","set %s TheForestAtmosphere.TimeOfDay 30"%A,*["set static:Cheats %s true"%c for c in ("GodMode","NoEnemies","InfiniteEnergy")])
for a in ARG:
    x,z,r=map(float,a.split(","))
    for w in (0,90,180,270):
        q=math.radians(w); k="w%d"%len(n); n.append(k)
        R(probe("Stand",x-r*math.sin(q),z-r*math.cos(q),w),"wait 1.2","shot "+k); print(k,a,w,G.pos(),flush=True)
sheet(n,4)
