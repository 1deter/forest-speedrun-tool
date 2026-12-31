# crop.py <out.jpg> x0 y0 x1 y1 names... : the same piece of each picture (1920x1080), side by side
import sys,glob,os
from PIL import Image,ImageDraw
d=max(glob.glob("tests/e2e/reports/round35-*/"),key=os.path.getmtime); b=tuple(map(int,sys.argv[2:6])); n=sys.argv[6:]; w,h=b[2]-b[0],b[3]-b[1]
o=Image.new("RGB",(w*len(n),h))
for i,a in enumerate(n):
    m=Image.open(d+a+".png").convert("RGB").crop(b); ImageDraw.Draw(m).text((6,4),a,fill=(255,0,0)); o.paste(m,(i*w,0))
o.save(sys.argv[1],quality=82)
