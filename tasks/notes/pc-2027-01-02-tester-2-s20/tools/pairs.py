"""pairs.py <out.jpg> <cols> <width> <png names...>: a sheet of this round's pictures, by the newest report folder that has them"""
import sys,glob,os
from PIL import Image
out,cols,w=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]); a=[]
for n in sys.argv[4:]:
    p=max(glob.glob("tests/e2e/reports/round35-20270102-*/%s.png"%n,recursive=True),key=os.path.getmtime); i=Image.open(p).convert("RGB"); a.append(i.resize((w,i.height*w//i.width),Image.LANCZOS))
h=a[0].height; s=Image.new("RGB",((w+4)*cols,(h+4)*((len(a)+cols-1)//cols)),"white")
for k,i in enumerate(a): s.paste(i,(k%cols*(w+4),k//cols*(h+4)))
s.save("tasks/notes/pc-2027-01-02-tester-2-s20/"+out,quality=82)
