from h import *
from hv2 import pt
from sheet2 import grid
import subprocess
load=lambda: subprocess.run([sys.executable,"load.py","1"],capture_output=True,text=True)
load(); S("by0",None,1920); print("open after load",OPEN())
if "True" not in str(OPEN()): key("3C"); time.sleep(.8); S("by0",None,1920)
key("3C"); time.sleep(.5); key(ESC); time.sleep(1.2); S("by1",None,1920); click(300*2560/1920,693*1664/1080+0); time.sleep(7); S("by2",None,1920)
