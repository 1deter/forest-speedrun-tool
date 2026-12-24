"""wshot.py <name>: the game's own window only, refused when another window is in front"""
from h import *
import ctypes,win
from PIL import ImageGrab
front(); u=ctypes.windll.user32; i=win.info(u.GetForegroundWindow())
if i[1]!="TheForest": raise SystemExit("front: not the game")
im=ImageGrab.grab(tuple(i[2:6])).convert("RGB"); print(i[2:6]); im.thumbnail((1200,1200)); im.save(os.path.join(SH,sys.argv[1]+".jpg"),quality=85)
