"""strip.py <fr dir> <out> t... : contact sheet of the grabs nearest to each time"""
import os,sys
from PIL import Image,ImageDraw
d,o=sys.argv[1:3]; T=[float(x) for x in sys.argv[3:]]; L=os.listdir(r"..\fr\%s"%d); s=Image.new("RGB",(4*480,((len(T)+3)//4)*273))
for k,t in enumerate(T):
    n=min(L,key=lambda x:abs(float(x[:-4])-t)); i=Image.open(r"..\fr\%s\%s"%(d,n)).resize((477,270)); ImageDraw.Draw(i).text((4,14),n[:-4],fill=(255,0,0)); s.paste(i,((k%4)*480,(k//4)*273))
s.save(r"..\shots\%s.jpg"%o,quality=85)
