# sheet.py out.jpg <crop l,t,r,b> cols pic...
import sys
from PIL import Image
o,c,n=sys.argv[1],[float(v) for v in sys.argv[2].split(",")],int(sys.argv[3]); ims=[]
for p in sys.argv[4:]:
    i=Image.open(p).convert("RGB"); i=i.crop((int(c[0]*i.width),int(c[1]*i.height),int(c[2]*i.width),int(c[3]*i.height))); w=1480//n; ims.append(i.resize((w,i.height*w//i.width)))
h=ims[0].height; s=Image.new("RGB",(ims[0].width*n,h*((len(ims)+n-1)//n)))
for k,i in enumerate(ims): s.paste(i,(k%n*i.width,k//n*h))
s.save(o,quality=82)
