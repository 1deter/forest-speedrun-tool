from h import *
from sheet2 import grid
from hv2 import pt
R(["tab close","wait .4"]); key(ESC); time.sleep(1.2); click(300,693); time.sleep(7)
n=[]
for w,hh in((1920,1080),(2560,1440),(2560,1664)):
    RES(w,hh); R(["wait .5"]); key("3C"); time.sleep(.8); pt(w*.7,hh*.9); m="bx_%d"%hh; S(m,None,1920); n.append(m)
    if hh!=1664: key("3C"); time.sleep(.5)
grid(n,"bx_all",2,950)
