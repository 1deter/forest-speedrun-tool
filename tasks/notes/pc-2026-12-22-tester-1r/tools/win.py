"""win.py: where each Forest window is, the focus, cursor, clip, screens"""
import ctypes,sys
from ctypes import wintypes as w
u=ctypes.windll.user32
try: ctypes.windll.shcore.SetProcessDpiAwareness(2)
except Exception: pass
def txt(h): b=ctypes.create_unicode_buffer(200); u.GetWindowTextW(h,b,200); return b.value
def info(h):
    r=w.RECT(); u.GetClientRect(h,ctypes.byref(r)); p=w.POINT(0,0); u.ClientToScreen(h,ctypes.byref(p)); d=w.DWORD(); u.GetWindowThreadProcessId(h,ctypes.byref(d)); return (d.value,txt(h)[:40],p.x,p.y,p.x+r.right,p.y+r.bottom,"min" if u.IsIconic(h) else "")
L=[]
@ctypes.WINFUNCTYPE(ctypes.c_bool,w.HWND,w.LPARAM)
def cb(h,l):
    if u.IsWindowVisible(h) and txt(h): L.append(info(h))
    return True
def main():
    u.EnumWindows(cb,0)
    print("front",info(u.GetForegroundWindow())); c=w.POINT(); u.GetCursorPos(ctypes.byref(c)); r=w.RECT(); u.GetClipCursor(ctypes.byref(r)); print("cursor",c.x,c.y,"clip",r.left,r.top,r.right,r.bottom)
    print("primary",u.GetSystemMetrics(0),u.GetSystemMetrics(1),"virtual",[u.GetSystemMetrics(i) for i in(76,77,78,79)])
    for x in L[:14]: print(" z",x)
if __name__=="__main__": main()
