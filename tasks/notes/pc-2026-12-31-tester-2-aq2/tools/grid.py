# grid.py out cols scale x0 y0 x1 y1 names
import sys,glob,os
from PIL import Image,ImageDraw
d=max(glob.glob("tests/e2e/reports/round35-*/"),key=os.path.getmtime); out,c,sc=sys.argv[1],int(sys.argv[2]),float(sys.argv[3]); b=tuple(map(int,sys.argv[4:8])); n=sys.argv[8:]
w,h=int((b[2]-b[0])*sc),int((b[3]-b[1])*sc); o=Image.new("RGB",(w*c,h*(-(-len(n)//c))))
for i,a in enumerate(n):
    m=Image.open(d+a+".png").convert("RGB").crop(b).resize((w,h)); ImageDraw.Draw(m).text((4,3),a,fill=(255,0,0)); o.paste(m,((i%c)*w,(i//c)*h))
o.save(out,quality=82)
