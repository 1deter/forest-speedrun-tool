"""x_loc.py <tag> : the boxes that differ most (on/off), at 3x, on | off"""
import sys,numpy as np
from PIL import Image
O="C:/ForestCopies/t73/shots/t816/"; t=sys.argv[1]; A,B,C=[Image.open(O+t+"_%s.png"%k).convert("RGB") for k in("on1","off","on2")]
a,b=[np.asarray(x).astype(int) for x in(A,B)]; d=np.abs(a-b).max(2); d[790:1060,1610:1880]=0; d[960:1020,40:620]=0; d[:40,:460]=0
m=(d>12); H,W=m.shape; bs=120; g=m[:H//bs*bs,:W//bs*bs].reshape(H//bs,bs,W//bs,bs).sum((1,3)); print("px",m.sum(),"blocks hit",(g>8).sum(),"of",g.size)
S=Image.new("RGB",(4*2*240,2*250)); 
for i,k in enumerate(np.argsort(-g.ravel())[:8]):
    y,x=divmod(int(k),g.shape[1]); print((x*bs,y*bs),g[y,x],"mean change",(b-a)[y*bs:y*bs+bs,x*bs:x*bs+bs][m[y*bs:y*bs+bs,x*bs:x*bs+bs]].mean(0).round(1))
    for j,I in enumerate((A,B)): S.paste(I.crop((x*bs,y*bs,x*bs+bs,y*bs+bs)).resize((236,236),Image.LANCZOS),(i%4*480+j*240,i//4*250))
S.save(O+"loc.jpg",quality=90)
