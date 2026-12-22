"""mashot.py <prefix>: PrintWindow pictures of every visible window of ModAPI.exe in t39 (no input, no focus)"""
import click,ctypes as C,ctypes.wintypes as W,sys
from PIL import Image
import win
u=click.u;g=win.g;L=[]
@C.WINFUNCTYPE(W.BOOL,W.HWND,W.LPARAM)
def f(h,_):
    p=W.DWORD();u.GetWindowThreadProcessId(h,C.byref(p))
    if u.IsWindowVisible(h) and click.exe(p.value).lower().startswith(r"c:\forestcopies\t39\modapi"):L.append(h)
    return True
u.EnumWindows(f,0)
for i,h in enumerate(L):
    r=W.RECT();u.GetWindowRect(h,C.byref(r));w,t=r.right-r.left,r.bottom-r.top
    if w<50 or t<50: continue
    d=u.GetDC(h);m=g.CreateCompatibleDC(d);b=g.CreateCompatibleBitmap(d,w,t);g.SelectObject(m,b);u.PrintWindow(h,m,2)
    s=C.create_string_buffer(w*t*4);g.GetBitmapBits(b,len(s),s);o=r"C:\ForestCopies\t39\out\%s-%d.jpg"%(sys.argv[1],i)
    Image.frombuffer("RGB",(w,t),s,"raw","BGRX",0,1).save(o,quality=88);print(o,w,t)
