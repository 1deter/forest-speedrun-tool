"""mt.py name..: bridge shots stacked into out/s.jpg (two columns, half size when more than 2)"""
import sys
from PIL import Image
D=r"C:\ForestCopies\3\BepInEx\config\ForestOverlay\bridge"
a=[Image.open(D+"\\"+n+".png").convert("RGB") for n in sys.argv[1:]]
c=1 if len(a)<2 else 2; s=(1280,720) if len(a)==1 else (900,506)
o=Image.new("RGB",(s[0]*c,s[1]*((len(a)+c-1)//c)))
for i,x in enumerate(a): o.paste(x.resize(s),(s[0]*(i%c),s[1]*(i//c)))
o.save(r"C:\ForestCopies\x3\out\s.jpg",quality=88)
