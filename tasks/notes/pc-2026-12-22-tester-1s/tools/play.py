"""play.py <pid>: presses Play! in the launcher of that game"""
import ctypes,sys,win
from ctypes import wintypes as w
u=ctypes.windll.user32; PID=int(sys.argv[1]); C=[]
T=ctypes.WINFUNCTYPE(ctypes.c_bool,w.HWND,w.LPARAM)
def ch(h,l):
    if win.txt(h).startswith("Play"): C.append(h)
    return True
def top(h,l):
    d=w.DWORD(); u.GetWindowThreadProcessId(h,ctypes.byref(d))
    if d.value==PID: u.EnumChildWindows(h,T(ch),0)
    return True
u.EnumWindows(T(top),0); print([win.txt(h) for h in C]); [u.PostMessageW(h,0xF5,0,0) for h in C[:1]]
