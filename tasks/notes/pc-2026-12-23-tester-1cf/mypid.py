"""mypid.py: the pid of the main install's game (never the copy's)"""
import ctypes,subprocess
from ctypes import wintypes as w
k=ctypes.windll.kernel32
for l in subprocess.run(["tasklist","/FI","IMAGENAME eq TheForest.exe","/FO","CSV","/NH"],capture_output=True,text=True).stdout.splitlines():
    if '"' not in l: continue
    p=int(l.split('"')[3]); h=k.OpenProcess(0x1000,False,p); b=ctypes.create_unicode_buffer(500); n=w.DWORD(500)
    if h and k.QueryFullProcessImageNameW(h,0,b,ctypes.byref(n)) and "steamapps" in b.value.lower(): print(p)
