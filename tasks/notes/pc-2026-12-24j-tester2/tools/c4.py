"""T-2252 1, 2, 5: paused jumps against the run's record"""
import sys; sys.argv=["x"]
from c1 import *
from PIL import Image,ImageDraw
import numpy as np
f=Path("C:/ForestCopies/t62/c"); ID="e2e-hitC3"; L=Tail(); at=dict(json.loads((f/"at.json").read_text()))
rec=[(float(l.split()[1]),float(l.split()[3]),float(re.search(r"MainCamNew \w+ (\S+)",l).group(1)),float(re.search(r"\| Camera \w+ ([\d.]+)",l).group(1))) for l in (f/"run.txt").read_text().splitlines()]
def near_(T): return min(rec,key=lambda r:abs(r[0]-T))
R_("tab close","select "+ID,"restart "+ID,"wait 1","call %s %s._timer.SelectComparison Best"%(P,M),"set static:Cheats GodMode true","tp 640 95.1 -660 0","wait 1",timeout=60); print("own before",b5("Blood")); watch()
seq=["hit1","hit3","bag1","after1","clean","hit1","clean","bag1","bag3","bag2","hit3","clean2"]; n=[]; o=[]
R_(*to(at["hit1"]-1.2,"false"),"wait 1.25","set %s %s.Paused true"%(P,C),"wait .4","shot d_play"); print("played into hit1:",b5("Blood")[:230])
for i,k in enumerate(seq):
    T=at[k]+.03; R_(*to(T,"true"),"wait .5","shot d_%d"%i); v=b5("Blood"); n.append("d_%d"%i); r=near_(T); m=re.findall(r"\| (?:MainCamNew|Camera|[^|]*) (?:on|off) [\d.]+",v)
    print("%-7s T %.2f run B %.3f view %.3f bag %.3f | replay %s %s"%(k,T,r[1],r[2],r[3],v.split(" hp")[0]," ".join(x.strip("| ") for x in v.split(" | ")[1:] if " on " in x)),flush=True)
time.sleep(1); shots(f,n+["d_play"])
o=Image.new("RGB",(6*400,4*225)); 
def red(im): a=np.asarray(im.resize((192,108)),float); return round(float((a[...,0]-a[...,1:].mean(-1)).mean()),1)
for i,k in enumerate(seq):
    A_=Image.open(f/("c_%s.png"%k)).convert("RGB"); B2=Image.open(f/("d_%d.png"%i)).convert("RGB"); print(k,"redness run",red(A_),"replay",red(B2))
    for j,im in enumerate((A_,B2)):
        w=im.resize((400,225)); ImageDraw.Draw(w).text((5,205),("run " if j==0 else "replay ")+k,fill="cyan"); o.paste(w,(i%6*400,(i//6*2+j)*225))
o.save("C:/ForestCopies/t62/d.jpg",quality=80); logs_(L)
