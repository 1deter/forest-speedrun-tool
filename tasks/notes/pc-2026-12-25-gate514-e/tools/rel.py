"""rel.py <name> [step ...]: a Release build has no bridge: real input, pictures off the screen, the game's window alone.
step: key:41  click:x,y (1920x1080)  hover:x,y  wheel:-1  w:1.5  g (a picture <name>-<n>.png)"""
import sys, time, os, ctypes
from ctypes import wintypes as w
R = os.path.abspath(os.path.join(os.path.dirname(__file__), *[".."] * 4)); sys.path.insert(0, R + r"\scripts")
import sendinput as I
from PIL import ImageGrab
OUT = R + r"\tests\e2e\reports\rel"; os.makedirs(OUT, exist_ok=True)
u = ctypes.windll.user32
try: ctypes.windll.shcore.SetProcessDpiAwareness(2)
except Exception: pass
def front():
    if not I.game_focused(): I.bring_to_front(); time.sleep(.4)
    if not I.game_focused(): sys.exit("the game has no focus")
def rect():
    h = I._game_window(); r = w.RECT(); u.GetClientRect(h, ctypes.byref(r)); p = w.POINT(0, 0); u.ClientToScreen(h, ctypes.byref(p)); return p.x, p.y, p.x + r.right, p.y + r.bottom
def grab(n):
    r = rect(); im = ImageGrab.grab(r, all_screens=True); im.save(OUT + "\\%s.png" % n); print(n, r)
if __name__ == "__main__":
    n, k = sys.argv[1], 0
    front()
    for a in sys.argv[2:]:
        c, _, v = a.partition(":"); front()
        if c == "w": time.sleep(float(v))
        elif c == "g": grab("%s-%02d" % (n, k)); k += 1
        elif c == "key": I.key(int(v, 16), False); time.sleep(.06); I.key(int(v, 16), True); time.sleep(.5)
        elif c == "wheel": I.mouse(0, 0, int(v) * 120, 0x0800); time.sleep(.35)
        else:
            x, y = [int(float(q)) for q in v.split(",")]; I.point_at(x, y); time.sleep(.15)
            if c == "click": I.mouse(0, 0, 0, 2); time.sleep(.06); I.mouse(0, 0, 0, 4); time.sleep(.6)
