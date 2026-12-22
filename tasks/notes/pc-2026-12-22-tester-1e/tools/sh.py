"""sh.py out cols w names... : contact sheet, rows at their own height"""
import sys,os
from PIL import Image,ImageDraw
SH=os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))),"shots")
o,c,w=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]); ims=[]
for n in sys.argv[4:]:
    i=Image.open(os.path.join(SH,n+".jpg")); i=i.resize((w,i.height*w//i.width)) if i.width!=w else i; ImageDraw.Draw(i).text((4,4),n,fill=(0,255,0)); ims.append(i)
rows=[ims[k:k+c] for k in range(0,len(ims),c)]; hs=[max(i.height for i in r)+4 for r in rows]
s=Image.new("RGB",(c*(w+4),sum(hs)),(90,0,90)); y=0
for r,h in zip(rows,hs):
    for k,i in enumerate(r): s.paste(i,(k*(w+4),y))
    y+=h
s.save(os.path.join(SH,o+".jpg"),quality=85)
