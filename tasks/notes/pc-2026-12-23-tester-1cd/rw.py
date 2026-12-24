"""rw.py <tag> <suf> [t extra ...]: WATCH at the recording's shots, crops of the lower left, RUN over REPLAY"""
from R import *
import sys
tag,suf=sys.argv[1:3]; watch(tag,suf=suf,restart=len(sys.argv)<4)
def crops(tag,suf,box,out,w=600,cols=3):
    T=json.load(open("../out/%s.json"%tag))["T"]; h=w*(box[3]-box[1])//(box[2]-box[0]); o=Image.new("RGB",(cols*w,-(-len(T)//cols)*2*h))
    for i,(t,n) in enumerate(T):
        for c,p in enumerate(("l",suf)):
            m=Image.open(BR+"\\%s_%s%d.png"%(tag,p,i)).convert("RGB").crop(box).resize((w,h)); ImageDraw.Draw(m).text((w-190,3),("RUN " if c==0 else "REP ")+"%.1f %s"%(t,n),fill="yellow",stroke_width=2,stroke_fill="black"); o.paste(m,(i%cols*w,(i//cols*2+c)*h))
    o.save("../out/%s.jpg"%out,quality=82)
crops(tag,suf,(0,820,800,1080),tag+"_c")
