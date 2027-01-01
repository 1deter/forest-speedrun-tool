# crop.py out.jpg width pic[:l,t,r,b] ... : side by side (fractions)
import sys
from PIL import Image
o,w=sys.argv[1],int(sys.argv[2]); ims=[]
for a in sys.argv[3:]:
    p,_,c=a.partition("@"); i=Image.open(p).convert("RGB")
    if c: l,t,r,b=[float(v) for v in c.split(",")]; i=i.crop((int(l*i.width),int(t*i.height),int(r*i.width),int(b*i.height)))
    ims.append(i.resize((w,int(i.height*w/i.width))))
n=2 if len(ims)>1 else 1; h=max(i.height for i in ims); rows=(len(ims)+n-1)//n; s=Image.new("RGB",(w*n,h*rows))
for k,i in enumerate(ims): s.paste(i,(k%n*w,k//n*h))
s.save(o,quality=80)
