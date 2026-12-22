"""grab.py <name> [x,y ...]: desktop grab of the game's window; optional clicks at 960-wide coordinates first"""
import sys,time,os
from nc import *
sys.path.insert(0,W+r"\scripts"); import sendinput as I
from PIL import ImageGrab
import ctypes
from ctypes import wintypes as w
def front():
    if not I.game_focused(): I.bring_to_front(); time.sleep(.3)
def key(c): front(); I.key(int(c,16),False); time.sleep(.05); I.key(int(c,16),True); time.sleep(.3)
def rect():
    u=ctypes.windll.user32; h=u.GetForegroundWindow(); r=w.RECT(); u.GetClientRect(h,ctypes.byref(r)); p=w.POINT(0,0); u.ClientToScreen(h,ctypes.byref(p)); return p.x,p.y,p.x+r.right,p.y+r.bottom
def grab(n): front(); im=ImageGrab.grab(rect(),all_screens=True); im=im.resize((960,im.height*960//im.width)); im.save(r"..\shots\%s.jpg"%n,quality=85); print(n,rect())
n=sys.argv[1]; front()
for i,a in enumerate(sys.argv[2:]):
    if a.startswith("w:"): time.sleep(float(a[2:])); continue
    if a.startswith("key:"): key(a[4:])
    else:
        x,y=[float(v) for v in a.split(",")]; r=rect(); k=(r[2]-r[0])/960.; I.point_at(int(x*k),int(y*k)); time.sleep(.1); I.mouse(0,0,0,2); time.sleep(.05); I.mouse(0,0,0,4)
    time.sleep(.7); grab(n+str(i))
if len(sys.argv)==2: grab(n)
