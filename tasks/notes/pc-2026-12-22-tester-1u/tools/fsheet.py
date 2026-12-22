"""fsheet.py <out> <cols> <w> <tag> t...: frames nearest to those times; several tags as tag:off"""
import sys,os
from PIL import Image,ImageDraw
o,c,w=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]); rows=[]; tags=[]; ts=[]
for a in sys.argv[4:]:
    try: ts.append(float(a))
    except ValueError: tags.append(a)
ims=[]
for t in ts:
    for tg in tags:
        g,_,off=tg.partition(":"); d=os.path.join("..","fr",g); f=min(os.listdir(d),key=lambda n:abs(float(n[:-4])-t-float(off or 0)))
        i=Image.open(os.path.join(d,f)); i=i.resize((w,i.height*w//i.width)); ImageDraw.Draw(i).text((4,4),g+" "+f[:-4],fill=(0,255,0)); ims.append(i)
h=max(i.height for i in ims)+4; s=Image.new("RGB",(c*(w+4),h*((len(ims)+c-1)//c)),(90,0,90))
for k,i in enumerate(ims): s.paste(i,((k%c)*(w+4),(k//c)*h))
s.save(os.path.join("..","shots",o+".jpg"),quality=85)
