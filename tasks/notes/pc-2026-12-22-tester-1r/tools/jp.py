"""jp.py <w> <cols> <out> names.. : bridge pngs -> sheet"""
import sys,os,glob
from PIL import Image,ImageDraw
D=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\bridge"; w=int(sys.argv[1]); c=int(sys.argv[2])
ims=[]
for n in sys.argv[4:]:
    i=Image.open(os.path.join(D,n+".png")).convert("RGB").resize((w,w*9//16)); ImageDraw.Draw(i).text((4,14),n,fill=(0,255,0)); ims.append(i)
h=w*9//16+3; s=Image.new("RGB",(c*(w+3),h*((len(ims)+c-1)//c)))
for k,i in enumerate(ims): s.paste(i,((k%c)*(w+3),(k//c)*h))
s.save(r"..\shots\%s.jpg"%sys.argv[3],quality=82)
