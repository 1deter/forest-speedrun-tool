"""helpers: R(cmds) bridge, S(name[,crop]) shot -> jpg in shots, si() real input, click(x,y)"""
from nc import *
from PIL import Image
SH=os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))),"shots")
def S(name,crop=None,w=1300,wait=.3,pre=()):
    f=os.path.join(q.DIR,name+".png")
    if os.path.exists(f): os.remove(f)
    R(list(pre)+["wait %s"%wait,"shot "+name]); 
    for _ in range(40):
        try: im=Image.open(f); im.load(); break
        except Exception: time.sleep(.1)
    full=im.size; im=im.convert("RGB")
    if crop: im=im.crop(crop)
    if im.width>w: im=im.resize((w,im.height*w//im.width))
    o=os.path.join(SH,name+".jpg"); im.save(o,quality=85); print("shot",o,full); return full
def click(x,y,b="left"): o=si("click",0,x,y,b).communicate()[0]; print("click",x,y,o.strip()[-80:]) ; time.sleep(.3)
def key(sc,hold=.05,rep=1): si("key",0,sc,hold,rep,.05).wait(); time.sleep(.25)
def hot(sc,sc2):
    a=si("key",0,sc,.5); time.sleep(.2); b=si("key",0,sc2,.05); a.wait(); b.wait(); time.sleep(.2)
ESC="01";ENT="1C"
def G(path): 
    t=R(["get "+path]); m=re.search(r" = (.*?)  \(",t) or re.search(r" = (.*)",t); return m.group(1) if m else t[-300:]
P=lambda: G("player Transform.position")
SC=dict(zip("1234567890-","02 03 04 05 06 07 08 09 0A 0B 0C".split())); SC.update({" ":"39",".":"34",",":"33"}); SC.update(zip("qwertyuiop","10 11 12 13 14 15 16 17 18 19".split())); SC.update(zip("asdfghjkl","1E 1F 20 21 22 23 24 25 26".split())); SC.update(zip("zxcvbnm","2C 2D 2E 2F 30 31 32".split()))
def typ(s):
    for c in s: key(SC[c],.03)
K=1300/2560.
def cl(x,y): click(int(x/K),int(y/K))
def clip(s): S_=S.__class__; import subprocess; subprocess.run(["clip.exe"],input=s.encode("utf-16"),check=True)
LOOK="get camera Transform.eulerAngles"
sys.path.insert(0,W+r"\scripts"); import sendinput as I
def front():
    for _ in range(12):
        if I.game_focused(): break
        I.bring_to_front(); time.sleep(.3)
    if not I.game_focused(): raise SystemExit("no focus")
def dn(c): front(); I.key(int(c,16),False)
def up(c): I.key(int(c,16),True)
def key(c,hold=.05,rep=1):
    for _ in range(rep): dn(c); time.sleep(hold); up(c); time.sleep(.06)
    time.sleep(.12)
def hot(a,b): dn(a); time.sleep(.06); key(b); up(a); time.sleep(.1)
def typ(s):
    for c in s: dn(SC[c]); time.sleep(.03); up(SC[c]); time.sleep(.035)
    time.sleep(.1)
def move(n,dx,dy,iv=.02):
    front()
    for _ in range(n): I.mouse(dx,dy,0,1); time.sleep(iv)
def OPEN(): return G("BepInEx_Manager OverlayPlugin._host._modules[mainwindow].PanelOpen")
def at(l): print(l,P(),V(R([LOOK]),"eulerAngles"),"open",OPEN())
def RES(w,h): R(["call static:UnityEngine.Screen SetResolution %d %d false"%(w,h),"wait 1.5"])
def click(x,y,b="left"):
    front(); I.point_at(int(x),int(y)); time.sleep(.08)
    d,u=((2,4) if b=="left" else (8,16)); I.mouse(0,0,0,d); time.sleep(.05); I.mouse(0,0,0,u); time.sleep(.25)
# --- pointer guard: old Unity's "Locked" does not put the pointer back, so a turn walked it off the window
import win as _win
from ctypes import wintypes as _w
import ctypes as _c
_u=_c.windll.user32
def _mine():
    h=_u.GetForegroundWindow(); return _win.info(h) if I.game_focused() else None
def centre():
    front(); i=_mine()
    if not i: raise SystemExit("guard: no focus")
    _u.SetCursorPos((i[2]+i[4])//2,(i[3]+i[5])//2)
def safe():
    """raises unless my game has the focus and its window is under the pointer"""
    front(); i=_mine(); c=_w.POINT(); _u.GetCursorPos(_c.byref(c)); h=_u.GetAncestor(_u.WindowFromPoint(c),2)
    if not i or _win.info(h)[0]!=i[0] or not (i[2]<=c.x<i[4] and i[3]<=c.y<i[5]): raise SystemExit("guard: pointer at %d,%d is over %s"%(c.x,c.y,_win.info(h)[:2]))
def move(n,dx,dy,iv=.02):
    centre(); time.sleep(.03)
    for k in range(n): I.mouse(dx,dy,0,1); time.sleep(iv); (k%4==3) and (centre(),time.sleep(.005))
    centre()
def click(x,y,b="left"):
    front(); I.point_at(int(x),int(y)); time.sleep(.08); safe()
    d,u=((2,4) if b=="left" else (8,16)); I.mouse(0,0,0,d); time.sleep(.05); I.mouse(0,0,0,u); time.sleep(.25)
def fire(h=.08): centre(); safe(); I.mouse(0,0,0,2); time.sleep(h); I.mouse(0,0,0,4)
