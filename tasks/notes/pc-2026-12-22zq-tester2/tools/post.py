"""post.py x y: a click POSTED to ModAPI's own window (window pixels as in mashot pictures); no real mouse"""
import click,sys,time,ctypes as C,ctypes.wintypes as W
u=click.u;L=[]
@C.WINFUNCTYPE(W.BOOL,W.HWND,W.LPARAM)
def f(h,_):
    p=W.DWORD();u.GetWindowThreadProcessId(h,C.byref(p));r=W.RECT();u.GetWindowRect(h,C.byref(r))
    if u.IsWindowVisible(h) and r.right-r.left>300 and click.exe(p.value).lower().startswith(r"c:\forestcopies\t39\modapi"):L.append(h)
    return True
u.EnumWindows(f,0);h=L[0];print(len(L),"windows")
x,y=map(int,sys.argv[1:3]);r=W.RECT();u.GetWindowRect(h,C.byref(r));p=W.POINT(r.left+x,r.top+y);u.ScreenToClient(h,C.byref(p));click.click(h,p.x,p.y)
if len(sys.argv)>3:
    time.sleep(0.4)
    for ch in sys.argv[3]: u.PostMessageW(h,0x102,ord(ch),1); time.sleep(0.02)
