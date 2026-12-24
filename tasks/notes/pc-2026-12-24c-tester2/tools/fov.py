"""reads window size and Fov in this process's registry view; with 'fix': Fov back to 95 (type 4 with 8 bytes, as Unity stores a float)"""
import winreg,ctypes,struct,sys
K=r"Software\SKS\TheForest"; k=winreg.OpenKey(winreg.HKEY_CURRENT_USER,K,0,winreg.KEY_READ|winreg.KEY_SET_VALUE); a=ctypes.windll.advapi32
def raw(n):
    s=ctypes.c_ulong(64); b=ctypes.create_string_buffer(64); t=ctypes.c_ulong(); r=a.RegQueryValueExW(ctypes.c_void_p(int(k)),n,None,ctypes.byref(t),b,ctypes.byref(s)); assert r==0,r; return t.value,b.raw[:s.value]
F="Fov_h193443802"
if "fix" in sys.argv:
    v=struct.pack("<d",95.0); print("set",a.RegSetValueExW(ctypes.c_void_p(int(k)),F,0,4,v,len(v)))
print("Fov",raw(F)[0],struct.unpack("<d",raw(F)[1])[0],"window",[struct.unpack("<I",raw(n)[1])[0] for n in("Screenmanager Resolution Width_h182942802","Screenmanager Resolution Height_h2627697771","Screenmanager Is Fullscreen mode_h3981298716")])
