"""the system cursor as Windows has it now"""
import ctypes as c; from ctypes import wintypes as w
class CI(c.Structure): _fields_=[("s",w.DWORD),("f",w.DWORD),("h",c.c_void_p),("p",w.POINT)]
i=CI(); i.s=c.sizeof(i); c.windll.user32.GetCursorInfo(c.byref(i)); print("flags",i.f,"handle",hex(i.h or 0),"at",i.p.x,i.p.y,"arrow",hex(c.windll.user32.LoadCursorW(None,32512) or 0))
u=c.windll.user32; u.GetForegroundWindow.restype=c.c_void_p; b=c.create_unicode_buffer(200); u.GetWindowTextW(c.c_void_p(u.GetForegroundWindow()),b,200); print("front:",b.value)
p=w.DWORD(); u.GetWindowThreadProcessId(c.c_void_p(u.GetForegroundWindow()),c.byref(p)); print("pid",p.value)
g=c.windll.gdi32
for f in ("GetDC","CreateCompatibleDC","CreateDIBSection","SelectObject"): getattr(u if f=="GetDC" else g,f).restype=c.c_void_p
class BH(c.Structure): _fields_=[("a",w.DWORD),("w",w.LONG),("h",w.LONG),("pl",w.WORD),("bc",w.WORD),("co",w.DWORD),("si",w.DWORD),("x",w.LONG),("y",w.LONG),("u",w.DWORD),("i",w.DWORD)]
import sys
N=128; h=BH(40,N,-N,1,32,0,0,0,0,0,0); bits=c.c_void_p(); d=g.CreateCompatibleDC(None); m=g.CreateDIBSection(c.c_void_p(d),c.byref(h),0,c.byref(bits),None,0); g.SelectObject(c.c_void_p(d),c.c_void_p(m)); c.memset(bits,0x60,N*N*4); u.DrawIconEx(c.c_void_p(d),0,0,c.c_void_p(i.h),0,0,0,None,3)
class II(c.Structure): _fields_=[("ic",w.BOOL),("x",w.DWORD),("y",w.DWORD),("m",c.c_void_p),("c",c.c_void_p)]
q=II(); u.GetIconInfo(c.c_void_p(i.h),c.byref(q)); print("hotspot",q.x,q.y)
from PIL import Image; Image.frombuffer("RGB",(N,N),c.string_at(bits,N*N*4),"raw","BGRX",0,1).save(sys.argv[1])
