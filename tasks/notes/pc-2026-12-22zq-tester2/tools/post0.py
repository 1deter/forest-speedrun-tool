import click,ctypes as C,ctypes.wintypes as W
u=click.u
def win():
    L=[]
    @C.WINFUNCTYPE(W.BOOL,W.HWND,W.LPARAM)
    def f(h,_):
        p=W.DWORD();u.GetWindowThreadProcessId(h,C.byref(p));r=W.RECT();u.GetWindowRect(h,C.byref(r))
        if u.IsWindowVisible(h) and r.right-r.left>300 and click.exe(p.value).lower().startswith(r"c:\forestcopies\t39\modapi"):L.append(h)
        return True
    u.EnumWindows(f,0);h=L[0]
    return h
