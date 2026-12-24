"""mon.py <secs> <log>: Steam's Running flag, game processes with parent, console text windows, changes only"""
import sys,time,winreg,ctypes,win
from ctypes import wintypes as w
k=ctypes.windll.kernel32;u=ctypes.windll.user32
class PE(ctypes.Structure): _fields_=[("s",w.DWORD),("u",w.DWORD),("pid",w.DWORD),("h",ctypes.c_size_t),("m",w.DWORD),("t",w.DWORD),("pp",w.DWORD),("b",w.LONG),("f",w.DWORD),("n",ctypes.c_char*260)]
k.CreateToolhelp32Snapshot.restype=w.HANDLE
def procs():
    h=w.HANDLE(k.CreateToolhelp32Snapshot(2,0)); e=PE(); e.s=ctypes.sizeof(e); d={}
    ok=k.Process32First(h,ctypes.byref(e))
    while ok: d[e.pid]=(e.n.decode("mbcs").lower(),e.pp); ok=k.Process32Next(h,ctypes.byref(e))
    k.CloseHandle(h); return d
T=ctypes.WINFUNCTYPE(ctypes.c_bool,w.HWND,w.LPARAM)
def wins():
    o=[]
    def f(h,l):
        t=win.txt(h)
        if u.IsWindowVisible(h) and any(x in t.lower() for x in("forest","steam","running","cmd")) and "claude" not in t.lower(): o.append(t[:60])
        return True
    u.EnumWindows(T(f),0); return sorted(o)
def flag():
    with winreg.OpenKey(winreg.HKEY_CURRENT_USER,r"Software\Valve\Steam\Apps\242760") as q: return winreg.QueryValueEx(q,"Running")[0]
t0=time.time(); last=None; f=open(sys.argv[2],"a")
base={p for p,(n,_) in procs().items() if n in("cmd.exe","wscript.exe")}
while time.time()-t0<float(sys.argv[1]):
    d=procs(); p=["%s:%d<%s"%(n,i,d.get(pp,("gone",))[0]) for i,(n,pp) in d.items() if n=="theforest.exe" or (n in("cmd.exe","wscript.exe") and i not in base)]
    s="Running=%s %s %s"%(flag(),p,wins())
    if s!=last: print("%5.1f %s"%(time.time()-t0,s),file=f,flush=True); last=s
    time.sleep(.3)
