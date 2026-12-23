"""rb.py: replay bar helpers; M = the module, st() = time, clock T, paused, speed, alpha"""
from h import *
M="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"
Q=["get static:UnityEngine.Time realtimeSinceStartup","get %s._clock.T"%M,"get %s._clock.Paused"%M,"get %s._clock.Speed"%M,"get %s._barAlpha"%M,"get %s._cursorFree"%M]
def st():
    t=R(Q); v=re.findall(r" = (\S+)",t); return v
def watch(sec,iv=.15,show=True):
    """prints alpha changes for sec seconds"""
    t0=time.time(); last=None; out=[]
    while time.time()-t0<sec:
        v=st()
        if len(v)<5: out.append((round(time.time()-t0,1),v)); time.sleep(.3); continue
        a=float(v[4]); k=0 if a<=0 else 1 if a>=1 else .5
        if k!=last: out.append((round(time.time()-t0,2),"alpha %.2f T %s paused %s x%s"%(a,v[1],v[2],v[3]))); last=k
        time.sleep(iv)
    if show: [print("   ",*o) for o in out]
    return out
import ctypes as _ct
def arrow(vk,shift=False):
    front(); u=_ct.windll.user32; sc=u.MapVirtualKeyW(vk,0)
    if shift: u.keybd_event(0x10,0x2A,0,0); time.sleep(.05)
    u.keybd_event(vk,sc,1,0); time.sleep(.06); u.keybd_event(vk,sc,3,0)
    if shift: time.sleep(.05); u.keybd_event(0x10,0x2A,2,0)
    time.sleep(.1)
EXTRA={"split":"get %s._replaySplitsCfg.Value"%M,"inp":"get %s._replayInputsCfg.Value"%M,"act":"get %s._replayActionsCfg.Value"%M,"view":"get %s._view"%M}
def more(): return re.findall(r" = (\S+)",R(list(EXTRA.values())))
def state(): v=st(); return "T %s paused %s x%s alpha %s"%tuple(v[1:5])+" free %s"%v[5]
