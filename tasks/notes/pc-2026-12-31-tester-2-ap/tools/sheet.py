# sheet.py <out.jpg> <cols> <width> names... : pictures of the newest round's folder side by side, their names on them
import sys,glob,os
from PIL import Image,ImageDraw
d=max(glob.glob("tests/e2e/reports/round35-*/"),key=os.path.getmtime); out,c,w=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]); n=sys.argv[4:]; h=w*9//16
o=Image.new("RGB",(c*w,-(-len(n)//c)*h))
for i,a in enumerate(n):
    m=Image.open(d+a+".png").convert("RGB").resize((w,h),Image.LANCZOS); ImageDraw.Draw(m).text((w//2-60,4),a,fill=(255,0,0)); o.paste(m,(i%c*w,i//c*h))
o.save(out if os.sep in out or "/" in out else d+out,quality=82); print(d+out)
