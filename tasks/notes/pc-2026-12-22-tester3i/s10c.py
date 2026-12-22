"""s10c.py: watcher stands where the replay is: b's replay with enemies, ESC, what still sounds; then live among cannibals, away from them, the same count"""
import wp,re,os
O="../out/ins2.txt"
if os.path.exists(O): os.remove(O)
Z="call static:RD524Ins Now C:/ForestCopies/x3/out/ins2.txt "; S="s-7e572a000001"
L=["call static:RD524Hp World true","set static:Cheats GodMode true","restart s-51a000000003","waitidle 30","wait 2",Z+"mutants start","R.Watch C:/ForestCopies/x3/runs/fire2b.run "+S,"R.View FirstPerson","wait 3",Z+"mutants in_replay","R.Stop","wait 0.2",Z+"mutants esc02","wait 3",Z+"mutants esc3","shot s10c0",
"restart s-51a000000001","waitidle 30","axis Vertical 1 0.3","wait 9",Z+"mutants LIVE_among","shot s10c1","restart s-51a000000003","waitidle 30","wait 4",Z+"mutants LIVE_after"]
for c,t in wp.go("\n".join(L),80,True):
    if "rror" in t or "Watch" in c: print(c[-50:],"=>",t[:250])
from collections import Counter
for blk in open(O).read().split("== ")[1:]:
    l=blk.splitlines(); C=Counter(); 
    for x in l[1:]:
        if x.startswith("BUS"): print(x); continue
        m=re.match(r"event:(\S+) .*? (\w+) pz (\w+) at (-?\d+) ms.* d (\d+) aud \S+ ch (\d+)",x); C[(m[1].split("/")[-1],m[2],"SOUNDS" if int(m[6]) else "silent")]+=1
    print("==",l[0],dict(C))
