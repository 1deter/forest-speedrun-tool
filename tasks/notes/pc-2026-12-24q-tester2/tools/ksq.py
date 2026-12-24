from z import *
dll(); x,y,zz=pos()
for o in A0:
    for b in R("set static:Cheats NoEnemies false","set static:Cheats Creative false","call static:Kd1 Spawn %s %.1f %.1f"%(o,x+4,zz-6),"wait 2.5","type EnemyHealth 100 all","shot en"): print(b.cmd[:60],"|"," / ".join(b.lines[:5])[:400],b.error)
