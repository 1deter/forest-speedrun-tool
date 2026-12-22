from b1 import *
R(["set %s._brightLevel 60"%M,"set %s._brightOn true"%M]); ns=[]
for k in range(3):
    R(["restart s-3a58ac22f1ef","wait 1.5"]); n="bl%d"%k; S(n,w=640,wait=.05); ns.append(n); a=lev(n); time.sleep(3); S(n+"b",w=640,wait=.05); print("cave quick load",k,a,"| +3 s",lev(n+"b"))
R(["restart s-8e87ffda4195","wait 2","set %s 180"%TOD,"wait 1"]); S("bl4",w=640); print("surface night after loads",lev("bl4"))
