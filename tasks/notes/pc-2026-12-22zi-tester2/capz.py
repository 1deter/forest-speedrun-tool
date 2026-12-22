"""capz.py <tag> <out> <ref...>: the cap row of the finish screen in caps.py's shots, 6x pixels, 3 to a row"""
import sys
from PIL import Image,ImageDraw
B=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\bridge"
import os; UP=int(os.environ.get("UP","0")); tag,out=sys.argv[1:3]; R=[int(x) for x in sys.argv[3:]] or [1080,1440,1200,1280,1350,1536,1600,1152,1300,1050,1024,960,900,864,768,720]
Z=[]
for r in R:
    f=1080/r; im=Image.open("%s\\%s%d.png"%(B,tag,r)).convert("RGB"); x0=(1920/f-640)/2
    c=im.crop((int((x0+22)*f),int((458-UP)*f),int((x0+225)*f),int((492-UP)*f)))
    z=max(1,round(620/c.width)); c=c.resize((c.width*z,c.height*z),Image.NEAREST); t=Image.new("RGB",(640,150)); t.paste(c,(0,18)); ImageDraw.Draw(t).text((2,2),"ref %d  scale %.3f"%(r,f),fill=(255,255,0)); Z.append(t)
o=Image.new("RGB",(1920,150*((len(Z)+2)//3)))
for i,t in enumerate(Z): o.paste(t,(i%3*640,i//3*150))
o.save(out)
