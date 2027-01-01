# crop.py out x0 y0 x1 y1 cols name...   sheet of crops from the round's folder
import sys,glob,os
from PIL import Image
D=sorted(glob.glob(r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\infallible-poitras-b6490d\tests\e2e\reports\round17-*"))[-1]
o,x0,y0,x1,y1,c=sys.argv[1],*map(int,sys.argv[2:7]); n=sys.argv[7:]
a=[Image.open(os.path.join(D,f+".png")).convert("RGB").crop((x0,y0,x1,y1)) for f in n]; w,h=a[0].size
s=Image.new("RGB",(w*c,h*((len(a)+c-1)//c)))
for i,x in enumerate(a): s.paste(x,(i%c*w,i//c*h))
if s.width>1800: s=s.resize((1800,s.height*1800//s.width))
s.save(r"C:\ForestCopies\mh\%s.png"%o)
