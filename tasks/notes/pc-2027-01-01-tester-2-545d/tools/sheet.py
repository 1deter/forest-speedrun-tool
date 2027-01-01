# sheet.py <out.jpg> <width each> names... : whole pictures side by side, two a row
import sys,glob,os
from PIL import Image,ImageDraw
d=max([x for x in glob.glob("tests/e2e/reports/round*-*/")],key=os.path.getmtime); w=int(sys.argv[2]); n=sys.argv[3:]; ims=[Image.open(d+a+".png").convert("RGB") for a in n]; ims=[i.resize((w,w*i.size[1]//i.size[0])) for i in ims]
c=min(2,len(n)); h=max(i.size[1] for i in ims); o=Image.new("RGB",(w*c,h*((len(n)+c-1)//c)))
for k,i in enumerate(ims): ImageDraw.Draw(i).text((6,4),n[k],fill=(255,0,0)); o.paste(i,(k%c*w,k//c*h))
o.save(sys.argv[1],quality=82)
