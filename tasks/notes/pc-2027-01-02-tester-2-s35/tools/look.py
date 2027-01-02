# look.py out name...: the newest pictures of these names, side by side
import glob,os,sys
from PIL import Image
n=sys.argv[2:]; o=Image.new("RGB",(700*min(2,len(n)),394*((len(n)+1)//2)))
for k,q in enumerate(n):
    p=max(glob.glob('tests/e2e/reports/**/'+q+'.png',recursive=True),key=os.path.getmtime); o.paste(Image.open(p).convert("RGB").resize((700,394)),(k%2*700,k//2*394))
o.save("C:/ForestCopies/s35-%s.jpg"%sys.argv[1],quality=80)
