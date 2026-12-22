from tl import *
import sys
for d in sys.argv[1:]:
    p=os.path.getsize(q.LOG)
    t=q.bridge(["restart "+s,"wait 1.2","anim watch 6"]+BOMB+["wait "+d,"call "+PR+" "+s,"wait 5"]); print("==",d)
    for l in t.splitlines():
        if re.match(r"\+",l) and " L2 " in l: print(l[:260])
    for l in q.log_since(p).splitlines():
        if re.search(r"AnimReset|nimator|blend",l) and "Bridge" not in l: print("  log",l[24:300])
        m=re.search(r"knockback ended[^|]*",l); 
        if m: print("  ",m.group(0)[:300])
