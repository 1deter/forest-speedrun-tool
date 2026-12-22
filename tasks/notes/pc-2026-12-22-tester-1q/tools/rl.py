import sys,time
from h import *
from PIL import ImageGrab
import ctypes
def grab(n): front(); time.sleep(.2); r=(ctypes.c_long*4)(); ctypes.windll.user32.GetWindowRect(ctypes.windll.user32.GetForegroundWindow(),r); im=ImageGrab.grab(tuple(r)); im.thumbnail((960,960)); im.convert("RGB").save(os.path.join(SH,n+".jpg"))
grab("rl0"); key("3C"); time.sleep(1); grab("rl1"); 
