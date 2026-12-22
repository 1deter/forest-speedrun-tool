"""crop.py <out> <h> <shot:x0:y0:x1:y1 in fractions>...: crops side by side"""
import sys
from PIL import Image
B=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\bridge"
h=int(sys.argv[2]); ims=[]
for a in sys.argv[3:]:
    n,*c=a.split(":"); i=Image.open(B+"\\"+n+".png").convert("RGB"); c=[float(x) for x in c]
    i=i.crop((int(c[0]*i.width),int(c[1]*i.height),int(c[2]*i.width),int(c[3]*i.height))); ims.append(i.resize((i.width*h//i.height,h)))
o=Image.new("RGB",(sum(i.width+6 for i in ims),h)); x=0
for i in ims: o.paste(i,(x,0)); x+=i.width+6
o.save(sys.argv[1],quality=85)
