from h import *
from hv2 import pt
from sheet2 import grid
from rbar import arrow
k=1920/1300.
C=(90,600,860,800)
def s(n,c=C): S(n,c,1300,.25)
pt(400*k,506*k); s("o1a")
front(); I.point_at(int(500*k),int(506*k)); time.sleep(.1); I.mouse(0,0,0,2); time.sleep(.1)
for x in range(500,398,-10): I.point_at(int(x*k),int(506*k)); time.sleep(.02)
time.sleep(.2); s("o1b"); I.mouse(0,0,0,4); time.sleep(.2)
pt(900*k,600*k); s("o1c")
click(440*k,188*k); time.sleep(.5); S("o1d",(90,240,860,800),1300); key("01"); time.sleep(.3); pt(900*k,620*k); s("o1e")
for i in range(3): arrow(0x28)
time.sleep(.3); S("o1f",(90,240,860,800),1300)
for i in range(5): arrow(0x28)
time.sleep(.3); S("o1g",(90,240,860,800),1300)
arrow(0x25); arrow(0x25); time.sleep(.2); S("o1h",(90,240,860,800),1300)
arrow(0x27); arrow(0x27); time.sleep(.2); S("o1i",(90,240,860,800),1300)
grid(["o1a","o1b","o1c","o1e"],"O1",2,800); grid(["o1d","o1f","o1g","o1h","o1i"],"O2",3,620)
