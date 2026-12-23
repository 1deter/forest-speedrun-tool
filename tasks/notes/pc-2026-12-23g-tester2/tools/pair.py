import sys
from R import *
tag,suf,out=sys.argv[1:4]; ks=[int(x) for x in sys.argv[4].split(",")]; box=tuple(map(int,sys.argv[5].split(","))) if len(sys.argv)>5 else (0,0,1920,1080)
T=json.load(open("../out/%s.json"%tag))["T"]; w=960; h=w*(box[3]-box[1])//(box[2]-box[0]); o=Image.new("RGB",(2*w,len(ks)*h))
for i,k in enumerate(ks):
    for c,p in enumerate(("l",suf)):
        m=Image.open(BR+"\\%s_%s%d.png"%(tag,p,k)).convert("RGB").crop(box).resize((w,h)); ImageDraw.Draw(m).text((6,h-16),("RUN " if c==0 else "REPLAY ")+"%.1f %s"%tuple(T[k]),fill="yellow",stroke_width=2,stroke_fill="black"); o.paste(m,(c*w,i*h))
o.save("../out/%s.jpg"%out,quality=86)
