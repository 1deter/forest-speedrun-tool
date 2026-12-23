"""click.py x y [x y ..]: left clicks (1920x1080 client pixels) POSTED to the window of C:\\ForestCopies\\2's own game.
No real input: no SendInput, SetCursorPos, SetForegroundWindow, WM_ACTIVATE. Refuses while the `alone` lock is held,
or when the window's process is not the copy's exe. Prints the cursor and the foreground window before and after."""
import ctypes as C, ctypes.wintypes as W, sys, time, subprocess
u=C.WinDLL("user32",use_last_error=True); k=C.WinDLL("kernel32",use_last_error=True)
u.SetProcessDPIAware()   # else a scaled desktop gives 1280x720 and the click misses
k.OpenProcess.restype=W.HANDLE; k.OpenProcess.argtypes=[W.DWORD,W.BOOL,W.DWORD]
k.QueryFullProcessImageNameW.argtypes=[W.HANDLE,W.DWORD,W.LPWSTR,C.POINTER(W.DWORD)]
u.PostMessageW.argtypes=[W.HWND,W.UINT,W.WPARAM,W.LPARAM]; u.GetForegroundWindow.restype=W.HWND
REPO=r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\interesting-mclean-9e0569"
def exe(pid):
    h=k.OpenProcess(0x1000,False,pid)
    if not h: return ""
    b=C.create_unicode_buffer(600); n=W.DWORD(600); k.QueryFullProcessImageNameW(h,0,b,C.byref(n)); k.CloseHandle(h); return b.value
def window():
    found=[]
    @C.WINFUNCTYPE(W.BOOL,W.HWND,W.LPARAM)
    def f(h,_):
        p=W.DWORD(); u.GetWindowThreadProcessId(h,C.byref(p))
        if u.IsWindowVisible(h) and exe(p.value).lower()==r"c:\forestcopies\2\theforest.exe": found.append((h,p.value))
        return True
    u.EnumWindows(f,0); assert len(found)==1,"windows of the copy: %s"%found; return found[0]
def alone_free():
    o=subprocess.run([sys.executable,"scripts/loop.py","lock","status"],cwd=REPO,capture_output=True,text=True,stdin=subprocess.DEVNULL).stdout
    assert "alone: free" in o,"alone lock held: "+o
def state():
    p=W.POINT(); u.GetCursorPos(C.byref(p)); return (p.x,p.y),u.GetForegroundWindow()
def click(h,x,y,wait=0.35):
    lp=(int(y)<<16)|int(x)
    u.PostMessageW(h,0x200,0,lp); time.sleep(0.08)
    u.PostMessageW(h,0x201,1,lp); time.sleep(0.06)
    u.PostMessageW(h,0x202,0,lp); time.sleep(wait)
def clicks(pts):
    alone_free(); h,pid=window(); r=W.RECT(); u.GetClientRect(h,C.byref(r))
    a=state()
    for x,y in pts: click(h,x*r.right/1920,y*r.bottom/1080)
    c=state(); print("pid",pid,"client",r.right,r.bottom,"| cursor",a[0],"->",c[0],"| foreground",a[1],"->",c[1],"(mine %s)"%h, "SAME" if a==c else "CHANGED")
    return a==c
if __name__=="__main__":
    v=list(map(float,sys.argv[1:])); clicks(list(zip(v[::2],v[1::2])))
