# picture of the game's window: win.py out.jpg
import sys,ctypes; sys.path.insert(0,'scripts'); import sendinput as s
from ctypes import wintypes; from PIL import ImageGrab
s.bring_to_front(); import time; time.sleep(.5)
h=s._game_window(); r=wintypes.RECT(); s.user32.GetClientRect(h,ctypes.byref(r)); p=wintypes.POINT(0,0); s.user32.ClientToScreen(h,ctypes.byref(p))
m=ImageGrab.grab((p.x,p.y,p.x+r.right,p.y+r.bottom),all_screens=True); print(m.size,"front",s.game_focused()); m.convert("RGB").resize((1280,int(1280*m.height/m.width))).save(sys.argv[1],quality=85)
