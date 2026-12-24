"""bag at a red moment, played at 1x; the thing at the bottom"""
import sys; sys.argv=["x"]
from c1 import *
from PIL import Image
f=Path("C:/ForestCopies/t62/c"); at=dict(json.loads((f/"at.json").read_text())); L=Tail()
if not on_(): watch()
b5("Rec C:/ForestCopies/t62/c/rep.txt 0.03"); R_(*to(at["bag1"]-1.0,"false"))
sh=[]
for T,n in ((at["bag1"]+.03,"p1"),(17.2,"p2"),(18.0,"p3"),(21.8,"p4")):
    while float(b5("Clock").split()[1])<T: time.sleep(.01)
    R_("shot e_"+n); sh.append("e_"+n)
b5("Stop"); shots(f,sh)
def cam(p): 
    o=[]
    for l in open(p):
        T=float(l.split()[1]); c={x.split()[0]+(" (eye)" if "(eye)" in x else ""):x.split()[-2:] for x in l.split(" | ")[1:]}; o.append((T,float(l.split()[3]),c.get("MainCamNew"),c.get("ForestOverlay_InventoryCamera") or c.get("Camera")))
    return o
A_,B2=cam(f/"run.txt"),cam(f/"rep.txt")
for T in (15.9,16.3,16.45,16.6,16.75,17,17.4,18,19,20.5,21.7):
    a=min(A_,key=lambda r:abs(r[0]-T)); b=min(B2,key=lambda r:abs(r[0]-T)); print(T,"run",a[1:],"| replay",b[1:])
o=Image.new("RGB",(1920,540)); 
for i,n in enumerate(sh): o.paste(Image.open(f/(n+".png")).convert("RGB").resize((480,270)),(i*480,0))
im=Image.open(f/"d_4.png").convert("RGB"); o.paste(im.crop((800,780,1180,1080)).resize((342,270)),(0,270)); o.paste(Image.open(f/"c_bag1.png").convert("RGB").resize((480,270)),(480,270)); o.save("C:/ForestCopies/t62/e.jpg",quality=82); logs_(L)
