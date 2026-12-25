from st import *
import io,contextlib
cur=26
for y in (300,540,700,800,900,1010,26):
    with contextlib.redirect_stdout(io.StringIO()): go("q",["c:1770,56","w:1","d:960,%d,960,%d"%(cur,y),"w:.4","g:e","k:01","w:1.2","g:m"]) 
    r=[]
    for n in("qe","qm"):
        a=Image.open(SH+"/"+n+"_f.png").convert("L").crop((880,max(0,y-12),1040,min(1080,y+14))); d=list(a.getdata()); r.append(sum(1 for v in d if v>235))
    print("box at y=%d: white pixels in Edit HUD %d, over the menu %d"%(y,*r),flush=True); cur=y
