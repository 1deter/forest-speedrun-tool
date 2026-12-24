"""ctx.py: Steam's flags as this process sees them, and elevation / package of the processes concerned"""
import winreg,ctypes as C,subprocess
from ctypes import wintypes as w
def g(k,n):
    try:
        with winreg.OpenKey(winreg.HKEY_CURRENT_USER,k) as q: return winreg.QueryValueEx(q,n)[0]
    except OSError as e: return "none"
print("Running",g(r"Software\Valve\Steam\Apps\242760","Running"),"ActiveProcess pid",g(r"Software\Valve\Steam\ActiveProcess","pid"),"user set",g(r"Software\Valve\Steam\ActiveProcess","ActiveUser") not in (0,"none"))
k=C.WinDLL("kernel32"); a=C.WinDLL("advapi32"); k.OpenProcess.restype=C.c_void_p
for l in subprocess.run(["tasklist","/FO","CSV","/NH"],capture_output=True,text=True).stdout.splitlines():
    p=l.split('","'); n=p[0].strip('"').lower()
    if n not in("steam.exe","theforest.exe","explorer.exe","python.exe"): continue
    h=C.c_void_p(k.OpenProcess(0x1000,False,int(p[1]))); t=w.HANDLE(); a.OpenProcessToken(h,8,C.byref(t)); e=w.DWORD(9); r=w.DWORD(); a.GetTokenInformation(t,20,C.byref(e),4,C.byref(r))
    L=w.UINT(300); b=C.create_unicode_buffer(300); rc=k.GetPackageFullName(h,C.byref(L),b)
    print(n,p[1],"elevated",e.value,"package",b.value if rc==0 else "none")
