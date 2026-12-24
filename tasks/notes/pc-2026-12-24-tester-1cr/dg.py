from q01 import *
from sheet2 import grid
IN=I
import sendinput as I
def drag(x0,y0,x1,y1,alt=False,n=14):
    front(); I.point_at(int(x0),int(y0)); time.sleep(.12)
    if alt: dn("38")
    I.mouse(0,0,0,2); time.sleep(.08)
    for i in range(1,n+1): I.point_at(int(x0+(x1-x0)*i/n),int(y0+(y1-y0)*i/n)); time.sleep(.015)
    time.sleep(.08); I.mouse(0,0,0,4); time.sleep(.15)
    if alt: up("38")
CFG="/c/Program Files (x86)/Steam/steamapps/common/The Forest/BepInEx/config/com.deter.forestoverlay.cfg".replace("/c/","C:/",1)
def cv(): 
    t=open(CFG,encoding="utf-8").read(); return {k:re.search(r"(?m)^%s = (\S+)"%k,t).group(1) for k in "PanelX PanelY PanelWidth ResultsX ResultsY ResultsWidth".split()}
def sh(tag,*sizes):
    o=[]
    for a in sizes:
        RES(*a); pt(a[0]*.5,a[1]*.66); n="%s_%d"%(tag,a[0]); S(n,None,1300,.15); o.append(n)
    return o
if __name__=="__main__":
    RES(1920,1080)
    drag(1600,250,1600-671,250+230); drag(983,342,960,342); drag(1279,735,960,700)
    print(cv()); o=sh("mid",(1920,1080),(1440,1080),(1024,768)); grid(o,"MID",3,640)
