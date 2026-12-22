import os,sys
from PIL import Image,ImageDraw
a,b,o=sys.argv[1:4]; T=[float(x) for x in sys.argv[4:]]
w=480;h=273;s=Image.new("RGB",(4*w,((len(T)+1)//2)*h))
for k,t in enumerate(T):
    for j,d in enumerate((a,b)):
        L=os.listdir(r"..\fr\%s"%d); n=min(L,key=lambda x:abs(float(x[:-4])-t)); i=Image.open(r"..\fr\%s\%s"%(d,n)).resize((w-3,270)); ImageDraw.Draw(i).text((4,14),d+" "+n[:-4],fill=(255,0,0)); s.paste(i,((k%2)*2*w+j*w,(k//2)*h))
s.save(r"..\shots\%s.jpg"%o,quality=85)
