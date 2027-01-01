import re
from PIL import Image, ImageStat, ImageChops
sb=r.shared("side_by_side"); x=r.shared("replays"); d=r.shared("14_cave_doors"); RU=sb.runner(r); TOG="call %s._clock.TogglePause"%RU
TM="static:UnityEngine.Time"
def lum(n): return [round(v,1) for v in ImageStat.Stat(Image.open(r.folder/(n+".png")).convert("RGB")).mean]
def diff(a,c):
    i=[Image.open(r.folder/(n+".png")).convert("RGB") for n in (a,c)]; return [round(v,2) for v in ImageStat.Stat(ImageChops.difference(*i)).mean]
def st():
    q=g.run("get %s._clock.T"%RU,"get %s._lightBehind"%RU,"get %s timeScale"%TM,"get %s time"%TM,"get static:ForestOverlay.Game.WorldPace Silent",errors_ok=True)
    return dict(zip(("T","behind","scale","time","silent"),[sb.value(y) or y.error for y in q]))
def md(): return [round(float(g.get(TM,q)),4) for q in ("maximumDeltaTime","fixedDeltaTime","timeScale")]
def sh(n):
    a=st(); r.shot(n); show(n,"RGB",lum(n),a); return a
def switches(m): return [l.split("] ",1)[-1][:120] for l in r.said(m).splitlines() if "cave switch at" in l or "Exception" in l or "[Error" in l]
def jump(t,most=9):
    """the jump, then timeScale read every frame or so, in the game's own real time"""
    tr=[]; b0=g.run("get %s realtimeSinceStartup"%TM,"set %s._clock.T %.3f"%(RU,t),"set %s._camSnap true"%RU)[0]; z=float(sb.value(b0)); end=time.time()+most; sil=set()
    while time.time()<end:
        q=g.run(*(["get %s realtimeSinceStartup"%TM,"get %s timeScale"%TM,"get static:ForestOverlay.Game.WorldPace Silent"]*8),errors_ok=True,timeout=30)
        for i in range(0,24,3): tr.append((round(float(sb.value(q[i]))-z,2),float(sb.value(q[i+1])))); sil.add(sb.value(q[i+2]))
        if len(tr)>24 and all(v[1]==0 for v in tr[-16:]) and tr[-1][0]>1: break
    out=[tr[0]]
    for a,c in zip(tr,tr[1:]):
        if a[1]!=c[1]: out.append(c)
    show("scale changes (s after the jump, scale):",out,"last reading",tr[-1],"readings",len(tr),"silent",sil); return tr
import ctypes, sys as _s
from ctypes import wintypes
_s.path.insert(0,str(e2e.ROOT/"scripts")); import sendinput as SI
u=SI.user32; hw=SI._game_window(); o4=r.shared("41_game_options")
def winst(tag):
    a=wintypes.RECT(); u.GetWindowRect(hw,ctypes.byref(a)); st=u.GetWindowLongW(hw,-16)&0xffffffff
    sc=[g.get("static:UnityEngine.Screen",q) for q in ("width","height","fullScreen")]
    show(tag,"rect",(a.left,a.top,a.right,a.bottom),"caption",bool(st&0xC00000==0xC00000),"min",bool(u.IsIconic(hw)),"front",u.GetForegroundWindow()==hw,"Screen",sc,"borderless",g.get(e2e.PLUGIN,g.mod("displaymode")+"._borderless.Value"))
def combo(a,b_):
    u.keybd_event(a,0,0,0); time.sleep(0.08); u.keybd_event(b_,0,0,0); time.sleep(0.08); u.keybd_event(b_,0,2,0); time.sleep(0.08); u.keybd_event(a,0,2,0)
def grab(n):
    if u.GetForegroundWindow()!=hw: show(n,"not in front, no picture"); return
    from PIL import ImageGrab
    r_=wintypes.RECT(); u.GetWindowRect(hw,ctypes.byref(r_)); im=ImageGrab.grab((r_.left,r_.top,r_.right,r_.bottom),all_screens=True); im.resize((im.width//3,im.height//3)).convert("RGB").save(r.folder/(n+".png")); show(r.folder/(n+".png"))
