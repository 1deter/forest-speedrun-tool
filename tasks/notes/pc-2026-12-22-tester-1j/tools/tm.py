"""tm.py <tag>: Edit HUD's Timer page and the timer in each look, 1920x1080"""
from wt import *
import subprocess
T=sys.argv[1]; RES(1920,1080); ns=[]
if OPEN()=="True": key(ESC); time.sleep(.6)
def s(l): n=T+"-"+l; S(n,w=1920,wait=.05); ns.append(n)
key(F2); time.sleep(.7); ck(886,28); time.sleep(.7); s("edit"); ck(120,77); time.sleep(.6); s("page")
for l in("PANEL","COMPACT","CLOCK"): R(["setting edit.timer.look "+l,"wait .4"]); s(l)
R(["setting edit.timer.look PANEL"]); key(ESC); time.sleep(.5); key(ESC); time.sleep(.6)
if OPEN()=="True": key(ESC); time.sleep(.5)
print(OPEN()); subprocess.run([sys.executable,"sh.py",T+"_all","2","800"]+ns)
