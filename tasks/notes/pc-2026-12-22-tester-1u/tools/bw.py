"""bw.py <tag> [seconds] : WATCH the newest zzbm run, window grabs, each beside the replay's clock"""
from z import *
import threading,ctypes
from PIL import ImageGrab
from ctypes import wintypes as w
PR="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"; CK=PR+"._clock"
def rect(): i=_mine(); return i[2:6]
from h import _mine
class Grab:
    def __init__(s): s.F=[]; s.stop=False; s.th=threading.Thread(target=s.run,args=(rect(),),daemon=True); s.th.start()
    def run(s,bb):
        while not s.stop:
            t=time.time(); im=ImageGrab.grab(bb,all_screens=True).resize((960,540)); s.F.append((t,im)); time.sleep(max(0,.07-(time.time()-t)))
    def end(s,tag,off):
        s.stop=True; s.th.join(); d=r"..\fr\%s"%tag; os.makedirs(d,exist_ok=True)
        for f in os.listdir(d): os.remove(os.path.join(d,f))
        for t,im in s.F: im.save(r"%s\%07.3f.jpg"%(d,t-off),quality=85)
def clk(): a=time.time(); v=float(G(CK+".T")); return v,(a+time.time())/2
def won(spot="zzbm"):
    if G(PR+"._camOn")=="True": key(ESC); time.sleep(1.2)
    R(["select "+spot,"restart "+spot,"wait .8"]); p=os.path.getsize(q.LOG); R(["call %s.ToggleReplayCamera"%PR]); t0=time.time()
    while not log(p,"Replay camera: on") and time.time()-t0<20 and not log(p,"REPLAY NOT|not started|refused"): time.sleep(.1)
    assert G(PR+"._camOn")=="True","replay not on"; centre(); return p
STATE=["get player Transform.position","get %s Stats.Health"%LP,"get static:Cheats GodMode"]
if __name__=="__main__":
    TAG=sys.argv[1]; print(re.findall(r" = (.*?)  ",R(STATE))); p=won(); g=Grab(); time.sleep(1); v,t=clk(); time.sleep(float(sys.argv[2])-1); v2,t2=clk(); print("clock",v,v2,"rate %.3f"%((v2-v)/(t2-t))); g.end(TAG,t-v)
    print(len(g.F),"frames"); print(re.findall(r" = (.*?)  ",R(STATE))); print("\n".join(x[:420] for x in log(p,"Replay|xception|rror")))
