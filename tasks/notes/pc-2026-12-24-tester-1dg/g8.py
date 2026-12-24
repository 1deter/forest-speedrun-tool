from hold import *
import ctypes as _ct
exec(re.search(r"def arrow.*?(?=\n\S)",open("rbar.py").read()+"\nz",re.S).group(0))
def vs(): return G("static:UnityEngine.QualitySettings vSyncCount")
p=pos()
for _ in range(4): arrow(0x26)
sh("q0")
for _ in range(3):
    arrow(0x28); time.sleep(.15)
sh("q1"); print("vsync",vs())
ty("hud speed","q2"); dn(ENT); t=time.time(); time.sleep(.4)
while time.time()-t<1.5: I.key(0x1C,False); time.sleep(.033)
sh("q3"); up(ENT); time.sleep(.4); sh("q4"); st("enter let go"); print("vsync",vs())
key(ENT); time.sleep(.4); sh("q5"); print("next enter vsync",vs())
said(p,r"ommand line:|xception|PauseEntry"); sheet("G8",c=3,w=900)
