from h import *
import ctypes; from ctypes import wintypes as w
u=I.user32; hw=I._game_window(); front()
def r(f,*a):
    x=w.RECT(); f(*a,ctypes.byref(x)); return (x.left,x.top,x.right,x.bottom)
print("win",r(u.GetWindowRect,hw),"client",r(u.GetClientRect,hw),"clip",r(u.GetClipCursor),"scr",u.GetSystemMetrics(0),u.GetSystemMetrics(1),"dpi",u.GetDpiForWindow(hw))
u.SetCursorPos(1182,738); p=w.POINT(); u.GetCursorPos(ctypes.byref(p)); print(p.x,p.y)
