"""bright.py <shot..>: mean brightness whole / centre / lower half, and the difference to the first; contact sheet out/sheet.jpg"""
import sys
from PIL import Image,ImageChops,ImageStat
B=r"C:\ForestCopies\3\BepInEx\config\ForestOverlay\bridge\%s.png"; I=[Image.open(B%n).convert("RGB") for n in sys.argv[1:]]
m=lambda i:sum(ImageStat.Stat(i).mean)/3
for n,i in zip(sys.argv[1:],I):
    w,h=i.size; print(n,"all %.1f centre %.1f low %.1f | mean diff to first %.2f"%(m(i),m(i.crop((w//4,h//4,3*w//4,3*h//4))),m(i.crop((0,h//2,w,h))),m(ImageChops.difference(i,I[0])) if i.size==I[0].size else -1))
c=min(3,len(I)); r=(len(I)+c-1)//c; s=Image.new("RGB",(640*c,364*r))
for k,i in enumerate(I): s.paste(i.resize((640,364)),(640*(k%c),364*(k//c)))
s.save(r"C:\Users\user\AppData\Local\Temp\claude\s\927715605975\scratchpad\sheet.jpg",quality=85)
