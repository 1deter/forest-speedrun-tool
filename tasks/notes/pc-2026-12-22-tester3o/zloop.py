"""zloop.py: C5: start = end = the same box, walked into, stood in, out, back in"""
import b,zrun,re
P=zrun.P
L=["restart zt-loop","waitidle 20","wait .5"]
for v,n in((1,.95),(0,.4),(-1,.9),(0,.4),(1,.95)):
    if v: L.append("axis Vertical %s %s"%(v,n))
    for _ in range(int(n*60/2.3)): L+=["get player Transform.position","get %s.State"%P]
    L+=["axis Vertical off"]
L+=["wait .3","shot lp"]
pos=last=None
for c,r in b.run("\n".join(L),40):
    m=re.search(r"= (.*?)  \("," ".join(r))
    if not c.startswith("get "): 
        if c.startswith("axis"): print(c,pos)
        continue
    if "Transform" in c: pos=m[1]
    else:
        if last and last!=m[1]: print("  ",last,"->",m[1],"at",pos)
        last=m[1]
print(pos,last)
