import sys,ctypes; sys.path.insert(0,'scripts'); import sendinput as s
from ctypes import wintypes
h=s._game_window(); found=[]
P=ctypes.WINFUNCTYPE(wintypes.BOOL,wintypes.HWND,wintypes.LPARAM)
def cb(c,_):
    b=ctypes.create_unicode_buffer(64); s.user32.GetWindowTextW(c,b,64)
    if b.value.replace("&","")=="Play!": found.append(c)
    return True
s.user32.EnumChildWindows(h,P(cb),0)
for c in found: s.user32.PostMessageW(c,0xF5,0,0)
print("Play pressed" if found else "no Play button")
