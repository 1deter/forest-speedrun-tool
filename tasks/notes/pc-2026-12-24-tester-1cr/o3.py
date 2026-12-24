from h import *
from hv2 import pt
from sheet2 import grid
C=(90,240,860,800)
click(190,632); time.sleep(.9); pt(1330,900)
def st(n,*c):
    if c: R(list(c)+["wait .3"])
    S(n,C,1300,.1)
    t=R(["get static:UICamera selectedObject","get static:UICamera hoveredObject","get static:UICamera controllerNavigationObject","get static:UICamera currentScheme"])
    print(n,[l for l in t.splitlines() if " = " in l or "error" in l])
st("r0"); 
for i in range(1,5): st("r%d"%i,"axis Vertical -1 0.2")
for i in range(5,9): st("r%d"%i,"axis Vertical 1 0.2")
grid(["r%d"%i for i in range(9)],"R1",3,620)
