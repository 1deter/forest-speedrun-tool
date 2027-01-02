"""sheet.py <out> <cols> <width> <x0,y0,x1,y1 in parts or -> <name>...: a contact sheet of the hands' pictures"""
import sys,glob
from PIL import Image
o,c,w,box=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]),sys.argv[4]; I=[]
for n in sys.argv[5:]:
    f=sorted(glob.glob("tests/e2e/reports/**/%s.png"%n,recursive=True))[-1]; i=Image.open(f).convert("RGB")
    if box!="-":
        b=[float(v) for v in box.split(",")]; i=i.crop((int(b[0]*i.width),int(b[1]*i.height),int(b[2]*i.width),int(b[3]*i.height)))
    I.append(i.resize((w,int(i.height*w/i.width)),Image.LANCZOS))
h=max(i.height for i in I)+4; s=Image.new("RGB",((w+4)*c,h*((len(I)+c-1)//c)),"white")
for k,i in enumerate(I): s.paste(i,(k%c*(w+4),k//c*h))
s.save(o,quality=82); print(o,s.size)
