"""aw.py <tag> <case...>: `anim watch 6` over a trigger + restart, its lines to ../notes/animwatch-<tag>.txt"""
from tl import *
import time
tag=sys.argv[1]
for c in sys.argv[2:]:
    k,d=re.match(r"([a-z]+?)([\d.]*|ref)$",c).groups(); ref=d=="ref"; p=os.path.getsize(q.LOG)
    t=q.bridge(["restart "+s,"wait 1.2","anim watch 6"]+TR[k]+(["wait 0.5","shot aw-%s-%s"%(tag,c)] if ref else ["wait %s"%d,"call "+PR+" "+s])+["wait 4.5" if not ref else "wait 4"]); time.sleep(.4)
    L=[l for l in t.splitlines() if re.match(r"\+\d",l)]
    open("../notes/animwatch-%s.txt"%tag,"a",encoding="utf-8").write("== %s\n"%c+"\n".join(l[:200] for l in L)+"\n")
    clip=lambda l:re.sub(r"\([\d.]+\)","",(re.findall(r"clips: (.*?)(?:  ->|$)",l) or ["-"])[-1])
    print("==",c,len(L),"lines"); seen=None
    for l in L:
        if " L0 " in l and clip(l)!=seen: seen=clip(l); print("  ",l.split()[0],seen)
    print("   last change",L[-1][:110] if L else None)
