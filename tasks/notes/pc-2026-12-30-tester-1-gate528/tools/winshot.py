import ctypes,sys,time; from ctypes import wintypes; from PIL import ImageGrab
u=ctypes.windll.user32; u.SetProcessDPIAware(); f=[]
def cb(h,l):
    b=ctypes.create_unicode_buffer(200); u.GetWindowTextW(h,b,200)
    if u.IsWindowVisible(h) and "Forest Overlay" in b.value: f.append((h,b.value))
    return True
u.EnumWindows(ctypes.WINFUNCTYPE(wintypes.BOOL,wintypes.HWND,wintypes.LPARAM)(cb),0); print(f)
for h,_ in f[:1]:
    u.SetWindowPos(h,-1,0,0,0,0,3); time.sleep(.8); r=wintypes.RECT(); u.GetWindowRect(h,ctypes.byref(r)); m=ImageGrab.grab((r.left,r.top,r.right,r.bottom),all_screens=True).convert("RGB"); m.save(sys.argv[1],quality=90); u.SetWindowPos(h,-2,0,0,0,0,3); print(m.size)
