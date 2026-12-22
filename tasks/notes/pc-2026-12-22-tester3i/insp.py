import re,sys
from collections import Counter
for blk in open(sys.argv[1]).read().split("== ")[1:]:
    l=blk.splitlines(); C=Counter()
    for x in l[1:]:
        if x.startswith("BUS"): print(x); continue
        m=re.match(r"event:(\S+) .*? (\w+) pz (\w+) at (-?\d+) ms.* d (\d+) aud (.*)",x)
        if not m: C["?"+x[:90]]+=1; continue
        n=re.search(r"ch (\d+)",m[6]); C[(m[1].split("/")[-1],m[2],"SOUNDS" if n and int(n[1]) else "silent")]+=1
    print("==",l[0]); print("  audible",{k[0]+" "+k[1]:v for k,v in C.items() if k[-1]=="SOUNDS"}); print("  silent",{k[0]:v for k,v in C.items() if k[-1]=="silent"},[k for k in C if k[0]=="?"])
