"""meas.py y0 y1 names..: runs of lit columns in a row band: groups (x0-x1,max brightness) split at gaps >= G"""
import sys
from PIL import Image
from h import SH
import os
def groups(n,y0,y1,G=9,x0=0,x1=None,th=45):
    im=Image.open(os.path.join(SH,n+"_f.png")).convert("L"); x1=x1 or im.width; c=im.crop((x0,y0,x1,y1)); px=c.load(); col=[max(px[x,y] for y in range(c.height)) for x in range(c.width)]
    o=[];s=None;last=None
    for x,v in enumerate(col):
        if v>th:
            if s is None: s=x;m=v
            elif x-last>G: o.append((s+x0,last+x0,m)); s=x;m=v
            m=max(m,v); last=x
    if s is not None: o.append((s+x0,last+x0,m))
    return o
if __name__=="__main__":
    for n in sys.argv[3:]: print(n,groups(n,int(sys.argv[1]),int(sys.argv[2]),12))
