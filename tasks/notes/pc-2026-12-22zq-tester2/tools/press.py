"""press.py x y: as post.py, with the pointer put over ModAPI's button for the moment of the posted click, then put back"""
import sys,post0,click,ctypes as C,ctypes.wintypes as W,time
u=click.u;click.alone_free();h=post0.win();x,y=map(int,sys.argv[1:3]);r=W.RECT();u.GetWindowRect(h,C.byref(r))
sx,sy=r.left+x,r.top+y;p=W.POINT(sx,sy);u.ScreenToClient(h,C.byref(p));o=W.POINT();u.GetCursorPos(C.byref(o))
u.WindowFromPoint.argtypes=[W.POINT];u.WindowFromPoint.restype=W.HWND
u.SetWindowPos.argtypes=[W.HWND,W.HWND,C.c_int,C.c_int,C.c_int,C.c_int,W.UINT];u.SetWindowPos(h,-1,0,0,0,0,0x13);time.sleep(.2)
print("window under the point is ModAPI's:",u.WindowFromPoint(W.POINT(sx,sy))==h)
u.SetWindowPos.argtypes=[W.HWND,W.HWND,C.c_int,C.c_int,C.c_int,C.c_int,W.UINT]
u.SetCursorPos(sx,sy);time.sleep(.15);
if u.WindowFromPoint(W.POINT(sx,sy))==h: u.mouse_event(2,0,0,0,0);time.sleep(.08);u.mouse_event(4,0,0,0,0);time.sleep(.25);print('clicked')
u.SetCursorPos(o.x,o.y)
u.SetWindowPos(h,-2,0,0,0,0,0x13)
