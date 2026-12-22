"""shift.py <in> <out> dx dy dz : moves a run"""
import sys
i,o,dx,dy,dz=sys.argv[1:3]+[float(x) for x in sys.argv[3:6]]
L=[]
for l in open("../runs/%s.run"%i,encoding="utf-8-sig"):
    w=l.rstrip("\n").split("|")
    if w[0]=="s": w[2:5]=["%.3f"%(float(w[2])+dx),"%.3f"%(float(w[3])+dy),"%.3f"%(float(w[4])+dz)]
    if w[0] in("b","plane","e"): continue
    L.append("|".join(w))
open("../runs/%s.run"%o,"w",encoding="utf-8-sig",newline="\n").write("\n".join(L)+"\n")
