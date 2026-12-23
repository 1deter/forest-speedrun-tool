"""crop2.py tag out cols k:x,y,w[,h] ...: run over replay, crops at 1920-wide coordinates"""
from R import *
import sys
tag,out,C=sys.argv[1],sys.argv[2],int(sys.argv[3]); W,H=300,250; A=sys.argv[4:]
o=Image.new("RGB",(C*W,-(-len(A)//C)*2*H))
for i,a in enumerate(A):
    k,b=a.split(":"); x,y,w=map(int,b.split(","))
    for c,p in enumerate("lw"):
        m=Image.open(BR+r"\%s_%s%s.png"%(tag,p,k)).convert("RGB"); f=m.width/1920.; m=m.crop([int(v*f) for v in (x,y,x+w,y+w*H/W)]).resize((W,H)); ImageDraw.Draw(m).text((4,H-14),("RUN " if c==0 else "REPLAY ")+k,fill="yellow",stroke_width=2,stroke_fill="black"); o.paste(m,(i%C*W,(i//C*2+c)*H))
o.save("../out/%s.jpg"%out,quality=82)
