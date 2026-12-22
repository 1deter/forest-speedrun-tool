"""sheet.py <out.jpg> <cols> <width each> <shot name>... : contact sheet of bridge shots"""
import sys,os
from PIL import Image,ImageDraw
D=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\bridge"
o,c,w=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]); ims=[]
for n in sys.argv[4:]:
    p=n if os.path.exists(n) else os.path.join(D,n+".png")
    i=Image.open(p).convert("RGB"); i=i.resize((w,i.height*w//i.width)); ImageDraw.Draw(i).text((6,6),os.path.basename(n),fill=(255,60,60)); ims.append(i)
h=max(i.height for i in ims); r=-(-len(ims)//c); s=Image.new("RGB",(w*c,h*r))
for k,i in enumerate(ims): s.paste(i,(w*(k%c),h*(k//c)))
s.save(o,quality=85)
