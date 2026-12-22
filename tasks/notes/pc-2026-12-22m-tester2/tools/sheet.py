"""sheet.py <n> <out> <run> <view> <op> t...: cropped figure at each time, 6 to a row"""
import subprocess,sys
n,out,run,v,op=sys.argv[1:6]; ts=sys.argv[6:]; R=[]
from PIL import Image,ImageDraw
B=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\bridge"
import b,os
q="call static:RD%sRep "%n; L=[q+"Stop","wait 0.5",q+"Watch C:/ForestCopies/t10/runs/%s.run none"%run,"wait 2.5"]
for i,t in enumerate(ts):
    p=B+"\\f%d.png"%i
    if os.path.exists(p): os.remove(p)
    L+=[q+"At %s %s %s"%(t,v,op),"wait 0.25","shot f%d"%i,"wait 0.12"]
for c,r in b.run("\n".join(L),110):
    r=" / ".join(r)
    if "Watch" in c and "is going" in r: sys.exit(r[:300])
    if "Watch" in c or "rror" in r: print(c[-50:],r[-160:])
W,H=200,227; o=Image.new("RGB",(W*6,H*((len(ts)+5)//6)))
for i,t in enumerate(ts):
    m=Image.open(B+"\\f%d.png"%i).convert("RGB"); w,h=m.size; cw=h*.62*W/H
    m=m.crop((int(w/2-cw/2),int(h*.2),int(w/2+cw/2),int(h*.82))).resize((W-4,H-4)); ImageDraw.Draw(m).text((6,6),t,fill=(255,60,60)); o.paste(m,(i%6*W,i//6*H))
o.save(out,quality=82)
