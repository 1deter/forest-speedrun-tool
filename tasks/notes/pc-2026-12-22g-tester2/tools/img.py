"""img.py <out.jpg> <width> <shot names...>: shots side by side"""
import sys
from PIL import Image
B=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\bridge"
w=int(sys.argv[2]); ims=[Image.open(B+"\\"+n+".png").convert("RGB") for n in sys.argv[3:]]
ims=[i.resize((w,i.height*w//i.width)) for i in ims]; cols=2 if len(ims)>1 else 1
h=ims[0].height; rows=(len(ims)+cols-1)//cols
o=Image.new("RGB",(w*cols,h*rows))
for k,i in enumerate(ims): o.paste(i,((k%cols)*w,(k//cols)*h))
o.save(sys.argv[1],quality=80)
