"""front.py: read only - which window is in front, where the games' windows are, who holds the cursor"""
import ctypes,subprocess
from ctypes import wintypes as W
u=ctypes.windll.user32; u.SetProcessDPIAware()
def pid(h): p=W.DWORD(); u.GetWindowThreadProcessId(h,ctypes.byref(p)); return p.value
def cls(h): b=ctypes.create_unicode_buffer(80); u.GetClassNameW(h,b,80); return b.value
f=u.GetForegroundWindow(); print("front pid",pid(f),cls(f))
c=W.RECT(); u.GetClipCursor(ctypes.byref(c)); print("cursor clip",(c.left,c.top,c.right,c.bottom),"screen",u.GetSystemMetrics(0),u.GetSystemMetrics(1))
@ctypes.WINFUNCTYPE(W.BOOL,W.HWND,W.LPARAM)
def e(h,_):
    if u.IsWindowVisible(h) and cls(h)=="UnityWndClass":
        r=W.RECT(); u.GetWindowRect(h,ctypes.byref(r)); print("unity pid",pid(h),(r.left,r.top,r.right,r.bottom),"min",bool(u.IsIconic(h)),"topmost",bool(u.GetWindowLongW(h,-20)&8))
    return True
u.EnumWindows(e,0)
print(subprocess.run(["powershell","-NoProfile","-Command","Get-Process TheForest -ErrorAction SilentlyContinue | Select-Object Id,Path | Format-Table -HideTableHeaders; (Get-Process -Id %d).ProcessName"%pid(f)],capture_output=True,text=True).stdout)
