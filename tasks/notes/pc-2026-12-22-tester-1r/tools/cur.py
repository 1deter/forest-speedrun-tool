from z import *
import ctypes,win
from ctypes import wintypes as w
u=ctypes.windll.user32
def cp(): c=w.POINT(); u.GetCursorPos(ctypes.byref(c)); return c.x,c.y
def under(): c=w.POINT(); u.GetCursorPos(ctypes.byref(c)); h=u.GetAncestor(u.WindowFromPoint(c),2); return win.info(h)[:2]
front(); time.sleep(.3); a=V(R([LOOK]),"eulerAngles"); print("start",cp(),a)
o=[]
for _ in range(12): I.mouse(-60,0,0,1); time.sleep(.02); o.append(cp())
print(o,under()); time.sleep(.3); print("later",cp(),under(),V(R([LOOK]),"eulerAngles"),"focus",I.game_focused())
