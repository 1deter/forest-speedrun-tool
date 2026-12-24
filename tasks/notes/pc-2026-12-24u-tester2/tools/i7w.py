"""WATCH e2e-hitD: paused jumps, then play through; blood sampled each .03 s"""
import sys; sys.argv=["x"]
from c1 import *
from PIL import Image,ImageDraw
import threading
f=Path("C:/ForestCopies/t71/c"); ID="e2e-hitD"; L=Tail(); dll5(); at=dict(json.loads((f/"at.json").read_text()))
R_("tab close","set static:Cheats GodMode true","select "+ID,"restart "+ID,"wait 1","call %s %s._timer.SelectComparison Best"%(P,M),timeout=60); watch()
n=[]
for k in ("bag1","bag2","bag1","book1","menu4","bag3","clean"):
    R_(*to(at[k]+.03,"true"),"wait .5","shot d_%s%d"%(k,len(n))); n.append("d_%s%d"%(k,len(n))); print(k,at[k],b5("Blood")[:60],flush=True)
R_(*to(1.5,"false")); b5("Rec %s/rep.txt 0.03"%f.as_posix()); p=[]
for k in ("bag1","bag2","bag3","bag4","book1","book2","book4","menu1","menu2","menu4"):
    while float(b5("Clock").split()[1])<at[k]: time.sleep(.01)
    R_("shot e_"+k); p.append("e_"+k)
time.sleep(.6); b5("Stop"); shots(f,n+p); logs_(L)
def sheet_(N,o_):
    o=Image.new("RGB",(4*480,-(-len(N)//4)*270))
    for i,k in enumerate(N): w=Image.open(f/(k+".png")).convert("RGB").resize((480,270)); ImageDraw.Draw(w).text((5,250),k,fill="cyan"); o.paste(w,(i%4*480,i//4*270))
    o.save(f/o_,quality=80)
sheet_(n+["c_bag1"],"jumps.jpg"); sheet_([x for k in p for x in ("c_"+k[2:],k)],"cmp.jpg")
def rd(p_): return [(float(l.split()[1]),float(l.split()[3]),[float(x.split()[-1]) for x in l.split(" | ")[1:] if x.split()[-2]=="on"]) for l in open(f/p_)]
A,B=rd("run.txt"),rd("rep.txt"); near_=lambda Q,T:min(Q,key=lambda r:abs(r[0]-T))
for a,b in ((5.0,8),(19.0,21.6),(29,36)):
    T=a; o=[]
    while T<b: x,y=near_(A,T),near_(B,T); o.append("%.2f run B%.2f cam%s rep B%.2f cam%s"%(T,x[1],x[2],y[1],y[2])); T+=.25
    print("\n".join(o))
