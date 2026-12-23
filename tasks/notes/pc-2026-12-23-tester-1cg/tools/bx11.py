from h import *
from hv2 import pt
import subprocess
key("3C"); time.sleep(.5); key(ESC); time.sleep(1.2); click(400,1068); time.sleep(7); key("3C"); time.sleep(.8)
# header "Online" of the box at 1664: (322..,928-616)*2560/950
x,y=int(500*2560/950),784; I.point_at(x,y); time.sleep(.15); safe(); I.mouse(0,0,0,2); time.sleep(.1)
for k in range(1,16): I.point_at(x+k*30,y-k*20); time.sleep(.03)
time.sleep(.1); I.mouse(0,0,0,4); time.sleep(.4); S("bz0",None,1920)
subprocess.run([sys.executable,"load.py","1"],capture_output=True); S("bz1",None,1920)
from sheet2 import grid
grid(["bz0","bz1"],"bz_all",2,640)
