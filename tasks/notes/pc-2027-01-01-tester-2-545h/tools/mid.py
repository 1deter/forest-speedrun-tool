# mid.py <out.jpg> cols tile-width share names... : the middle `share` of each picture of the newest round folder, side by side
import sys,glob,os
from PIL import Image,ImageDraw
d=max(glob.glob("tests/e2e/reports/round*-*/"),key=os.path.getmtime); c,w=int(sys.argv[2]),int(sys.argv[3]); s=float(sys.argv[4]); n=sys.argv[5:]; h=w*9//16
o=Image.new("RGB",(w*c,h*-(-len(n)//c)))
for i,a in enumerate(n):
    m=Image.open(d+a+".png").convert("RGB"); W,H=m.size; m=m.crop((int(W*(1-s)/2),int(H*(1-s)/2),int(W*(1+s)/2),int(H*(1+s)/2))).resize((w,h)); ImageDraw.Draw(m).text((6,h-14),a,fill=(255,60,60)); o.paste(m,(i%c*w,i//c*h))
o.save(sys.argv[1],quality=78)
