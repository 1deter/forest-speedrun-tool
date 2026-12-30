import cap,ctypes
from ctypes import wintypes as W
u=cap.u; k=ctypes.windll.kernel32; k.OpenProcess.restype=ctypes.c_void_p
def path(pid):
    h=k.OpenProcess(0x1000,False,pid)
    if not h: return ""
    b=ctypes.create_unicode_buffer(500); n=W.DWORD(500); k.QueryFullProcessImageNameW(ctypes.c_void_p(h),0,b,ctypes.byref(n)); k.CloseHandle(ctypes.c_void_p(h)); return b.value
def mine(part="steamapps\\common"):
    out=[]
    CB=ctypes.WINFUNCTYPE(ctypes.c_bool,ctypes.c_void_p,ctypes.c_void_p)
    def f(h,l):
        c=ctypes.create_unicode_buffer(200);u.GetClassNameW(ctypes.c_void_p(h),c,200)
        if c.value=='UnityWndClass':
            p=W.DWORD();u.GetWindowThreadProcessId(ctypes.c_void_p(h),ctypes.byref(p)); r=W.RECT();u.GetClientRect(ctypes.c_void_p(h),ctypes.byref(r))
            if part.lower() in path(p.value).lower() and r.right>400: out.append(h)
        return True
    u.EnumWindows(CB(f),None); return out[0] if out else None
