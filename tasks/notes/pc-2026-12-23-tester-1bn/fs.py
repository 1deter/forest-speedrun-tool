"""fs.py <out> <fr dir> <cols> <t> [t...]: the grabs nearest those clock times, cropped to the middle"""
import sys,os
from PIL import Image,ImageDraw
d="../fr/"+sys.argv[2]; F=sorted((float(f[:-4]),f) for f in os.listdir(d)); c=int(sys.argv[3]); I=[]
for t in map(float,sys.argv[4:]):
    f=min(F,key=lambda a:abs(a[0]-t)); im=Image.open(d+"/"+f[1]).crop((300,60,840,460)).resize((378,280)); ImageDraw.Draw(im).text((4,4),"%.2f"%f[0],fill=(0,255,0)); I.append(im)
s=Image.new("RGB",(c*382,-(-len(I)//c)*284))
for i,im in enumerate(I): s.paste(im,(i%c*382,i//c*284))
s.save("../shots/"+sys.argv[1]+".jpg",quality=85)
