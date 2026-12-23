"""ltr.py n: a surface Full load of x1 sleep (lit lighter, axe), the wait for the first move, then W; every 0.1 s"""
import wp,sys
n=sys.argv[1]; F="C:/ForestCopies/x3/out/lt%s.txt"%n; S="s-51a000000006"
L=["set static:Cheats GodMode true","call static:RD546Hp World false","call static:RD546Lt On "+F,"restart "+S,"waitidle 45","wait 1.5","shot l%sa"%n,"wait 3","shot l%sb"%n,"axis Vertical 1 0.3","wait 0.2","shot l%sc"%n,"wait 1.5","shot l%sd"%n,"wait 3","shot l%se"%n,"call static:RD546Lt Off","call static:RD546Hp World true"]
for c,t in wp.go("\n".join(L),80,True):
    if "Lt" in c or "rror" in t or "restart" in c: print(c[-40:],"=>",t[:300])
