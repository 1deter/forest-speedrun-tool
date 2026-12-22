"""sh.py out.jpg cols width a.png b.png ...: contact sheet of bridge shots"""
import sys,os
from PIL import Image,ImageDraw
B=r"C:\ForestCopies\3\BepInEx\config\ForestOverlay\bridge"; o,c,w=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]); I=[]
for n in sys.argv[4:]:
    m=Image.open(os.path.join(B,n if n.endswith("png") else n+".png")).convert("RGB"); m=m.resize((w,m.height*w//m.width)); ImageDraw.Draw(m).text((5,5),n,fill=(255,60,60)); I.append(m)
h=I[0].height; s=Image.new("RGB",(w*c,h*((len(I)+c-1)//c)))
for i,m in enumerate(I): s.paste(m,(i%c*w,i//c*h))
s.save(o,quality=85)
