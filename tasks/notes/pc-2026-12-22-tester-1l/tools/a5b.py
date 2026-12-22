from wt import *
import subprocess
n=[]
def s(k): S("a5-"+k,w=960,wait=.05); n.append("a5-"+k)
R(["restart zzt153","wait 1"]); key(F2); time.sleep(.6)
if not has_watch(): ck(630,206); time.sleep(.4)
p=pos(); ck(800,510); time.sleep(9.5); key("39"); time.sleep(.4); s("chase")
key("2F"); time.sleep(.7); s("first"); key("2F"); time.sleep(.7); s("top")
print(R(["find ForestOverlay_Building"])[-600:])
key(ESC); time.sleep(1.5); s("esc")
for l,k in(("tab","0F"),):
    key(k); time.sleep(1.2); s("inv"); key(k); time.sleep(1.2)
# edit hud
key("35"); time.sleep(.8); s("slash"); ck(42,210); time.sleep(.7); s("edithud"); key(ESC); time.sleep(.7); s("esc1"); print("open",OPEN())
if OPEN()=="True": key(ESC); time.sleep(.6)
key(F2); time.sleep(.8); s("F2"); R(["tab 100%","wait .6"]); s("hundred")
subprocess.run([sys.executable,"sh.py","a5_all","3","760"]+n); print("\n".join(x[:160] for x in log(p,"xception|Error|unknown tab")))
