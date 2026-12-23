"""brs.py <name>: picture of the front LibreWolf window only"""
import ctypes,sys,win,time
from ctypes import wintypes as w
from PIL import ImageGrab
u=win.u; L=[]
@ctypes.WINFUNCTYPE(ctypes.c_bool,w.HWND,w.LPARAM)
def cb(h,l):
    if u.IsWindowVisible(h) and "LibreWolf" in win.txt(h): L.append(h)
    return True
u.EnumWindows(cb,0); print([win.info(h) for h in L])
h=L[0]; u.SetForegroundWindow(h); time.sleep(.8); r=w.RECT(); u.GetWindowRect(h,ctypes.byref(r)); f=u.GetForegroundWindow(); print("front is it",f==h)
if f==h: im=ImageGrab.grab((r.left,r.top,r.right,r.bottom)); im.thumbnail((1200,1200)); im.convert("RGB").save("../shots/%s.jpg"%sys.argv[1],quality=85)
