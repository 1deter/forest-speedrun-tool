import sys; sys.path.insert(0,"C:/ForestCopies/t70/tools"); sys.argv=["fa","x"]
from fa import *; from bur import bdl,B; import z as Z
dll(); fdll(); bdl(); cheats(); R_("set static:Cheats NoEnemies true")
for x,zz in ((-300,-690),(-200,-300),(100,300),(-400,-300),(300,250),(0,-900)):
    y=Z.gy(x,zz); R_("tp %s %.1f %s 0"%(x,y+2.4,zz),"wait 2"); B("Near C:/ForestCopies/t71/out/n.txt %s %s 30"%(x,zz)); l=[a.split() for a in open("C:/ForestCopies/t71/out/n.txt")]; print(x,zz,G.pos(),len(l),[" ".join(a[:5]) for a in l[:5]],flush=True)
