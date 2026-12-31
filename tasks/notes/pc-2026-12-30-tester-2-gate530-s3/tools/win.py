"""the window of THIS copy's game, by its exe"""
import ctypes,subprocess
from ctypes import wintypes as W
u=ctypes.windll.user32; k=ctypes.windll.kernel32; k.OpenProcess.restype=ctypes.c_void_p
def exe(pid):
    h=k.OpenProcess(0x1000,False,pid); b=ctypes.create_unicode_buffer(500); n=W.DWORD(500)
    if not h: return ""
    k.QueryFullProcessImageNameW(ctypes.c_void_p(h),0,b,ctypes.byref(n)); k.CloseHandle(ctypes.c_void_p(h)); return b.value
def mine():
    out=[]
    @ctypes.WINFUNCTYPE(W.BOOL,ctypes.c_void_p,ctypes.c_void_p)
    def cb(h,_):
        p=W.DWORD(); u.GetWindowThreadProcessId(ctypes.c_void_p(h),ctypes.byref(p)); c=ctypes.create_unicode_buffer(64); u.GetClassNameW(ctypes.c_void_p(h),c,64)
        if c.value=="UnityWndClass" and "forestcopies\\2\\" in exe(p.value).lower(): out.append(h)
        return True
    u.EnumWindows(cb,None); return out[0] if out else 0
if __name__=="__main__": print(mine())
