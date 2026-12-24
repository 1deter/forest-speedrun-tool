from k4 import *
v=QT("lv","Birds","all"); on=[m[1] for m in re.finditer(r"\d+ lb_crow\(Clone\)(#-?\d+) on True",v)]; ls=[l for l in R_("find lb_crow max=30")[0].lines]; print(on,[l[:110] for l in ls][:8]); n=[]
h=on[0] if on else None
for k,(x,y,z) in enumerate(((650.2,95.2,-691.6),(650.5,95.4,-691.5),(650.4,94.9,-691.9))): R_("set %s Transform.position %s,%s,%s"%(h,x,y,z),"wait .4","shot jC_%d"%k); n.append("jC_%d"%k); print(re.findall(r"clips \S+|lo .*",near9("jC_%d"%k,5,"lb_crow(")))
crops(n,"jC.jpg",3)
