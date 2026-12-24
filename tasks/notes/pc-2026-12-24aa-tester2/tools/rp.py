"""rp.py <tag> [labels]: the last run's moments in the replay, run beside replay"""
import sys; TAG=sys.argv[1]; ONLY=sys.argv[2:]
from look import *
from PIL import Image,ImageDraw
R=attach(open("last.txt").read().strip()); R.at=[a for a in R.at if not ONLY or a[0] in ONLY]
assert G.get(P,R.S.M+"._camOn")=="True"
for q in R.at: R.do("set %s %s.Paused true"%(P,R.c),"set %s %s._camSnap true"%(P,R.S.M),"set %s %s.T %.3f"%(P,R.c,max(0,q[4][0]-1.5)),"wait .4","set %s %s.Paused false"%(P,R.c),"wait 1.5","set %s %s.Paused true"%(P,R.c),"wait .1","shot %s_%s"%(TAG,q[0]),"wait .1")
n=[a[0] for a in R.at]; shots(R.f,[TAG+"_"+a for a in n]); w,h=640,360
o=Image.new("RGB",(4*w//1,-(-len(n)//2)*h))
for i,a in enumerate(n):
    for j,p in enumerate(("run",TAG)):
        im=Image.open(R.f/("%s_%s.png"%(p,a))).convert("RGB").resize((w,h)); ImageDraw.Draw(im).text((200,6),p+" "+a,fill="red"); o.paste(im,((i%2*2+j)*w,i//2*h))
o.save("C:/ForestCopies/t80/shots/%s.jpg"%TAG,quality=82); print(o.size)
