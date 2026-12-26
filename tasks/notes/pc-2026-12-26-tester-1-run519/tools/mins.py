"""mins.py: minimise Steam's own windows, so nothing lies over the game"""
import ctypes
from ctypes import wintypes as w
u=ctypes.windll.user32
def cb(h,_):
    t=ctypes.create_unicode_buffer(200); c=ctypes.create_unicode_buffer(100); u.GetWindowTextW(h,t,200); u.GetClassNameW(h,c,100)
    if u.IsWindowVisible(h) and c.value=="SDL_app" and t.value in("Steam","Friends List","Special Offers"): u.ShowWindow(h,6); print("min",t.value)
    return True
u.EnumWindows(ctypes.WINFUNCTYPE(ctypes.c_bool,w.HWND,w.LPARAM)(cb),0)
