"""fs_.py <tag> <out> <cols> <w> t1 t2 .. : nearest frames sheet"""
import sys,os
from PIL import Image,ImageDraw
d=r"..\fr\%s"%sys.argv[1]; L=sorted(os.listdir(d)); c=int(sys.argv[3]); w=int(sys.argv[4]); ims=[]
for a in sys.argv[5:]:
    n=min(L,key=lambda x:abs(float(x[:-4])-float(a))); i=Image.open(os.path.join(d,n)).resize((w,w*9//16)); ImageDraw.Draw(i).text((4,14),n[:-4],fill=(0,255,0)); ims.append(i)
h=w*9//16+3; s=Image.new("RGB",(c*(w+3),h*((len(ims)+c-1)//c)))
for k,i in enumerate(ims): s.paste(i,((k%c)*(w+3),(k//c)*h))
s.save(r"..\shots\%s.jpg"%sys.argv[2],quality=82)
