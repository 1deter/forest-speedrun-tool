"""rules.py <tag> <shot|ref..>: the finish screen's three rules (under the title, under the headings, over the summary lines): pixel rows brighter than both neighbours across the panel. Panel of a run that is no best."""
import sys,numpy as np
from PIL import Image
B=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\bridge"; tag=sys.argv[1]
bad=0
for r in sys.argv[2:]:
    im=np.asarray(Image.open("%s\\%s%s.png"%(B,tag,r)).convert("L")).astype(int); H,W=im.shape
    f=H/1080 if r[0]=="r" else 1080/int(r); x0=(W/f-640)/2; out=[]
    # free of text: between the names and the numbers
    a,b=int((x0+140)*f),int((x0+400)*f)
    for nm,y0,y1 in(("title",222,240),("headings",338,352),("row1",368,386),("summary",400,418)):
        s=im[int(y0*f)-2:int(y1*f)+3,a:b]; d=np.minimum(s[1:-1]-s[:-2],s[1:-1]-s[2:]); frac=(d>=4).mean(axis=1); 
        d2=np.minimum(s[1:-2]-s[:-3],s[2:-1]-s[3:]); frac2=(d2>=4).mean(axis=1)
        k=max(frac.max(),frac2.max()); out.append("%s %s(%.2f)"%(nm,"yes" if k>.6 else "NO",k)); bad+=k<=.6
    print("%-6s %.3f "%(r,f)," ".join(out))
print("missing",bad)
