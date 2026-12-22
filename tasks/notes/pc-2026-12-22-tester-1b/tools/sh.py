"""sh.py out cols w names... : contact sheet"""
import sys,os
from PIL import Image,ImageDraw
SH=os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))),"shots")
o,c,w=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]); ims=[]
for n in sys.argv[4:]:
    i=Image.open(os.path.join(SH,n+".jpg")); i=i.resize((w,i.height*w//i.width)); ImageDraw.Draw(i).text((4,4),n,fill=(0,255,0)); ims.append(i)
h=max(i.height for i in ims); r=(len(ims)+c-1)//c; s=Image.new("RGB",(c*w+4*c,r*(h+4)),(90,0,90))
for k,i in enumerate(ims): s.paste(i,((k%c)*(w+4),(k//c)*(h+4)))
s.save(os.path.join(SH,o+".jpg"),quality=85)
