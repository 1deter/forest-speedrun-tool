"""drag2.py <tag> [scale]: the code box dragged to 7 heights, then to the right edge, top and bottom; at each its white pixels in EDIT HUD and over the F2 menu, same screen place, and a sheet of both crops. Starts and ends with the F2 menu open."""
from st import *
from h import _mine
import io,contextlib
from PIL import ImageDraw
T=sys.argv[1]; front(); i=_mine(); W,H=i[2:4] and (i[4]-i[2],i[5]-i[3]); s=float(sys.argv[2]) if len(sys.argv)>2 else H/1080.
EX,EY=[int(v) for v in os.environ.get("EDIT","%d,%d"%(W*1770/1920,H*56/1080)).split(",")]
hw=int(85*s); hh=int(23*s); Y=lambda v:int(round(v*H/1080.)); y0=int(float(os.environ.get("Y0",26*s))); cur=(W//2,y0)
P=[("26",(W//2,y0))]+[(str(v),(W//2,Y(v))) for v in(300,540,700,800,900,1010)]+[("right, top",(W-2,y0)),("right, very bottom",(W-2,H-2))]
if os.environ.get("ONLY"): P=[P[int(k)] for k in os.environ["ONLY"].split(",")]
o=Image.new("RGB",(1240,len(P)*150),(60,0,60)); D=ImageDraw.Draw(o)
def cen(p): return (min(max(p[0],hw),W-hw),min(max(p[1],hh-int(1*s)),H-hh))
def cap(f,c): return Image.open(SH+"/"+f+"_f.png").convert("RGB").crop((c[0]-hw-int(25*s),max(0,c[1]-int(40*s)),c[0]+hw+int(25*s),min(H,c[1]+int(40*s))))
def white(im): return sum(1 for v in im.convert("L").getdata() if v>235)
for n,(name,p) in enumerate(P+[("back",(W//2,y0))]):
    with contextlib.redirect_stdout(io.StringIO()): go(T+"q",["c:%d,%d"%(EX,EY),"w:.8"]+(["d:%d,%d,%d,%d"%(cur+p)] if p!=cur else [])+["h:%d,%d"%(W//4,H//2),"w:.3","g:e","k:01","w:1","g:m"])
    c=cen(p); cur=c
    if name=="back": print("back at the usual place"); break
    A=[cap(T+"q"+k,c) for k in "em"]; print("%-20s box at %s: white in EDIT HUD %d, over the menu %d"%(name,c,white(A[0]),white(A[1])),flush=True)
    for k,a in enumerate(A): r=min(480/a.width,140/a.height); a=a.resize((int(a.width*r),int(a.height*r)),Image.LANCZOS); o.paste(a,(200+k*510,n*150))
    D.text((5,n*150+60),"%s\n%s"%(name,c),fill=(255,255,255))
    for k in "em": os.replace(SH+"/"+T+"q"+k+".jpg",SH+"/%s_%d%s.jpg"%(T,n,k))
o.save(SH+"/"+T+"_sheet.jpg",quality=88)
