"""win.py <out.jpg>: a picture of copy 2's own window (PrintWindow, no focus change)"""
import click,ctypes as C,ctypes.wintypes as W,sys
from PIL import Image
u=click.u; g=C.WinDLL("gdi32"); 
for f,r,a in ((u.GetDC,W.HDC,[W.HWND]),(g.CreateCompatibleDC,W.HDC,[W.HDC]),(g.CreateCompatibleBitmap,W.HBITMAP,[W.HDC,C.c_int,C.c_int]),(g.SelectObject,W.HGDIOBJ,[W.HDC,W.HGDIOBJ])): f.restype=r; f.argtypes=a
u.PrintWindow.argtypes=[W.HWND,W.HDC,W.UINT]; g.GetBitmapBits.argtypes=[W.HBITMAP,W.LONG,C.c_void_p]
def shot(out):
    h,p=click.window(); r=W.RECT(); u.GetClientRect(h,C.byref(r)); w,t=r.right,r.bottom
    d=u.GetDC(h); m=g.CreateCompatibleDC(d); b=g.CreateCompatibleBitmap(d,w,t); g.SelectObject(m,b); ok=u.PrintWindow(h,m,3)
    s=C.create_string_buffer(w*t*4); g.GetBitmapBits(b,len(s),s); Image.frombuffer("RGB",(w,t),s,"raw","BGRX",0,1).save(out,quality=88); print(ok,w,t,"pid",p)
if __name__=="__main__": shot(sys.argv[1])
