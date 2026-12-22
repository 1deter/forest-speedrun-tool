import sys,ctypes; from ctypes import wintypes
sys.path.insert(0,r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\serene-wescoff-b08774\scripts")
import sendinput as si, time; from PIL import ImageGrab
print("front",si.bring_to_front()); time.sleep(.6); h=si._game_window()
r=wintypes.RECT(); ctypes.windll.user32.GetClientRect(h,ctypes.byref(r)); p=wintypes.POINT(0,0); ctypes.windll.user32.ClientToScreen(h,ctypes.byref(p))
assert si.game_focused(); im=ImageGrab.grab((p.x,p.y,p.x+r.right,p.y+r.bottom),all_screens=True); print(im.size); im.convert("RGB").resize((im.width//2,im.height//2)).save(sys.argv[1],quality=75)
