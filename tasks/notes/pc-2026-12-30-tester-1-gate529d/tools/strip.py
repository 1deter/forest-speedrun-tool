"""strip.py film out from to step cols width : frames by number, with number and time"""
import sys,os
from PIL import Image,ImageDraw
S="C:/ForestCopies/t106/h/"; n,out=sys.argv[1:3]; a,b,st,c,w=map(int,sys.argv[3:8])
F=sorted(f for f in os.listdir(S+"film/"+n) if f.endswith(".jpg")); I=list(range(a,min(b,len(F)),st)); h=w*9//16
im=Image.new("RGB",(w*c,h*-(-len(I)//c)))
for k,i in enumerate(I):
    q=Image.open(S+"film/%s/%s"%(n,F[i])).resize((w-2,h-2)); d=ImageDraw.Draw(q); d.rectangle((0,0,96,11),fill="black"); d.text((2,0),"%d %s"%(i,F[i][4:10]),fill="yellow"); im.paste(q,(k%c*w,k//c*h))
im.save(S+out,quality=82); print(len(F))
